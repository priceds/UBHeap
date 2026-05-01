using BenchmarkDotNet.Running;
using UBHeap.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(HeapBenchmarks).Assembly).Run(args);
