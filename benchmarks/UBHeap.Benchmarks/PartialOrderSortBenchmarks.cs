using BenchmarkDotNet.Attributes;

namespace UBHeap.Benchmarks;

[MemoryDiagnoser]
public class PartialOrderSortBenchmarks
{
    private PartialSorter<int> _sorter = null!;
    private int[][] _successors = Array.Empty<int[]>();
    private int[] _predecessorCounts = Array.Empty<int>();
    private int[] _items = Array.Empty<int>();

    [Params(4_096, 32_768)]
    public int Count { get; set; }

    [Params(8, 32)]
    public int Width { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _items = Enumerable.Range(0, Count).ToArray();
        var edges = new List<KnownComparison<int>>();
        var successorLists = new List<int>[Count];
        _predecessorCounts = new int[Count];

        for (var i = 0; i < Count; i++)
        {
            successorLists[i] = new List<int>();
        }

        for (var i = 0; i + Width < Count; i++)
        {
            edges.Add(new KnownComparison<int>(i, i + Width));
            successorLists[i].Add(i + Width);
            _predecessorCounts[i + Width]++;
        }

        _successors = successorLists.Select(static list => list.ToArray()).ToArray();
        _sorter = PartialSorter<int>.FromEdges(edges, _items);
    }

    [Benchmark]
    public long UBHeapPartialSorter()
    {
        var sorted = _sorter.Sort(Comparer<int>.Default);
        return Checksum(sorted);
    }

    [Benchmark(Baseline = true)]
    public long DotNetPriorityQueueFrontier()
    {
        var remaining = new int[_predecessorCounts.Length];
        Array.Copy(_predecessorCounts, remaining, remaining.Length);

        var queue = new PriorityQueue<int, int>();
        for (var i = 0; i < remaining.Length; i++)
        {
            if (remaining[i] == 0)
            {
                queue.Enqueue(i, i);
            }
        }

        var sorted = new int[_items.Length];
        var count = 0;
        while (queue.TryDequeue(out var item, out _))
        {
            sorted[count++] = item;
            foreach (var successor in _successors[item])
            {
                remaining[successor]--;
                if (remaining[successor] == 0)
                {
                    queue.Enqueue(successor, successor);
                }
            }
        }

        return Checksum(sorted);
    }

    [Benchmark]
    public long FullPriorityQueueSortIgnoringPartialOrder()
    {
        var queue = new PriorityQueue<int, int>();
        foreach (var item in _items)
        {
            queue.Enqueue(item, item);
        }

        var sorted = new int[_items.Length];
        var count = 0;
        while (queue.TryDequeue(out var item, out _))
        {
            sorted[count++] = item;
        }

        return Checksum(sorted);
    }

    private static long Checksum(IReadOnlyList<int> values)
    {
        long checksum = 0;
        foreach (var value in values)
        {
            checksum += value;
        }

        return checksum;
    }
}
