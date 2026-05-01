# Contributing To UBHeap

Thanks for helping turn fresh algorithms research into practical .NET code.

## Development Setup

```powershell
dotnet restore UBHeap.sln --configfile NuGet.Config
dotnet build UBHeap.sln -c Release --no-restore -m:1
dotnet test tests/UBHeap.Tests/UBHeap.Tests.csproj -c Release --no-build
```

## Contribution Guidelines

- Keep public APIs small, documented, and easy to explain.
- Prefer partial-order performance improvements over raw heap micro-benchmarks.
- Add tests for every behavioral change.
- Add benchmarks when changing hot paths.
- Avoid unsafe code unless the trade-off is documented and discussed first.
- Preserve the MIT license header and package metadata.

## Performance Work

For performance changes, include:

- the benchmark scenario;
- before/after numbers;
- allocation changes;
- comparer-call counts when relevant;
- any graph shape assumptions.

UBHeap should be honest about where it wins: DAGs, constraints, expensive comparisons, and repeated
sorting over the same partial order.

## Pull Request Checklist

- Build passes.
- Tests pass.
- Documentation is updated for public API changes.
- Benchmarks are added or updated for hot-path changes.
- No generated `bin`, `obj`, artifacts, local paper notes, or package files are committed.
