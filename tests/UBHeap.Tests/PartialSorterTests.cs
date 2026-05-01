using Xunit;

namespace UBHeap.Tests;

public sealed class PartialSorterTests
{
    [Fact]
    public void FromEdges_SortsCompatibleTotalOrder()
    {
        var sorter = PartialSorter<int>.FromEdges(
            new[]
            {
                new KnownComparison<int>(0, 2),
                new KnownComparison<int>(1, 2),
                new KnownComparison<int>(2, 4)
            },
            items: new[] { 0, 1, 2, 3, 4 });

        var sorted = sorter.Sort(Comparer<int>.Default);

        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, sorted);
        Assert.Equal(5, sorter.Count);
        Assert.Equal(3, sorter.EdgeCount);
    }

    [Fact]
    public void FromPredecessors_IncludesItemsThatOnlyAppearAsPredecessors()
    {
        var sorter = PartialSorter<string>.FromPredecessors(
            new Dictionary<string, IEnumerable<string>>
            {
                ["compile"] = new[] { "restore" },
                ["test"] = new[] { "compile" }
            });

        var topological = sorter.CopyTopologicalOrder();

        Assert.Contains("restore", topological);
        Assert.Contains("compile", topological);
        Assert.Contains("test", topological);
    }

    [Fact]
    public void FromEdges_ThrowsForCycle()
    {
        Assert.Throws<PartialOrderCycleException>(() =>
            PartialSorter<int>.FromEdges(
                new[]
                {
                    new KnownComparison<int>(1, 2),
                    new KnownComparison<int>(2, 1)
                }));
    }

    [Fact]
    public void Sort_CanValidateComparerAgainstKnownComparisons()
    {
        var sorter = PartialSorter<int>.FromEdges(new[] { new KnownComparison<int>(1, 2) });
        var reverse = Comparer<int>.Create((left, right) => right.CompareTo(left));

        Assert.Throws<PartialOrderComparerException>(() =>
            sorter.Sort(
                reverse,
                new PartialSorterOptions { ValidateComparerAgainstGraph = true }));
    }

    [Fact]
    public void FrontierStrategy_UsesNoValueComparisonsForSingleKnownPath()
    {
        var edges = Enumerable.Range(0, 99)
            .Select(i => new KnownComparison<int>(i, i + 1));
        var sorter = PartialSorter<int>.FromEdges(edges, Enumerable.Range(0, 100));
        var comparisons = 0;
        var comparer = Comparer<int>.Create((left, right) =>
        {
            comparisons++;
            return left.CompareTo(right);
        });

        var sorted = sorter.Sort(comparer);

        Assert.Equal(Enumerable.Range(0, 100), sorted);
        Assert.Equal(0, comparisons);
    }

    [Fact]
    public void ReducedUnifiedBoundStrategy_UsesNoValueComparisonsForSingleKnownPath()
    {
        var edges = Enumerable.Range(0, 99)
            .Select(i => new KnownComparison<int>(i, i + 1));
        var sorter = PartialOrderSorter<int>.FromEdges(edges, Enumerable.Range(0, 100));
        var comparisons = 0;
        var comparer = Comparer<int>.Create((left, right) =>
        {
            comparisons++;
            return left.CompareTo(right);
        });

        var sorted = sorter.Sort(comparer);

        Assert.Equal(Enumerable.Range(0, 100), sorted);
        Assert.Equal(0, comparisons);
    }

    [Fact]
    public void ReducedUnifiedBoundStrategy_SortsResidualAndReconstructsForcedPathVertices()
    {
        var edges = new[]
        {
            new KnownComparison<int>(0, 1),
            new KnownComparison<int>(1, 2),
            new KnownComparison<int>(2, 3),
            new KnownComparison<int>(3, 4),
            new KnownComparison<int>(1, 5),
            new KnownComparison<int>(5, 3)
        };
        var ranks = new Dictionary<int, int>
        {
            [0] = 0,
            [1] = 1,
            [2] = 2,
            [5] = 3,
            [3] = 4,
            [4] = 5
        };
        var comparer = Comparer<int>.Create((left, right) => ranks[left].CompareTo(ranks[right]));
        var sorter = PartialOrderSorter<int>.FromEdges(edges, Enumerable.Range(0, 6));

        var sorted = sorter.Sort(comparer);

        Assert.Equal(new[] { 0, 1, 2, 5, 3, 4 }, sorted);
    }

    [Fact]
    public void UBHeapWithConstraints_DrainsSortedOrder()
    {
        var constrained = UBHeapWithConstraints<int>.FromEdges(
            new[] { new KnownComparison<int>(0, 1), new KnownComparison<int>(1, 2) },
            Enumerable.Range(0, 3));

        var sorted = constrained.DrainSorted();

        Assert.Equal(new[] { 0, 1, 2 }, sorted);
    }

    [Fact]
    public void PushAllTopologicalStrategy_AlsoProducesCompatibleOrder()
    {
        var sorter = PartialSorter<int>.FromEdges(
            new[]
            {
                new KnownComparison<int>(0, 3),
                new KnownComparison<int>(1, 3),
                new KnownComparison<int>(2, 4)
            },
            Enumerable.Range(0, 5));

        var sorted = sorter.Sort(
            Comparer<int>.Default,
            new PartialSorterOptions { Strategy = PartialSortStrategy.PushAllTopological });

        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, sorted);
    }
}
