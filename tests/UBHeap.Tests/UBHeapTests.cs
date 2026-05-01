using Xunit;

namespace UBHeap.Tests;

public sealed class UBHeapTests
{
    [Fact]
    public void Pop_ReturnsItemsInComparerOrder()
    {
        var values = new[] { 9, 1, 7, 3, 3, 0, 8, 2, 6, 5, 4 };
        var heap = new UBHeap<int>();

        heap.PushRange(values);

        Assert.Equal(values.Order().ToArray(), heap.DrainToList());
        Assert.True(heap.IsEmpty);
    }

    [Fact]
    public void UBHeapShortName_ReturnsItemsInComparerOrder()
    {
        var heap = new UBHeap<int>();

        heap.PushRange(new[] { 3, 1, 2 });

        Assert.Equal(new[] { 1, 2, 3 }, heap.DrainToList());
    }

    [Fact]
    public void Pop_IsStableWhenComparerReportsEqualPriorities()
    {
        var comparer = Comparer<Job>.Create((left, right) => left.Priority.CompareTo(right.Priority));
        var heap = new UBHeap<Job>(
            comparer,
            new UBHeapOptions { StableOrdering = true });

        heap.Push(new Job(1, "first"));
        heap.Push(new Job(1, "second"));
        heap.Push(new Job(0, "urgent"));
        heap.Push(new Job(1, "third"));

        Assert.Equal("urgent", heap.Pop().Name);
        Assert.Equal("first", heap.Pop().Name);
        Assert.Equal("second", heap.Pop().Name);
        Assert.Equal("third", heap.Pop().Name);
    }

    [Fact]
    public void TryMethods_ReturnFalseForEmptyHeap()
    {
        var heap = new UBHeap<int>();

        Assert.False(heap.TryPeek(out _));
        Assert.False(heap.TryPop(out _));
        Assert.Throws<InvalidOperationException>(() => heap.Peek());
        Assert.Throws<InvalidOperationException>(() => heap.Pop());
    }

    [Fact]
    public void SynchronizedHeap_AllowsConcurrentPushes()
    {
        var heap = new UBHeap<int>(
            options: new UBHeapOptions { IsSynchronized = true });

        Parallel.For(0, 1_000, heap.Push);

        Assert.Equal(Enumerable.Range(0, 1_000), heap.DrainToList());
    }

    [Fact]
    public void Diagnostics_CountPushesPopsAndUnifiedCost()
    {
        var heap = new UBHeap<int>(
            options: new UBHeapOptions { CollectDiagnostics = true });

        heap.PushRange(new[] { 2, 0, 1 });
        Assert.Equal(0, heap.Pop());
        Assert.Equal(1, heap.Pop());

        var diagnostics = heap.Diagnostics;
        Assert.Equal(3, diagnostics.TotalPushed);
        Assert.Equal(2, diagnostics.TotalPopped);
        Assert.False(double.IsNaN(diagnostics.LastUnifiedBoundCostEstimate));
    }

    [Fact]
    public void CapacityControls_BackArrayStorage()
    {
        var heap = new UBHeap<int>(capacity: 128);

        Assert.True(heap.Capacity >= 128);

        heap.PushRange(Enumerable.Range(0, 16).Reverse());
        Assert.Equal(Enumerable.Range(0, 16), heap.DrainToList());

        heap.TrimExcess();
        Assert.Equal(0, heap.Count);
    }

    private readonly record struct Job(int Priority, string Name);
}
