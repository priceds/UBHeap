namespace UBHeap;

/// <summary>
/// Selects the practical algorithm used by <see cref="PartialSorter{T}"/>.
/// </summary>
public enum PartialSortStrategy
{
    /// <summary>
    /// Uses the paper-oriented path: find a longest path, sort only the residual vertices whose
    /// relative order is not already forced by the path and DAG, then reconstruct the full order.
    /// Falls back to the frontier strategy when no useful reduction is available.
    /// </summary>
    ReducedUnifiedBound = 0,

    /// <summary>
    /// Maintains only currently available source vertices in the heap. This is usually fastest for
    /// real dependency graphs because the heap size tracks the DAG frontier width.
    /// </summary>
    Frontier = 1,

    /// <summary>
    /// Pushes all items in a precomputed topological order, then pops all items from the heap.
    /// This mirrors the paper's UniTopSort outline most closely.
    /// </summary>
    PushAllTopological = 2
}
