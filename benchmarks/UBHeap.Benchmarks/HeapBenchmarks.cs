using BenchmarkDotNet.Attributes;

namespace UBHeap.Benchmarks;

[MemoryDiagnoser]
public class HeapBenchmarks
{
    private int[] _values = Array.Empty<int>();

    [Params(1_024, 16_384)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(1729);
        _values = Enumerable.Range(0, Count)
            .Select(_ => random.Next())
            .ToArray();
    }

    [Benchmark]
    public long UBHeap()
    {
        var heap = new UBHeap<int>();
        heap.PushRange(_values);

        long checksum = 0;
        while (heap.TryPop(out var value))
        {
            checksum += value;
        }

        return checksum;
    }

    [Benchmark(Baseline = true)]
    public long DotNetPriorityQueue()
    {
        var queue = new PriorityQueue<int, int>();
        foreach (var value in _values)
        {
            queue.Enqueue(value, value);
        }

        long checksum = 0;
        while (queue.TryDequeue(out var value, out _))
        {
            checksum += value;
        }

        return checksum;
    }

    [Benchmark]
    public long SortedSet()
    {
        var set = new SortedSet<(int Value, int Tie)>();
        for (var i = 0; i < _values.Length; i++)
        {
            set.Add((_values[i], i));
        }

        long checksum = 0;
        while (set.Count > 0)
        {
            var value = set.Min;
            set.Remove(value);
            checksum += value.Value;
        }

        return checksum;
    }
}
