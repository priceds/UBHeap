# Benchmarking Guide

The benchmark project uses BenchmarkDotNet and contains two suites:

- `HeapBenchmarks`: `UBHeap<T>` vs `PriorityQueue<T,TPriority>` vs `SortedSet<T>`.
- `PartialOrderSortBenchmarks`: partial-order sorting with the default UBHeap reduced strategy vs
  .NET priority queue frontier vs full priority-queue sorting that ignores the graph.

List benchmarks:

```powershell
dotnet run -c Release --project benchmarks/UBHeap.Benchmarks -- --list flat
```

Run all benchmarks:

```powershell
dotnet run -c Release --project benchmarks/UBHeap.Benchmarks -- --filter *
```

Run only partial-order benchmarks:

```powershell
dotnet run -c Release --project benchmarks/UBHeap.Benchmarks -- --filter *PartialOrder*
```

## Reading Results

Expect ordinary random heap workloads to be highly competitive but not magically dominant:
`PriorityQueue<T,TPriority>` is a heavily optimized quaternary heap in the runtime.

The intended wins are partial-order workloads:

- long dependency chains,
- small frontier width,
- repeated schedules with the same DAG,
- workloads where graph knowledge eliminates comparisons.

Benchmark on your own data before publishing performance claims.
