namespace UBHeap;

/// <summary>
/// Configures a <see cref="PartialSorter{T}"/> sorting run.
/// </summary>
public sealed class PartialSorterOptions
{
    /// <summary>
    /// Gets default options for production sorting.
    /// </summary>
    public static PartialSorterOptions Default { get; } = new();

    /// <summary>
    /// Gets the sorting strategy. The default is <see cref="PartialSortStrategy.ReducedUnifiedBound"/>.
    /// </summary>
    public PartialSortStrategy Strategy { get; init; } = PartialSortStrategy.ReducedUnifiedBound;

    /// <summary>
    /// Gets a value indicating whether the supplied total-order comparer should be checked against
    /// every known comparison before sorting.
    /// </summary>
    /// <remarks>
    /// Validation costs one comparer call per edge. Leave disabled on hot paths when the caller
    /// already guarantees compatibility.
    /// </remarks>
    public bool ValidateComparerAgainstGraph { get; init; }

    /// <summary>
    /// Gets options used for the internal <see cref="UBHeap{T}"/> instances.
    /// </summary>
    public UBHeapOptions? HeapOptions { get; init; }
}
