namespace UBHeap;

/// <summary>
/// Captures low-level counters for a <see cref="UBHeap{T}"/> instance.
/// </summary>
/// <param name="Count">The number of live items currently stored in the heap.</param>
/// <param name="TotalPushed">The number of successful push operations.</param>
/// <param name="TotalPopped">The number of successful pop operations.</param>
/// <param name="ComparisonCount">The number of item comparer calls performed by the core.</param>
/// <param name="LastUnifiedBoundCostEstimate">
/// The exact Definition 1 cost expression for the most recent pop when diagnostics are enabled;
/// otherwise <see cref="double.NaN"/>.
/// </param>
/// <param name="LastPopSiftDistance">The number of heap levels traversed while repairing the most recent pop.</param>
/// <param name="LastPopMoveCount">The number of entry moves performed while repairing the most recent pop.</param>
/// <param name="StructuralVersion">A monotonically increasing version for successful heap mutations.</param>
public readonly record struct UBHeapDiagnostics(
    int Count,
    long TotalPushed,
    long TotalPopped,
    long ComparisonCount,
    double LastUnifiedBoundCostEstimate,
    int LastPopSiftDistance,
    int LastPopMoveCount,
    long StructuralVersion);
