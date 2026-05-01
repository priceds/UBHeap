namespace UBHeap;

/// <summary>
/// Public, paper-centered API for sorting items when known comparisons form a DAG.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <remarks>
/// This is the flagship API for UBHeap. It preprocesses the partial order once, then each
/// <see cref="Sort(IComparer{T}?, PartialSorterOptions?)"/> call finishes the order with the
/// supplied total-order comparer.
/// </remarks>
public sealed class PartialOrderSorter<T>
    where T : notnull
{
    private readonly PartialSorter<T> _inner;

    private PartialOrderSorter(PartialSorter<T> inner)
    {
        _inner = inner;
    }

    /// <summary>
    /// Gets the number of items known to the sorter.
    /// </summary>
    public int Count => _inner.Count;

    /// <summary>
    /// Gets the number of unique known comparison edges.
    /// </summary>
    public int EdgeCount => _inner.EdgeCount;

    /// <summary>
    /// Gets one deterministic topological ordering computed during preprocessing.
    /// </summary>
    public IReadOnlyList<T> TopologicalOrder => _inner.TopologicalOrder;

    /// <summary>
    /// Creates a sorter from a predecessor adjacency map.
    /// </summary>
    /// <param name="predecessorsByItem">
    /// A map where each key is an item and each value is the set of items that must precede it.
    /// Items that appear only in predecessor lists are included automatically.
    /// </param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A preprocessed partial-order sorter.</returns>
    public static PartialOrderSorter<T> FromPredecessors(
        IReadOnlyDictionary<T, IEnumerable<T>> predecessorsByItem,
        IEqualityComparer<T>? equalityComparer = null)
    {
        return new PartialOrderSorter<T>(
            PartialSorter<T>.FromPredecessors(predecessorsByItem, equalityComparer));
    }

    /// <summary>
    /// Creates a sorter from a successor adjacency map.
    /// </summary>
    /// <param name="successorsByItem">
    /// A map where each key is an item and each value is the set of items that must follow it.
    /// Items that appear only in successor lists are included automatically.
    /// </param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A preprocessed partial-order sorter.</returns>
    public static PartialOrderSorter<T> FromSuccessors(
        IReadOnlyDictionary<T, IEnumerable<T>> successorsByItem,
        IEqualityComparer<T>? equalityComparer = null)
    {
        return new PartialOrderSorter<T>(
            PartialSorter<T>.FromSuccessors(successorsByItem, equalityComparer));
    }

    /// <summary>
    /// Creates a sorter from known comparison edges.
    /// </summary>
    /// <param name="knownComparisons">Edges of the comparison DAG, from smaller item to larger item.</param>
    /// <param name="items">Optional isolated or preferred-order items to include in addition to edge endpoints.</param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A preprocessed partial-order sorter.</returns>
    public static PartialOrderSorter<T> FromEdges(
        IEnumerable<KnownComparison<T>> knownComparisons,
        IEnumerable<T>? items = null,
        IEqualityComparer<T>? equalityComparer = null)
    {
        return new PartialOrderSorter<T>(
            PartialSorter<T>.FromEdges(knownComparisons, items, equalityComparer));
    }

    /// <summary>
    /// Sorts the items into the total order represented by <paramref name="comparison"/>.
    /// </summary>
    /// <param name="comparison">The total-order comparison function.</param>
    /// <param name="options">Optional sorting configuration.</param>
    /// <returns>The sorted items.</returns>
    public IReadOnlyList<T> Sort(Comparison<T> comparison, PartialSorterOptions? options = null)
    {
        return _inner.Sort(comparison, options);
    }

    /// <summary>
    /// Sorts the items into the total order represented by <paramref name="comparer"/>.
    /// </summary>
    /// <param name="comparer">The total-order comparer. If omitted, <see cref="Comparer{T}.Default"/> is used.</param>
    /// <param name="options">Optional sorting configuration.</param>
    /// <returns>The sorted items.</returns>
    public IReadOnlyList<T> Sort(IComparer<T>? comparer = null, PartialSorterOptions? options = null)
    {
        return _inner.Sort(comparer, options);
    }

    /// <summary>
    /// Copies the precomputed topological order into a new array.
    /// </summary>
    /// <returns>A topological ordering compatible with the known comparisons.</returns>
    public T[] CopyTopologicalOrder()
    {
        return _inner.CopyTopologicalOrder();
    }
}
