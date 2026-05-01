namespace UBHeap;

/// <summary>
/// Thrown when the known comparisons do not form a directed acyclic graph.
/// </summary>
public sealed class PartialOrderCycleException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PartialOrderCycleException"/> class.
    /// </summary>
    public PartialOrderCycleException()
        : base("The known comparisons contain a cycle and therefore do not define a partial order.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PartialOrderCycleException"/> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    public PartialOrderCycleException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PartialOrderCycleException"/> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    /// <param name="innerException">The inner exception.</param>
    public PartialOrderCycleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

}
