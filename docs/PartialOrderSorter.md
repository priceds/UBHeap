# PartialOrderSorter Guide

`PartialOrderSorter<T>` is the high-level API for sorting under partial information. `PartialSorter<T>`
remains available as the lower-level compatibility name.

## Input Forms

Predecessor map:

```csharp
var sorter = PartialOrderSorter<string>.FromPredecessors(
    new Dictionary<string, IEnumerable<string>>
    {
        ["Compile"] = new[] { "Restore" },
        ["Test"] = new[] { "Compile" }
    });
```

Successor map:

```csharp
var sorter = PartialOrderSorter<string>.FromSuccessors(
    new Dictionary<string, IEnumerable<string>>
    {
        ["Restore"] = new[] { "Compile" },
        ["Compile"] = new[] { "Test" }
    });
```

Edge list:

```csharp
var sorter = PartialOrderSorter<int>.FromEdges(
    new[]
    {
        new KnownComparison<int>(0, 2),
        new KnownComparison<int>(1, 2)
    },
    items: new[] { 0, 1, 2, 3 });
```

## Sorting Strategies

`ReducedUnifiedBound` is the default. It follows the paper's direction: find a longest path, keep
only vertices whose order is still uncertain in a residual DAG, sort that residual, and reconstruct
path vertices whose relation to the residual is already forced.

`Frontier` keeps only source vertices in a specialized frontier queue. Width 0/1 uses no heap,
tiny widths use an unsorted scan buffer, and larger widths use an array-backed 4-ary heap. This is
a strong practical choice for schedulers, dependency graphs, build systems, workflows, and AI
planning DAGs.

`PushAllTopological` mirrors the paper outline: preprocess a topological order, push every item in
that order, then pop from the heap. This is useful for comparing behavior against the paper's
`UniTopSort` idea.

## Comparer Compatibility

The comparer used during sorting must extend the partial order. In other words, if the graph says
`x` must precede `y`, the comparer must not rank `y` before `x`.

Enable validation when accepting untrusted comparers:

```csharp
var order = sorter.Sort(
    comparer,
    new PartialSorterOptions { ValidateComparerAgainstGraph = true });
```

Validation costs one comparer call per known edge.

## Complexity and Trade-Offs

Preprocessing copies the graph, deduplicates edges, and computes a topological order in `O(n + m)`.

The default reduced strategy performs `O(n + m)` preprocessing and can avoid comparer calls for
long path segments whose position is already forced by the DAG. On a single known path, value
comparisons drop to zero.

The theorem-grade paper target is stronger than the conservative residual strategy implemented
today. The next implementation phase is the full array-backed leader/index-tree heap engine and the
complete reduction machinery.
