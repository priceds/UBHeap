using System.Diagnostics.CodeAnalysis;

namespace UBHeap.Internal;

internal sealed class SplayAccessTreeHeapCore<T>
{
    private readonly IComparer<T> _comparer;
    private readonly bool _collectDiagnostics;
    private readonly List<PopRecord>? _popHistory;

    private Node? _root;
    private long _nextInsertionOrdinal;
    private long _nextPopOrdinal;
    private long _comparisonCount;
    private long _version;
    private double _lastUnifiedBoundCostEstimate = double.NaN;
    private int _lastAccessDepth;
    private int _lastAccessRotations;

    public SplayAccessTreeHeapCore(IComparer<T> comparer, bool collectDiagnostics)
    {
        _comparer = comparer;
        _collectDiagnostics = collectDiagnostics;
        _popHistory = collectDiagnostics ? new List<PopRecord>() : null;
    }

    public int Count { get; private set; }

    public void Push(T item)
    {
        var node = new Node(_nextInsertionOrdinal++, item)
        {
            Left = _root
        };

        if (_root is not null)
        {
            _root.Parent = node;
        }

        Update(node);
        _root = node;
        Count++;
        _version++;
    }

    public bool TryPeek([MaybeNullWhen(false)] out T item)
    {
        var min = _root?.SubtreeMin;
        if (min is null)
        {
            item = default;
            return false;
        }

        item = min.Item;
        return true;
    }

    public bool TryPop([MaybeNullWhen(false)] out T item)
    {
        var min = _root?.SubtreeMin;
        if (min is null)
        {
            item = default;
            return false;
        }

        item = min.Item;
        _lastAccessDepth = GetDepth(min);
        _lastAccessRotations = Splay(min);

        if (_collectDiagnostics)
        {
            _lastUnifiedBoundCostEstimate = ComputeUnifiedBoundCost(min.InsertionOrdinal, _nextPopOrdinal);
            _popHistory!.Add(new PopRecord(min.InsertionOrdinal, _nextPopOrdinal));
        }

        _nextPopOrdinal++;
        min.IsLive = false;
        min.Item = default!;
        min.LastPopOrdinal = _nextPopOrdinal - 1;
        Update(min);

        Count--;
        _version++;
        return true;
    }

    public void Clear()
    {
        _root = null;
        _nextInsertionOrdinal = 0;
        _nextPopOrdinal = 0;
        _comparisonCount = 0;
        _version++;
        _lastUnifiedBoundCostEstimate = double.NaN;
        _lastAccessDepth = 0;
        _lastAccessRotations = 0;
        _popHistory?.Clear();
        Count = 0;
    }

    public UBHeapDiagnostics GetDiagnostics()
    {
        return new UBHeapDiagnostics(
            Count,
            _nextInsertionOrdinal,
            _nextPopOrdinal,
            _comparisonCount,
            _lastUnifiedBoundCostEstimate,
            _lastAccessDepth,
            _lastAccessRotations,
            _version);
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

    private int CompareLiveNodes(Node x, Node y)
    {
        if (!x.IsLive)
        {
            return y.IsLive ? 1 : 0;
        }

        if (!y.IsLive)
        {
            return -1;
        }

        _comparisonCount++;
        var comparison = _comparer.Compare(x.Item, y.Item);
        return comparison != 0
            ? comparison
            : x.InsertionOrdinal.CompareTo(y.InsertionOrdinal);
    }

    private void Update(Node node)
    {
        node.SubtreeSize = 1;
        node.SubtreeLiveCount = node.IsLive ? 1 : 0;
        node.SubtreeMin = node.IsLive ? node : null;

        if (node.Left is not null)
        {
            node.SubtreeSize += node.Left.SubtreeSize;
            node.SubtreeLiveCount += node.Left.SubtreeLiveCount;
            node.SubtreeMin = SelectMinimum(node.SubtreeMin, node.Left.SubtreeMin);
        }

        if (node.Right is not null)
        {
            node.SubtreeSize += node.Right.SubtreeSize;
            node.SubtreeLiveCount += node.Right.SubtreeLiveCount;
            node.SubtreeMin = SelectMinimum(node.SubtreeMin, node.Right.SubtreeMin);
        }
    }

    private Node? SelectMinimum(Node? current, Node? candidate)
    {
        if (candidate is null)
        {
            return current;
        }

        if (current is null)
        {
            return candidate;
        }

        return CompareLiveNodes(candidate, current) < 0 ? candidate : current;
    }

    private static int GetDepth(Node node)
    {
        var depth = 0;
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            depth++;
        }

        return depth;
    }

    private int Splay(Node node)
    {
        var rotations = 0;

        while (node.Parent is not null)
        {
            var parent = node.Parent;
            var grandparent = parent.Parent;

            if (grandparent is null)
            {
                if (ReferenceEquals(node, parent.Left))
                {
                    RotateRight(parent);
                }
                else
                {
                    RotateLeft(parent);
                }

                rotations++;
                continue;
            }

            if (ReferenceEquals(node, parent.Left) && ReferenceEquals(parent, grandparent.Left))
            {
                RotateRight(grandparent);
                RotateRight(parent);
                rotations += 2;
            }
            else if (ReferenceEquals(node, parent.Right) && ReferenceEquals(parent, grandparent.Right))
            {
                RotateLeft(grandparent);
                RotateLeft(parent);
                rotations += 2;
            }
            else if (ReferenceEquals(node, parent.Right) && ReferenceEquals(parent, grandparent.Left))
            {
                RotateLeft(parent);
                RotateRight(grandparent);
                rotations += 2;
            }
            else
            {
                RotateRight(parent);
                RotateLeft(grandparent);
                rotations += 2;
            }
        }

        _root = node;
        return rotations;
    }

    private void RotateLeft(Node node)
    {
        var pivot = node.Right ?? throw new InvalidOperationException("Cannot rotate left without a right child.");
        node.Right = pivot.Left;
        if (pivot.Left is not null)
        {
            pivot.Left.Parent = node;
        }

        pivot.Parent = node.Parent;
        if (node.Parent is null)
        {
            _root = pivot;
        }
        else if (ReferenceEquals(node, node.Parent.Left))
        {
            node.Parent.Left = pivot;
        }
        else
        {
            node.Parent.Right = pivot;
        }

        pivot.Left = node;
        node.Parent = pivot;

        Update(node);
        Update(pivot);
    }

    private void RotateRight(Node node)
    {
        var pivot = node.Left ?? throw new InvalidOperationException("Cannot rotate right without a left child.");
        node.Left = pivot.Right;
        if (pivot.Right is not null)
        {
            pivot.Right.Parent = node;
        }

        pivot.Parent = node.Parent;
        if (node.Parent is null)
        {
            _root = pivot;
        }
        else if (ReferenceEquals(node, node.Parent.Left))
        {
            node.Parent.Left = pivot;
        }
        else
        {
            node.Parent.Right = pivot;
        }

        pivot.Right = node;
        node.Parent = pivot;

        Update(node);
        Update(pivot);
    }

    private readonly record struct PopRecord(long InsertionOrdinal, long PopOrdinal);

    private sealed class Node
    {
        public Node(long insertionOrdinal, T item)
        {
            InsertionOrdinal = insertionOrdinal;
            Item = item;
            IsLive = true;
            SubtreeMin = this;
            SubtreeSize = 1;
            SubtreeLiveCount = 1;
        }

        public long InsertionOrdinal { get; }

        public long LastPopOrdinal { get; set; } = -1;

        public T Item { get; set; }

        public bool IsLive { get; set; }

        public Node? Parent { get; set; }

        public Node? Left { get; set; }

        public Node? Right { get; set; }

        public Node? SubtreeMin { get; set; }

        public int SubtreeSize { get; set; }

        public int SubtreeLiveCount { get; set; }
    }
}
