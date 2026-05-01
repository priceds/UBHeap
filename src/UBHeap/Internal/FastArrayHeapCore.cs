using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace UBHeap.Internal;

internal sealed class FastArrayHeapCore<T>
{
    private const int Arity = 4;
    private const int Log2Arity = 2;
    private const int DefaultCapacity = 4;

    private readonly IComparer<T>? _customComparer;
    private readonly bool _stableOrdering;
    private readonly bool _collectDiagnostics;
    private readonly List<PopRecord>? _popHistory;

    private Entry[] _entries;
    private long _nextInsertionOrdinal;
    private long _nextPopOrdinal;
    private long _comparisonCount;
    private long _version;
    private double _lastUnifiedBoundCostEstimate = double.NaN;
    private int _lastPopSiftDistance;
    private int _lastPopMoveCount;

    public FastArrayHeapCore(
        IComparer<T>? comparer,
        bool collectDiagnostics,
        bool stableOrdering,
        int initialCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);

        _customComparer = ReferenceEquals(comparer, Comparer<T>.Default) ? null : comparer;
        _collectDiagnostics = collectDiagnostics;
        _stableOrdering = stableOrdering;
        _entries = initialCapacity == 0 ? Array.Empty<Entry>() : new Entry[initialCapacity];
        _popHistory = collectDiagnostics ? new List<PopRecord>() : null;
    }

    public int Count { get; private set; }

    public int Capacity => _entries.Length;

    public void EnsureCapacity(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        if (_entries.Length < capacity)
        {
            Grow(capacity);
        }
    }

    public void TrimExcess()
    {
        if (Count == _entries.Length)
        {
            return;
        }

        if (Count == 0)
        {
            _entries = Array.Empty<Entry>();
            return;
        }

        Array.Resize(ref _entries, Count);
    }

    public void Push(T item)
    {
        EnsureAdditionalCapacity(1);
        var entry = new Entry(item, _nextInsertionOrdinal++);
        MoveUp(Count, entry);
        Count++;
        _version++;
    }

    public void PushRange(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (Count == 0 && TryGetCount(items, out var knownCount))
        {
            EnsureCapacity(knownCount);

            var index = 0;
            foreach (var item in items)
            {
                _entries[index++] = new Entry(item, _nextInsertionOrdinal++);
            }

            Count = index;
            Heapify();
            _version += index;
            return;
        }

        foreach (var item in items)
        {
            Push(item);
        }
    }

    public bool TryPeek([MaybeNullWhen(false)] out T item)
    {
        if (Count == 0)
        {
            item = default;
            return false;
        }

        item = _entries[0].Item;
        return true;
    }

    public bool TryPop([MaybeNullWhen(false)] out T item)
    {
        if (Count == 0)
        {
            item = default;
            return false;
        }

        var root = _entries[0];
        item = root.Item;

        if (_collectDiagnostics)
        {
            _lastUnifiedBoundCostEstimate = ComputeUnifiedBoundCost(root.InsertionOrdinal, _nextPopOrdinal);
            _popHistory!.Add(new PopRecord(root.InsertionOrdinal, _nextPopOrdinal));
        }

        _nextPopOrdinal++;
        Count--;

        if (Count > 0)
        {
            var last = _entries[Count];
            _lastPopSiftDistance = MoveDown(0, last);
        }
        else
        {
            _lastPopSiftDistance = 0;
            _lastPopMoveCount = 0;
        }

        ClearEntry(Count);
        _version++;
        return true;
    }

    public void Clear()
    {
        if (RuntimeHelpers.IsReferenceOrContainsReferences<Entry>())
        {
            Array.Clear(_entries, 0, Count);
        }

        Count = 0;
        _nextInsertionOrdinal = 0;
        _nextPopOrdinal = 0;
        _comparisonCount = 0;
        _version++;
        _lastUnifiedBoundCostEstimate = double.NaN;
        _lastPopSiftDistance = 0;
        _lastPopMoveCount = 0;
        _popHistory?.Clear();
    }

    public UBHeapDiagnostics GetDiagnostics()
    {
        return new UBHeapDiagnostics(
            Count,
            _nextInsertionOrdinal,
            _nextPopOrdinal,
            _comparisonCount,
            _lastUnifiedBoundCostEstimate,
            _lastPopSiftDistance,
            _lastPopMoveCount,
            _version);
    }

    private static bool TryGetCount(IEnumerable<T> items, out int count)
    {
        switch (items)
        {
            case ICollection<T> collection:
                count = collection.Count;
                return true;
            case IReadOnlyCollection<T> collection:
                count = collection.Count;
                return true;
            default:
                count = 0;
                return false;
        }
    }

    private void Heapify()
    {
        if (Count <= 1)
        {
            return;
        }

        for (var index = GetParentIndex(Count - 1); index >= 0; index--)
        {
            MoveDown(index, _entries[index]);
        }
    }

    private void EnsureAdditionalCapacity(int additionalCount)
    {
        var requiredCapacity = Count + additionalCount;
        if (_entries.Length < requiredCapacity)
        {
            Grow(requiredCapacity);
        }
    }

    private void Grow(int requiredCapacity)
    {
        var newCapacity = _entries.Length == 0 ? DefaultCapacity : _entries.Length * 2;
        if ((uint)newCapacity > Array.MaxLength)
        {
            newCapacity = Array.MaxLength;
        }

        if (newCapacity < requiredCapacity)
        {
            newCapacity = requiredCapacity;
        }

        Array.Resize(ref _entries, newCapacity);
    }

    private void MoveUp(int nodeIndex, Entry entry)
    {
        while (nodeIndex > 0)
        {
            var parentIndex = GetParentIndex(nodeIndex);
            var parent = _entries[parentIndex];

            if (CompareEntries(entry, parent) >= 0)
            {
                break;
            }

            _entries[nodeIndex] = parent;
            nodeIndex = parentIndex;
        }

        _entries[nodeIndex] = entry;
    }

    private int MoveDown(int nodeIndex, Entry entry)
    {
        var siftDistance = 0;
        _lastPopMoveCount = 0;

        while (true)
        {
            var childIndex = GetFirstChildIndex(nodeIndex);
            if (childIndex >= Count)
            {
                break;
            }

            var minChildIndex = childIndex;
            var lastChildIndex = Math.Min(childIndex + Arity, Count);
            var minChild = _entries[minChildIndex];

            for (var nextChildIndex = childIndex + 1; nextChildIndex < lastChildIndex; nextChildIndex++)
            {
                var nextChild = _entries[nextChildIndex];
                if (CompareEntries(nextChild, minChild) < 0)
                {
                    minChild = nextChild;
                    minChildIndex = nextChildIndex;
                }
            }

            if (CompareEntries(entry, minChild) <= 0)
            {
                break;
            }

            _entries[nodeIndex] = minChild;
            nodeIndex = minChildIndex;
            siftDistance++;
            _lastPopMoveCount++;
        }

        _entries[nodeIndex] = entry;
        return siftDistance;
    }

    private int CompareEntries(Entry left, Entry right)
    {
        _comparisonCount++;
        var comparison = _customComparer is null
            ? Comparer<T>.Default.Compare(left.Item, right.Item)
            : _customComparer.Compare(left.Item, right.Item);

        if (comparison != 0 || !_stableOrdering)
        {
            return comparison;
        }

        return left.InsertionOrdinal.CompareTo(right.InsertionOrdinal);
    }

    private double ComputeUnifiedBoundCost(long insertionOrdinal, long popOrdinal)
    {
        if (_popHistory is null || _popHistory.Count == 0)
        {
            return 1d;
        }

        var best = double.PositiveInfinity;
        foreach (var previous in _popHistory)
        {
            var insertionDistance = Math.Abs(insertionOrdinal - previous.InsertionOrdinal);
            var popDistance = popOrdinal - previous.PopOrdinal;
            if (insertionDistance <= 0 || popDistance <= 0)
            {
                continue;
            }

            var candidate = 1d + Math.Log2(insertionDistance) + Math.Log2(popDistance);
            if (candidate < best)
            {
                best = candidate;
            }
        }

        return double.IsPositiveInfinity(best) ? 1d : best;
    }

    private void ClearEntry(int index)
    {
        if (RuntimeHelpers.IsReferenceOrContainsReferences<Entry>())
        {
            _entries[index] = default;
        }
    }

    private static int GetParentIndex(int index) => (index - 1) >> Log2Arity;

    private static int GetFirstChildIndex(int index) => (index << Log2Arity) + 1;

    private readonly record struct PopRecord(long InsertionOrdinal, long PopOrdinal);

    private readonly struct Entry
    {
        public Entry(T item, long insertionOrdinal)
        {
            Item = item;
            InsertionOrdinal = insertionOrdinal;
        }

        public T Item { get; }

        public long InsertionOrdinal { get; }
    }
}
