namespace UBHeap;

/// <summary>
/// Represents one known comparison from a smaller item to a larger item in a partial order.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Smaller">The item that must appear earlier in every compatible total order.</param>
/// <param name="Larger">The item that must appear later in every compatible total order.</param>
public readonly record struct KnownComparison<T>(T Smaller, T Larger);
