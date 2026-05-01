using UBHeap;

var dependencies = new Dictionary<string, IEnumerable<string>>
{
    ["Restore packages"] = Array.Empty<string>(),
    ["Compile"] = new[] { "Restore packages" },
    ["Run unit tests"] = new[] { "Compile" },
    ["Run benchmarks"] = new[] { "Compile" },
    ["Pack NuGet"] = new[] { "Run unit tests" },
    ["Publish"] = new[] { "Pack NuGet", "Run benchmarks" }
};

var priority = new Dictionary<string, int>
{
    ["Restore packages"] = 0,
    ["Compile"] = 1,
    ["Run unit tests"] = 2,
    ["Pack NuGet"] = 3,
    ["Run benchmarks"] = 4,
    ["Publish"] = 5
};

var sorter = PartialOrderSorter<string>.FromPredecessors(dependencies);
var order = sorter.Sort(Comparer<string>.Create((left, right) => priority[left].CompareTo(priority[right])));

Console.WriteLine("Build plan:");
foreach (var step in order)
{
    Console.WriteLine($"- {step}");
}
