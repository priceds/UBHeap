namespace UBHeap;

/// <summary>
/// Configures a <see cref="UBHeap{T}"/> instance.
/// </summary>
public sealed class UBHeapOptions
{
    /// <summary>
    /// Gets default options: unsynchronized operations and diagnostics disabled.
    /// </summary>
    public static UBHeapOptions Default { get; } = new();

    /// <summary>
    /// Gets a value indicating whether public heap operations should be guarded by a monitor lock.
    /// </summary>
    /// <remarks>
    /// Enable this when multiple threads may call <see cref="UBHeap{T}.Push(T)"/>,
    /// <see cref="UBHeap{T}.TryPeek(out T)"/>, or
    /// <see cref="UBHeap{T}.TryPop(out T)"/> concurrently on the same instance.
    /// </remarks>
    public bool IsSynchronized { get; init; }

    /// <summary>
    /// Gets a value indicating whether the heap should collect comparison and unified-bound diagnostics.
    /// </summary>
    /// <remarks>
    /// Exact unified-bound diagnostics scan the previously popped items on each pop, so this should stay
    /// disabled for throughput-sensitive production paths.
    /// </remarks>
    public bool CollectDiagnostics { get; init; }

    /// <summary>
    /// Gets a value indicating whether equal-priority items should be removed in insertion order.
    /// </summary>
    /// <remarks>
    /// The default is <see langword="false"/> to match the raw-speed posture of
    /// <see cref="PriorityQueue{TElement, TPriority}"/>. Enable this when deterministic equal-key
    /// ordering matters more than the last few cycles.
    /// </remarks>
    public bool StableOrdering { get; init; }
}
