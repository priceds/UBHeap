namespace UBHeap;

/// <summary>
/// Thrown when a total-order comparer contradicts a known comparison edge.
/// </summary>
public sealed class PartialOrderComparerException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PartialOrderComparerException"/> class.
    /// </summary>
    public PartialOrderComparerException()
        : base("The comparer is not compatible with the known partial order.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PartialOrderComparerException"/> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    public PartialOrderComparerException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PartialOrderComparerException"/> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    /// <param name="innerException">The inner exception.</param>
    public PartialOrderComparerException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

}
