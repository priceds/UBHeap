namespace UBHeap.Internal;

internal sealed class AdaptiveFrontierQueue<T>
{
    private const int TinyUnsortedLimit = 16;
    private const int Arity = 4;
    private const int Log2Arity = 2;

    private readonly T[] _items;
    private readonly IComparer<T> _comparer;

    private int[] _entries;
    private bool _useHeap;

    public AdaptiveFrontierQueue(T[] items, IComparer<T> comparer, int initialCapacity = 0)
    {
        _items = items;
        _comparer = comparer;
        _entries = new int[Math.Max(4, initialCapacity)];
    }

    public int Count { get; private set; }

    public void Push(int itemIndex)
    {
        EnsureCapacity(Count + 1);

        if (_useHeap)
        {
            MoveUp(Count, itemIndex);
            Count++;
            return;
        }

        if (Count < TinyUnsortedLimit)
        {
            _entries[Count] = itemIndex;
            Count++;
            return;
        }

        _entries[Count] = itemIndex;
        Count++;
        _useHeap = true;
        Heapify();
    }

    public bool TryPop(out int itemIndex)
    {
        if (Count == 0)
        {
            itemIndex = default;
            return false;
        }

        if (_useHeap)
        {
            itemIndex = _entries[0];
            Count--;

            if (Count > 0)
            {
                var last = _entries[Count];
                if (Count <= TinyUnsortedLimit)
                {
                    _entries[0] = last;
                    _useHeap = false;
                }
                else
                {
                    MoveDown(0, last);
                }
            }

            return true;
        }

        var minIndex = 0;
        for (var i = 1; i < Count; i++)
        {
            if (Compare(_entries[i], _entries[minIndex]) < 0)
            {
                minIndex = i;
            }
        }

        itemIndex = _entries[minIndex];
        Count--;
        if (minIndex != Count)
        {
            _entries[minIndex] = _entries[Count];
        }

        return true;
    }

    private void EnsureCapacity(int capacity)
    {
        if (_entries.Length >= capacity)
        {
            return;
        }

        var newCapacity = Math.Max(capacity, _entries.Length * 2);
        Array.Resize(ref _entries, newCapacity);
    }

    private void MoveUp(int nodeIndex, int itemIndex)
    {
        while (nodeIndex > 0)
        {
            var parentIndex = GetParentIndex(nodeIndex);
            var parent = _entries[parentIndex];

            if (Compare(itemIndex, parent) >= 0)
            {
                break;
            }

            _entries[nodeIndex] = parent;
            nodeIndex = parentIndex;
        }

        _entries[nodeIndex] = itemIndex;
    }

    private void Heapify()
    {
        for (var index = GetParentIndex(Count - 1); index >= 0; index--)
        {
            MoveDown(index, _entries[index]);
        }
    }

    private void MoveDown(int nodeIndex, int itemIndex)
    {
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
                if (Compare(nextChild, minChild) < 0)
                {
                    minChild = nextChild;
                    minChildIndex = nextChildIndex;
                }
            }

            if (Compare(itemIndex, minChild) <= 0)
            {
                break;
            }

            _entries[nodeIndex] = minChild;
            nodeIndex = minChildIndex;
        }

        _entries[nodeIndex] = itemIndex;
    }

    private int Compare(int leftIndex, int rightIndex)
    {
        var comparison = _comparer.Compare(_items[leftIndex], _items[rightIndex]);
        return comparison != 0 ? comparison : leftIndex.CompareTo(rightIndex);
    }

    private static int GetParentIndex(int index) => (index - 1) >> Log2Arity;

    private static int GetFirstChildIndex(int index) => (index << Log2Arity) + 1;
}
