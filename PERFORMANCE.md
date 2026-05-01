# Performance

UBHeap is designed for partial-order workloads, not as a universal replacement for
`PriorityQueue<TElement,TPriority>`.

## When UBHeap Wins

UBHeap is strongest when you already know some ordering facts:

- dependency graphs;
- task and workflow schedulers;
- package/build graphs;
- CI/CD pipelines;
- database migrations;
- AI planning graphs;
- repeated sorts over the same DAG;
- expensive comparison functions.

In these cases, the graph can rule out large parts of the search space before the comparer is ever
called.

## When PriorityQueue Wins

Use .NET's `PriorityQueue<TElement,TPriority>` for ordinary priority queues over unrelated random
items. It is a highly tuned array-backed quaternary heap and has excellent constants.

UBHeap's advantage appears when partial information exists. No partial information means there is no
extra structure to exploit.

## Strategy Guide

| Strategy | Best For | Notes |
|---|---|---|
| `ReducedUnifiedBound` | Long paths, low entropy DAGs, paper-shaped workloads | Default. Sorts a residual set when path vertices are provably reconstructable. |
| `Frontier` | General dependency resolution and narrow frontiers | Kahn-style source frontier with tiny-buffer and heap modes. |
| `PushAllTopological` | Research experiments and paper comparison | Pushes all vertices in topological order, then drains the heap. |

## Why Comparisons Matter

If `Compare(x, y)` is just `int.CompareTo`, saving comparisons may not dominate runtime. If compare
means checking complex objects, invoking domain rules, reading metadata, or touching an external
system, every avoided comparison is a real win.

The paper's goal is information-theoretic: do work proportional to the uncertainty left after known
comparisons are accounted for.

## Benchmark Claims

Current honest positioning:

- raw heap workloads: expect `PriorityQueue` to be faster or very competitive;
- narrow partial-order frontiers: UBHeap can match or win depending on graph shape;
- long-chain partial orders: `ReducedUnifiedBound` can avoid heap/comparer work for reconstructable
  path vertices;
- repeated DAG sorts: future session APIs should amplify the preprocessing advantage.

Do not publish a blanket claim that UBHeap beats every collection. The right claim is stronger and
more precise:

> UBHeap turns known comparison DAGs into less sorting work.

## Recommended Benchmark Set

Run benchmarks for:

- single long path;
- long path plus sparse branches;
- width-8 and width-32 layered DAGs;
- antichain/no partial info;
- repeated sorts over the same graph;
- expensive comparer workloads;
- allocation and comparer-call counts.

Raw heap benchmarks should remain in the suite as guardrails, not as the headline.
