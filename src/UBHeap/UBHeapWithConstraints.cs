namespace UBHeap;

/// <summary>
/// Constraint-first facade for UBHeap partial-order sorting.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <remarks>
/// This type exists for discoverability when the user thinks in terms of a heap plus known
/// precedence constraints. <see cref="PartialOrderSorter{T}"/> is the canonical API name.
/// </remarks>
public sealed class UBHeapWithConstraints<T>
    where T : notnull
{
    private readonly PartialOrderSorter<T> _sorter;

    private UBHeapWithConstraints(PartialOrderSorter<T> sorter)
    {
        _sorter = sorter;
    }

    /// <summary>
    /// Gets the number of constrained items.
    /// </summary>
    public int Count => _sorter.Count;

    /// <summary>
    /// Gets the number of unique known comparison edges.
    /// </summary>
    public int EdgeCount => _sorter.EdgeCount;

    /// <summary>
    /// Creates a constrained heap facade from known comparison edges.
    /// </summary>
    /// <param name="knownComparisons">Edges of the comparison DAG, from smaller item to larger item.</param>
    /// <param name="items">Optional isolated or preferred-order items to include in addition to edge endpoints.</param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A constrained UBHeap facade.</returns>
    public static UBHeapWithConstraints<T> FromEdges(
        IEnumerable<KnownComparison<T>> knownComparisons,
        IEnumerable<T>? items = null,
        IEqualityComparer<T>? equalityComparer = null)
    {
        return new UBHeapWithConstraints<T>(
            PartialOrderSorter<T>.FromEdges(knownComparisons, items, equalityComparer));
    }

    /// <summary>
    /// Creates a constrained heap facade from a predecessor adjacency map.
    /// </summary>
    /// <param name="predecessorsByItem">
    /// A map where each key is an item and each value is the set of items that must precede it.
    /// </param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A constrained UBHeap facade.</returns>
    public static UBHeapWithConstraints<T> FromPredecessors(
        IReadOnlyDictionary<T, IEnumerable<T>> predecessorsByItem,
        IEqualityComparer<T>? equalityComparer = null)
    {
        return new UBHeapWithConstraints<T>(
            PartialOrderSorter<T>.FromPredecessors(predecessorsByItem, equalityComparer));
    }

    /// <summary>
    /// Creates a constrained heap facade from a successor adjacency map.
    /// </summary>
    /// <param name="successorsByItem">
    /// A map where each key is an item and each value is the set of items that must follow it.
    /// </param>
    /// <param name="equalityComparer">The equality comparer used to identify graph vertices.</param>
    /// <returns>A constrained UBHeap facade.</returns>
    public static UBHeapWithConstraints<T> FromSuccessors(
        IReadOnlyDictionary<T, IEnumerable<T>> successorsByItem,
        IEqualityComparer<T>? equalityComparer = null)
    {
        return new UBHeapWithConstraints<T>(
            PartialOrderSorter<T>.FromSuccessors(successorsByItem, equalityComparer));
    }

    /// <summary>
    /// Produces the sorted order represented by <paramref name="comparer"/>, respecting all known constraints.
    /// </summary>
    /// <param name="comparer">The total-order comparer. If omitted, <see cref="Comparer{T}.Default"/> is used.</param>
    /// <param name="options">Optional sorting configuration.</param>
    /// <returns>The sorted items.</returns>
    public IReadOnlyList<T> DrainSorted(IComparer<T>? comparer = null, PartialSorterOptions? options = null)
    {
        return _sorter.Sort(comparer, options);
    }
}
