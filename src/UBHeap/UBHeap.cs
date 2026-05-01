using System.Diagnostics.CodeAnalysis;
using UBHeap.Internal;

namespace UBHeap;

/// <summary>
/// A generic min-priority queue inspired by unified-bound heaps.
/// </summary>
/// <typeparam name="T">The item type stored in the heap.</typeparam>
/// <remarks>
/// Items are ordered by the supplied <see cref="IComparer{T}"/>. Equal-priority items are unordered
/// by default, matching the performance posture of <see cref="PriorityQueue{TElement, TPriority}"/>.
/// Enable <see cref="UBHeapOptions.StableOrdering"/> when equal keys must be removed in
/// insertion order.
/// </remarks>
public sealed class UBHeap<T>
{
    private readonly FastArrayHeapCore<T> _core;
    private readonly object? _syncRoot;

    /// <summary>
    /// Initializes a new instance of the <see cref="UBHeap{T}"/> class.
    /// </summary>
    /// <param name="comparer">The comparer used to order items, or <see langword="null"/> for the default comparer.</param>
    /// <param name="options">Optional heap configuration.</param>
    public UBHeap(IComparer<T>? comparer = null, UBHeapOptions? options = null)
        : this(0, comparer, options)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UBHeap{T}"/> class.
    /// </summary>
    /// <param name="capacity">The initial number of items the heap can store without resizing.</param>
    /// <param name="comparer">The comparer used to order items, or <see langword="null"/> for the default comparer.</param>
    /// <param name="options">Optional heap configuration.</param>
    public UBHeap(int capacity, IComparer<T>? comparer = null, UBHeapOptions? options = null)
    {
        options ??= UBHeapOptions.Default;
        _core = new FastArrayHeapCore<T>(
            comparer,
            options.CollectDiagnostics,
            options.StableOrdering,
            capacity);
        _syncRoot = options.IsSynchronized ? new object() : null;
    }

    /// <summary>
    /// Gets the number of live items currently stored in the heap.
    /// </summary>
    public int Count
    {
        get
        {
            if (_syncRoot is null)
            {
                return _core.Count;
            }

            lock (_syncRoot)
            {
                return _core.Count;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the heap is empty.
    /// </summary>
    public bool IsEmpty => Count == 0;

    /// <summary>
    /// Gets the number of items the heap can store without resizing.
    /// </summary>
    public int Capacity
    {
        get
        {
            if (_syncRoot is null)
            {
                return _core.Capacity;
            }

            lock (_syncRoot)
            {
                return _core.Capacity;
            }
        }
    }

    /// <summary>
    /// Gets low-level diagnostic counters for this heap.
    /// </summary>
    public UBHeapDiagnostics Diagnostics
    {
        get
        {
            if (_syncRoot is null)
            {
                return _core.GetDiagnostics();
            }

            lock (_syncRoot)
            {
                return _core.GetDiagnostics();
            }
        }
    }

    /// <summary>
    /// Adds an item to the heap.
    /// </summary>
    /// <param name="item">The item to add.</param>
    public void Push(T item)
    {
        if (_syncRoot is null)
        {
            _core.Push(item);
            return;
        }

        lock (_syncRoot)
        {
            _core.Push(item);
        }
    }

    /// <summary>
    /// Adds a sequence of items to the heap.
    /// </summary>
    /// <param name="items">The items to add.</param>
    public void PushRange(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (_syncRoot is null)
        {
            _core.PushRange(items);
            return;
        }

        lock (_syncRoot)
        {
            _core.PushRange(items);
        }
    }

    /// <summary>
    /// Ensures that the heap can store at least <paramref name="capacity"/> items without resizing.
    /// </summary>
    /// <param name="capacity">The desired capacity.</param>
    public void EnsureCapacity(int capacity)
    {
        if (_syncRoot is null)
        {
            _core.EnsureCapacity(capacity);
            return;
        }

        lock (_syncRoot)
        {
            _core.EnsureCapacity(capacity);
        }
    }

    /// <summary>
    /// Reduces the backing storage to the current item count when possible.
    /// </summary>
    public void TrimExcess()
    {
        if (_syncRoot is null)
        {
            _core.TrimExcess();
            return;
        }

        lock (_syncRoot)
        {
            _core.TrimExcess();
        }
    }

    /// <summary>
    /// Returns the current minimum item without removing it.
    /// </summary>
    /// <param name="item">When this method returns, contains the current minimum item if one exists.</param>
    /// <returns><see langword="true"/> when an item was found; otherwise <see langword="false"/>.</returns>
    public bool TryPeek([MaybeNullWhen(false)] out T item)
    {
        if (_syncRoot is null)
        {
            return _core.TryPeek(out item);
        }

        lock (_syncRoot)
        {
            return _core.TryPeek(out item);
        }
    }

    /// <summary>
    /// Returns the current minimum item without removing it.
    /// </summary>
    /// <returns>The current minimum item.</returns>
    /// <exception cref="InvalidOperationException">The heap is empty.</exception>
    public T Peek()
    {
        if (TryPeek(out var item))
        {
            return item;
        }

        throw new InvalidOperationException("The heap is empty.");
    }

    /// <summary>
    /// Removes and returns the current minimum item.
    /// </summary>
    /// <param name="item">When this method returns, contains the removed item if one exists.</param>
    /// <returns><see langword="true"/> when an item was removed; otherwise <see langword="false"/>.</returns>
    public bool TryPop([MaybeNullWhen(false)] out T item)
    {
        if (_syncRoot is null)
        {
            return _core.TryPop(out item);
        }

        lock (_syncRoot)
        {
            return _core.TryPop(out item);
        }
    }

    /// <summary>
    /// Removes and returns the current minimum item.
    /// </summary>
    /// <returns>The removed minimum item.</returns>
    /// <exception cref="InvalidOperationException">The heap is empty.</exception>
    public T Pop()
    {
        if (TryPop(out var item))
        {
            return item;
        }

        throw new InvalidOperationException("The heap is empty.");
    }

    /// <summary>
    /// Removes all items in priority order and returns them as a list.
    /// </summary>
    /// <returns>The removed items in sorted order.</returns>
    public List<T> DrainToList()
    {
        if (_syncRoot is null)
        {
            return DrainCore();
        }

        lock (_syncRoot)
        {
            return DrainCore();
        }
    }

    /// <summary>
    /// Removes all items and resets all diagnostic counters.
    /// </summary>
    public void Clear()
    {
        if (_syncRoot is null)
        {
            _core.Clear();
            return;
        }

        lock (_syncRoot)
        {
            _core.Clear();
        }
    }

    private List<T> DrainCore()
    {
        var result = new List<T>(_core.Count);
        while (_core.TryPop(out var item))
        {
            result.Add(item);
        }

        return result;
    }
}
