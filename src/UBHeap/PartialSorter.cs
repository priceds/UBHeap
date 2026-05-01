using System.Collections.ObjectModel;
using UBHeap.Internal;

namespace UBHeap;

/// <summary>
/// Sorts items when some pairwise ordering information is already known.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <remarks>
/// A <see cref="PartialSorter{T}"/> copies and preprocesses the known comparisons once. Each call
/// to <see cref="Sort(IComparer{T}?, PartialSorterOptions?)"/> supplies the final total-order
/// comparer used during the sorting phase.
/// </remarks>
public sealed class PartialSorter<T>
    where T : notnull
{
    private readonly T[] _items;
    private readonly int[][] _successors;
    private readonly int[] _predecessorCounts;
    private readonly int[] _topologicalOrder;
    private readonly ReadOnlyCollection<T> _topologicalItems;
    private readonly List<KnownComparison<int>> _edgeIndices;
    private readonly ReducedPartialOrderPlan _reducedPlan;

    private PartialSorter(
        T[] items,
        int[][] successors,
        int[] predecessorCounts,
        int[] topologicalOrder,
        List<KnownComparison<int>> edgeIndices,
        ReducedPartialOrderPlan reducedPlan)
    {
        _items = items;
        _successors = successors;
        _predecessorCounts = predecessorCounts;
        _topologicalOrder = topologicalOrder;
        _edgeIndices = edgeIndices;
        _reducedPlan = reducedPlan;

        var topologicalItems = new T[topologicalOrder.Length];
        for (var i = 0; i < topologicalOrder.Length; i++)
        {
            topologicalItems[i] = items[topologicalOrder[i]];
        }

        _topologicalItems = Array.AsReadOnly(topologicalItems);
    }

    /// <summary>
    /// Gets the number of items known to the sorter.
    /// </summary>
    public int Count => _items.Length;

    /// <summary>
    /// Gets the number of unique known comparison edges.
    /// </summary>
    public int EdgeCount => _edgeIndices.Count;

    /// <summary>
    /// Gets one deterministic topological ordering computed during preprocessing.
    /// </summary>
    public IReadOnlyList<T> TopologicalOrder => _topologicalItems;

    /// <summary>
    /// Creates a sorter from a predecessor adjacency map.
    /// </summary>
    /// <param name="predecessorsByItem">
    /// A map where each key is an item and each value is the set of items that must precede it.
    /// Items that appear only in predecessor lists are included automatically.
    /// </param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A preprocessed partial sorter.</returns>
    public static PartialSorter<T> FromPredecessors(
        IReadOnlyDictionary<T, IEnumerable<T>> predecessorsByItem,
        IEqualityComparer<T>? equalityComparer = null)
    {
        ArgumentNullException.ThrowIfNull(predecessorsByItem);

        var items = new List<T>();
        var edges = new List<KnownComparison<T>>();

        foreach (var (item, predecessors) in predecessorsByItem)
        {
            items.Add(item);
            ArgumentNullException.ThrowIfNull(predecessors);

            foreach (var predecessor in predecessors)
            {
                edges.Add(new KnownComparison<T>(predecessor, item));
            }
        }

        return FromEdges(edges, items, equalityComparer);
    }

    /// <summary>
    /// Creates a sorter from a successor adjacency map.
    /// </summary>
    /// <param name="successorsByItem">
    /// A map where each key is an item and each value is the set of items that must follow it.
    /// Items that appear only in successor lists are included automatically.
    /// </param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A preprocessed partial sorter.</returns>
    public static PartialSorter<T> FromSuccessors(
        IReadOnlyDictionary<T, IEnumerable<T>> successorsByItem,
        IEqualityComparer<T>? equalityComparer = null)
    {
        ArgumentNullException.ThrowIfNull(successorsByItem);

        var items = new List<T>();
        var edges = new List<KnownComparison<T>>();

        foreach (var (item, successors) in successorsByItem)
        {
            items.Add(item);
            ArgumentNullException.ThrowIfNull(successors);

            foreach (var successor in successors)
            {
                edges.Add(new KnownComparison<T>(item, successor));
            }
        }

        return FromEdges(edges, items, equalityComparer);
    }

    /// <summary>
    /// Creates a sorter from known comparison edges.
    /// </summary>
    /// <param name="knownComparisons">Edges of the comparison DAG, from smaller item to larger item.</param>
    /// <param name="items">Optional isolated or preferred-order items to include in addition to edge endpoints.</param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A preprocessed partial sorter.</returns>
    public static PartialSorter<T> FromEdges(
        IEnumerable<KnownComparison<T>> knownComparisons,
        IEnumerable<T>? items = null,
        IEqualityComparer<T>? equalityComparer = null)
    {
        ArgumentNullException.ThrowIfNull(knownComparisons);

        equalityComparer ??= EqualityComparer<T>.Default;
        var indexByItem = new Dictionary<T, int>(equalityComparer);
        var copiedItems = new List<T>();
        var edgeIndices = new List<KnownComparison<int>>();
        var uniqueEdges = new HashSet<(int Smaller, int Larger)>();

        if (items is not null)
        {
            foreach (var item in items)
            {
                GetOrAddIndex(item, indexByItem, copiedItems);
            }
        }

        foreach (var edge in knownComparisons)
        {
            var smaller = GetOrAddIndex(edge.Smaller, indexByItem, copiedItems);
            var larger = GetOrAddIndex(edge.Larger, indexByItem, copiedItems);

            if (smaller == larger)
            {
                throw new PartialOrderCycleException("A known comparison cannot order an item before itself.");
            }

            if (uniqueEdges.Add((smaller, larger)))
            {
                edgeIndices.Add(new KnownComparison<int>(smaller, larger));
            }
        }

        var successors = new List<int>[copiedItems.Count];
        var predecessorCounts = new int[copiedItems.Count];
        for (var i = 0; i < successors.Length; i++)
        {
            successors[i] = new List<int>();
        }

        foreach (var edge in edgeIndices)
        {
            successors[edge.Smaller].Add(edge.Larger);
            predecessorCounts[edge.Larger]++;
        }

        var successorArrays = new int[successors.Length][];
        for (var i = 0; i < successors.Length; i++)
        {
            successorArrays[i] = successors[i].ToArray();
        }

        var topologicalOrder = ComputeTopologicalOrder(successorArrays, predecessorCounts);
        var reducedPlan = ReducedPartialOrderPlan.Create(successorArrays, topologicalOrder);
        return new PartialSorter<T>(
            copiedItems.ToArray(),
            successorArrays,
            predecessorCounts,
            topologicalOrder,
            edgeIndices,
            reducedPlan);
    }

    /// <summary>
    /// Sorts the items into the total order represented by <paramref name="comparison"/>.
    /// </summary>
    /// <param name="comparison">The total-order comparison function.</param>
    /// <param name="options">Optional sorting configuration.</param>
    /// <returns>The sorted items.</returns>
    public IReadOnlyList<T> Sort(Comparison<T> comparison, PartialSorterOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        return Sort(Comparer<T>.Create(comparison), options);
    }

    /// <summary>
    /// Sorts the items into the total order represented by <paramref name="comparer"/>.
    /// </summary>
    /// <param name="comparer">The total-order comparer. If omitted, <see cref="Comparer{T}.Default"/> is used.</param>
    /// <param name="options">Optional sorting configuration.</param>
    /// <returns>The sorted items.</returns>
    public IReadOnlyList<T> Sort(IComparer<T>? comparer = null, PartialSorterOptions? options = null)
    {
        comparer ??= Comparer<T>.Default;
        options ??= PartialSorterOptions.Default;

        if (options.ValidateComparerAgainstGraph)
        {
            ValidateComparer(comparer);
        }

        return options.Strategy switch
        {
            PartialSortStrategy.ReducedUnifiedBound => SortByReducedUnifiedBound(comparer),
            PartialSortStrategy.Frontier => SortByFrontier(comparer, options.HeapOptions),
            PartialSortStrategy.PushAllTopological => SortByPushAllTopological(comparer, options.HeapOptions),
            _ => throw new ArgumentOutOfRangeException(nameof(options), options.Strategy, "Unknown partial sort strategy.")
        };
    }

    /// <summary>
    /// Copies the precomputed topological order into a new array.
    /// </summary>
    /// <returns>A topological ordering compatible with the known comparisons.</returns>
    public T[] CopyTopologicalOrder()
    {
        var copy = new T[_topologicalOrder.Length];
        for (var i = 0; i < _topologicalOrder.Length; i++)
        {
            copy[i] = _items[_topologicalOrder[i]];
        }

        return copy;
    }

    private static int GetOrAddIndex(T item, Dictionary<T, int> indexByItem, List<T> items)
    {
        if (indexByItem.TryGetValue(item, out var index))
        {
            return index;
        }

        index = items.Count;
        indexByItem.Add(item, index);
        items.Add(item);
        return index;
    }

    private static int[] ComputeTopologicalOrder(int[][] successors, int[] predecessorCounts)
    {
        var remainingPredecessors = new int[predecessorCounts.Length];
        Array.Copy(predecessorCounts, remainingPredecessors, predecessorCounts.Length);

        var queue = new Queue<int>();
        for (var i = 0; i < remainingPredecessors.Length; i++)
        {
            if (remainingPredecessors[i] == 0)
            {
                queue.Enqueue(i);
            }
        }

        var order = new int[remainingPredecessors.Length];
        var count = 0;

        while (queue.TryDequeue(out var item))
        {
            order[count++] = item;
            foreach (var successor in successors[item])
            {
                remainingPredecessors[successor]--;
                if (remainingPredecessors[successor] == 0)
                {
                    queue.Enqueue(successor);
                }
            }
        }

        if (count != order.Length)
        {
            throw new PartialOrderCycleException();
        }

        return order;
    }

    private IReadOnlyList<T> SortByReducedUnifiedBound(IComparer<T> comparer)
    {
        if (!_reducedPlan.HasReduction)
        {
            return SortByFrontier(comparer, heapOptions: null);
        }

        var residualSorted = SortResidualByFrontier(comparer, _reducedPlan);
        var sorted = ReconstructReducedOrder(residualSorted, _reducedPlan);
        return sorted;
    }

    private int[] SortResidualByFrontier(IComparer<T> comparer, ReducedPartialOrderPlan plan)
    {
        if (plan.ResidualItems.Length == 0)
        {
            return Array.Empty<int>();
        }

        var remainingPredecessors = new int[_items.Length];
        Array.Copy(plan.ResidualPredecessorCounts, remainingPredecessors, remainingPredecessors.Length);

        var frontier = new AdaptiveFrontierQueue<T>(_items, comparer, plan.ResidualItems.Length);
        foreach (var item in plan.ResidualItems)
        {
            if (remainingPredecessors[item] == 0)
            {
                frontier.Push(item);
            }
        }

        var sorted = new int[plan.ResidualItems.Length];
        var count = 0;
        while (frontier.TryPop(out var item))
        {
            sorted[count++] = item;

            foreach (var successor in plan.ResidualSuccessors[item])
            {
                remainingPredecessors[successor]--;
                if (remainingPredecessors[successor] == 0)
                {
                    frontier.Push(successor);
                }
            }
        }

        if (count != sorted.Length)
        {
            throw new PartialOrderCycleException();
        }

        return sorted;
    }

    private T[] ReconstructReducedOrder(int[] residualSorted, ReducedPartialOrderPlan plan)
    {
        var sorted = new T[_items.Length];
        var sortedCount = 0;
        var residualCursor = 0;

        foreach (var omittedPathIndex in plan.OmittedPathIndices)
        {
            while (residualCursor < residualSorted.Length
                && !plan.IsOmittedPathVertexBeforeResidualItem(omittedPathIndex, residualSorted[residualCursor]))
            {
                sorted[sortedCount++] = _items[residualSorted[residualCursor++]];
            }

            sorted[sortedCount++] = _items[plan.Path[omittedPathIndex]];
        }

        while (residualCursor < residualSorted.Length)
        {
            sorted[sortedCount++] = _items[residualSorted[residualCursor++]];
        }

        return sorted;
    }

    private IReadOnlyList<T> SortByFrontier(IComparer<T> comparer, UBHeapOptions? heapOptions)
    {
        var remainingPredecessors = new int[_predecessorCounts.Length];
        Array.Copy(_predecessorCounts, remainingPredecessors, _predecessorCounts.Length);

        _ = heapOptions;
        var frontier = new AdaptiveFrontierQueue<T>(_items, comparer);
        for (var i = 0; i < remainingPredecessors.Length; i++)
        {
            if (remainingPredecessors[i] == 0)
            {
                frontier.Push(i);
            }
        }

        var sorted = new T[_items.Length];
        var count = 0;

        while (frontier.TryPop(out var itemIndex))
        {
            sorted[count++] = _items[itemIndex];

            foreach (var successor in _successors[itemIndex])
            {
                remainingPredecessors[successor]--;
                if (remainingPredecessors[successor] == 0)
                {
                    frontier.Push(successor);
                }
            }
        }

        if (count != sorted.Length)
        {
            throw new PartialOrderCycleException();
        }

        return sorted;
    }

    private IReadOnlyList<T> SortByPushAllTopological(IComparer<T> comparer, UBHeapOptions? heapOptions)
    {
        var heap = CreateIndexHeap(comparer, heapOptions);
        foreach (var itemIndex in _topologicalOrder)
        {
            heap.Push(itemIndex);
        }

        var sorted = new T[_items.Length];
        var count = 0;
        while (heap.TryPop(out var itemIndex))
        {
            sorted[count++] = _items[itemIndex];
        }

        return sorted;
    }

    private UBHeap<int> CreateIndexHeap(IComparer<T> comparer, UBHeapOptions? heapOptions)
    {
        var indexComparer = Comparer<int>.Create((left, right) =>
        {
            var comparison = comparer.Compare(_items[left], _items[right]);
            return comparison != 0 ? comparison : left.CompareTo(right);
        });

        return new UBHeap<int>(indexComparer, heapOptions);
    }

    private void ValidateComparer(IComparer<T> comparer)
    {
        foreach (var edge in _edgeIndices)
        {
            if (comparer.Compare(_items[edge.Smaller], _items[edge.Larger]) > 0)
            {
                throw new PartialOrderComparerException(
                    "The comparer ranks a known predecessor after its successor.");
            }
        }
    }

    private sealed class ReducedPartialOrderPlan
    {
        private static readonly int[][] EmptySuccessors = Array.Empty<int[]>();

        private ReducedPartialOrderPlan(
            int[] path,
            int[] pathIndexByItem,
            int[] predecessorPathIndex,
            int[] successorPathIndex,
            int[] residualItems,
            int[] residualPredecessorCounts,
            int[][] residualSuccessors,
            int[] omittedPathIndices)
        {
            Path = path;
            PathIndexByItem = pathIndexByItem;
            PredecessorPathIndex = predecessorPathIndex;
            SuccessorPathIndex = successorPathIndex;
            ResidualItems = residualItems;
            ResidualPredecessorCounts = residualPredecessorCounts;
            ResidualSuccessors = residualSuccessors;
            OmittedPathIndices = omittedPathIndices;
        }

        public int[] Path { get; }

        public int[] PathIndexByItem { get; }

        public int[] PredecessorPathIndex { get; }

        public int[] SuccessorPathIndex { get; }

        public int[] ResidualItems { get; }

        public int[] ResidualPredecessorCounts { get; }

        public int[][] ResidualSuccessors { get; }

        public int[] OmittedPathIndices { get; }

        public bool HasReduction => OmittedPathIndices.Length != 0;

        public static ReducedPartialOrderPlan Create(int[][] successors, int[] topologicalOrder)
        {
            if (successors.Length == 0)
            {
                return new ReducedPartialOrderPlan(
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    EmptySuccessors,
                    Array.Empty<int>());
            }

            var path = ComputeLongestPath(successors, topologicalOrder);
            var pathIndexByItem = new int[successors.Length];
            Array.Fill(pathIndexByItem, -1);
            for (var i = 0; i < path.Length; i++)
            {
                pathIndexByItem[path[i]] = i;
            }

            var predecessorPathIndex = new int[successors.Length];
            var successorPathIndex = new int[successors.Length];
            Array.Fill(predecessorPathIndex, -1);
            Array.Fill(successorPathIndex, path.Length);

            for (var pathIndex = 0; pathIndex < path.Length; pathIndex++)
            {
                var item = path[pathIndex];
                foreach (var successor in successors[item])
                {
                    if (pathIndexByItem[successor] < 0 && pathIndex > predecessorPathIndex[successor])
                    {
                        predecessorPathIndex[successor] = pathIndex;
                    }
                }
            }

            for (var item = 0; item < successors.Length; item++)
            {
                if (pathIndexByItem[item] >= 0)
                {
                    continue;
                }

                foreach (var successor in successors[item])
                {
                    var successorPathIndexValue = pathIndexByItem[successor];
                    if (successorPathIndexValue >= 0 && successorPathIndexValue < successorPathIndex[item])
                    {
                        successorPathIndex[item] = successorPathIndexValue;
                    }
                }
            }

            var residual = new bool[successors.Length];
            var unforcedPathCoverage = new int[path.Length + 1];
            for (var item = 0; item < successors.Length; item++)
            {
                if (pathIndexByItem[item] >= 0)
                {
                    continue;
                }

                residual[item] = true;
                var start = predecessorPathIndex[item] + 1;
                var end = successorPathIndex[item] - 1;
                if (start <= end)
                {
                    unforcedPathCoverage[start]++;
                    unforcedPathCoverage[end + 1]--;
                }
            }

            var activeCoverage = 0;
            for (var pathIndex = 0; pathIndex < path.Length; pathIndex++)
            {
                activeCoverage += unforcedPathCoverage[pathIndex];
                residual[path[pathIndex]] = activeCoverage > 0;
            }

            var residualItems = new List<int>();
            var omittedPathIndices = new List<int>();
            for (var item = 0; item < residual.Length; item++)
            {
                if (residual[item])
                {
                    residualItems.Add(item);
                }
            }

            for (var pathIndex = 0; pathIndex < path.Length; pathIndex++)
            {
                if (!residual[path[pathIndex]])
                {
                    omittedPathIndices.Add(pathIndex);
                }
            }

            var residualSuccessorLists = new List<int>[successors.Length];
            for (var i = 0; i < residualSuccessorLists.Length; i++)
            {
                residualSuccessorLists[i] = new List<int>();
            }

            var residualPredecessorCounts = new int[successors.Length];
            var residualEdgeSet = new HashSet<(int Smaller, int Larger)>();

            for (var item = 0; item < successors.Length; item++)
            {
                if (!residual[item])
                {
                    continue;
                }

                foreach (var successor in successors[item])
                {
                    if (residual[successor])
                    {
                        AddResidualEdge(item, successor, residualEdgeSet, residualSuccessorLists, residualPredecessorCounts);
                    }
                }
            }

            var previousResidualPathItem = -1;
            foreach (var pathItem in path)
            {
                if (!residual[pathItem])
                {
                    continue;
                }

                if (previousResidualPathItem >= 0)
                {
                    AddResidualEdge(
                        previousResidualPathItem,
                        pathItem,
                        residualEdgeSet,
                        residualSuccessorLists,
                        residualPredecessorCounts);
                }

                previousResidualPathItem = pathItem;
            }

            var residualSuccessors = new int[successors.Length][];
            for (var i = 0; i < residualSuccessors.Length; i++)
            {
                residualSuccessors[i] = residualSuccessorLists[i].ToArray();
            }

            return new ReducedPartialOrderPlan(
                path,
                pathIndexByItem,
                predecessorPathIndex,
                successorPathIndex,
                residualItems.ToArray(),
                residualPredecessorCounts,
                residualSuccessors,
                omittedPathIndices.ToArray());
        }

        public bool IsOmittedPathVertexBeforeResidualItem(int omittedPathIndex, int residualItem)
        {
            var residualPathIndex = PathIndexByItem[residualItem];
            if (residualPathIndex >= 0)
            {
                return omittedPathIndex < residualPathIndex;
            }

            return omittedPathIndex <= PredecessorPathIndex[residualItem];
        }

        private static int[] ComputeLongestPath(int[][] successors, int[] topologicalOrder)
        {
            var lengths = new int[successors.Length];
            var previous = new int[successors.Length];
            Array.Fill(lengths, 1);
            Array.Fill(previous, -1);

            foreach (var item in topologicalOrder)
            {
                var nextLength = lengths[item] + 1;
                foreach (var successor in successors[item])
                {
                    if (nextLength > lengths[successor])
                    {
                        lengths[successor] = nextLength;
                        previous[successor] = item;
                    }
                }
            }

            var bestItem = 0;
            for (var item = 1; item < lengths.Length; item++)
            {
                if (lengths[item] > lengths[bestItem])
                {
                    bestItem = item;
                }
            }

            var path = new int[lengths[bestItem]];
            for (var i = path.Length - 1; i >= 0; i--)
            {
                path[i] = bestItem;
                bestItem = previous[bestItem];
            }

            return path;
        }

        private static void AddResidualEdge(
            int smaller,
            int larger,
            HashSet<(int Smaller, int Larger)> edgeSet,
            List<int>[] successors,
            int[] predecessorCounts)
        {
            if (smaller == larger || !edgeSet.Add((smaller, larger)))
            {
                return;
            }

            successors[smaller].Add(larger);
            predecessorCounts[larger]++;
        }
    }
}
