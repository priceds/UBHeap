<p align="center">
  <img src="docs/UBHeap.png" alt="UBHeap logo" width="420" />
</p>

<h1 align="center">UBHeap</h1>

<p align="center">
  <strong>Partial-order sorting and heap primitives for modern .NET.</strong>
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/UBHeap"><img alt="NuGet" src="https://img.shields.io/nuget/v/UBHeap?color=00AEEF&label=NuGet"></a>
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/badge/license-MIT-7C3AED"></a>
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0-512BD4">
  <a href="https://arxiv.org/abs/2604.12653"><img alt="Paper" src="https://img.shields.io/badge/arXiv-2604.12653-F97316"></a>
</p>

## What Is UBHeap?

UBHeap is a C#/.NET library inspired by Daniel Rutschmann's 2026 paper
["Sorting under Partial Information with Optimal Preprocessing Time via Unified Bound Heaps"](https://arxiv.org/abs/2604.12653).

The core idea is simple: if you already know that some items must come before others, your sorter
should not waste work rediscovering those facts.

That makes UBHeap useful for:

- dependency resolution;
- build systems and task runners;
- workflow engines;
- schedulers with precedence constraints;
- package managers;
- CI/CD pipelines;
- database migrations;
- AI planning and agent workflows;
- repeated sorting over the same DAG.

## Why It Exists

`PriorityQueue<TElement, TPriority>` is excellent when every item is just an unrelated priority.
UBHeap is for the cases where you have extra structure:

```text
Restore -> Compile -> Test -> Pack -> Publish
              \              /
               -> Benchmark -
```

With a partial order, many comparisons are already known. UBHeap preprocesses that graph once, then
uses the remaining uncertainty to finish the order.

## Install

```powershell
dotnet add package UBHeap
```

## Quick Start

```csharp
using UBHeap;

var dependencies = new Dictionary<string, IEnumerable<string>>
{
    ["Compile"] = new[] { "Restore" },
    ["Test"] = new[] { "Compile" },
    ["Pack"] = new[] { "Test" },
    ["Publish"] = new[] { "Pack" }
};

var sorter = PartialOrderSorter<string>.FromPredecessors(dependencies);
var order = sorter.Sort(StringComparer.Ordinal);

foreach (var item in order)
{
    Console.WriteLine(item);
}
```

## Heap API

UBHeap also includes a compact min-heap API:

```csharp
using UBHeap;

var heap = new UBHeap<int>();
heap.PushRange(new[] { 5, 2, 7, 1 });

var sorted = heap.DrainToList(); // 1, 2, 5, 7
```

Use this heap when it is convenient. Use `PartialOrderSorter<T>` when you have known comparison
constraints. That is where the library is designed to shine.

## Public API

| Type | Purpose |
|---|---|
| `PartialOrderSorter<T>` | Main API for sorting with known comparison constraints. |
| `UBHeap<T>` | Generic min-heap building block. |
| `UBHeapWithConstraints<T>` | Constraint-first facade for heap-shaped workflows. |
| `KnownComparison<T>` | Represents an edge `Smaller -> Larger` in the comparison DAG. |
| `PartialSortStrategy` | Chooses between reduced, frontier, and topological heap strategies. |

## How It Works

UBHeap currently combines three practical layers:

1. **DAG preprocessing**
   Copies the graph, deduplicates known comparisons, checks for cycles, and computes a topological
   order.

2. **Reduced partial-order sorting**
   The default strategy finds a long path, keeps only the residual uncertain vertices when safe,
   sorts that residual, and reconstructs forced path vertices without comparer calls.

3. **Adaptive frontier and heap internals**
   Small frontiers use tiny array buffers. Larger frontiers use an array-backed 4-ary heap. This
   keeps the hot path cache-friendly and avoids unnecessary allocations.

The full research target from the paper is stronger than the current implementation. The project is
structured so that the complete unified-bound tree engine can be added cleanly.

## When It Wins

UBHeap is strongest when:

- the input has a real dependency graph;
- the graph has long chains or narrow frontiers;
- comparisons are expensive;
- the same partial order is sorted repeatedly;
- correctness requires both topological ordering and priority tie-breaking.

For raw random heap workloads with no partial information, .NET's built-in `PriorityQueue` is still
a superb choice.

## Project Status

| Area | Status |
|---|---|
| Generic heap API | Working |
| Partial-order builders | Working |
| Cycle detection | Working |
| Reduced longest-path strategy | Working, conservative |
| Benchmarks | Working |
| Full theorem-grade UBH tree | Planned |
| Reusable sort sessions | Planned |
| CSR graph storage | Planned |

## Repository Layout

```text
src/UBHeap                 Library source
tests/UBHeap.Tests         xUnit tests
benchmarks/UBHeap.Benchmarks
examples/UBHeap.Examples
docs/                      Guides and logo assets
```

## Build

```powershell
dotnet restore UBHeap.sln --configfile NuGet.Config
dotnet build UBHeap.sln -c Release --no-restore -m:1
dotnet test tests/UBHeap.Tests/UBHeap.Tests.csproj -c Release --no-build
dotnet pack src/UBHeap/UBHeap.csproj -c Release --no-build -o artifacts/packages
```

## Contributing

Contributions are welcome. Good first areas:

- additional DAG workload benchmarks;
- comparer-call instrumentation;
- CSR graph storage;
- reusable sort sessions;
- documentation examples from real dependency graphs;
- the full array-backed unified-bound tree engine from the paper.

Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## License

UBHeap is released under the [MIT License](LICENSE).
