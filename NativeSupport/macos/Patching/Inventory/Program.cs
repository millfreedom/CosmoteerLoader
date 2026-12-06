using System.Text.Json;
using Mono.Cecil;
using NativeSupport.Inventory;

if (args.Length is < 4 or > 5)
{
    Console.Error.WriteLine("Usage: Inventory stock-bin native-bin source.diff output.json [spec-directory]");
    return 2;
}

string stockDirectory = Path.GetFullPath(args[0]);
string nativeDirectory = Path.GetFullPath(args[1]);
string[] assemblyNames = ["Cosmoteer", "HalflingCore"];
var changes = SourceDelta.Read(args[2]);
using var stockResolver = new DefaultAssemblyResolver();
using var nativeResolver = new DefaultAssemblyResolver();
stockResolver.AddSearchDirectory(stockDirectory);
nativeResolver.AddSearchDirectory(nativeDirectory);
using var inventory = new PatchInventory(stockResolver, nativeResolver);
foreach (string name in assemblyNames)
{
    inventory.Add(Path.Combine(stockDirectory, name + ".dll"), Path.Combine(nativeDirectory, name + ".dll"));
}

var report = inventory.Build(changes);
var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
await using var output = File.Create(args[3]);
await JsonSerializer.SerializeAsync(output, report, options);
if (args.Length == 5)
{
    string[] unresolved = report.Assemblies.SelectMany(assembly => assembly.UnresolvedReferences).ToArray();
    if (report.UnmatchedDocuments.Length != 0 || unresolved.Length != 0)
    {
        Console.Error.WriteLine($"The patch inventory has {report.UnmatchedDocuments.Length} unmatched source files and " +
            $"{unresolved.Length} unresolved references.");
        foreach (string failure in report.UnmatchedDocuments.Concat(unresolved).Take(20))
            Console.Error.WriteLine(failure);
        return 1;
    }

    Directory.CreateDirectory(args[4]);
    foreach (var spec in inventory.MigrationSpecs())
    {
        await using var file = File.Create(Path.Combine(args[4], spec.Assembly + ".json"));
        await JsonSerializer.SerializeAsync(file, spec, options);
    }
}
Console.WriteLine($"{report.Assemblies.Length} assemblies, {report.Assemblies.Sum(assembly => assembly.Methods.Length)} methods, " +
    $"{report.Assemblies.Sum(assembly => assembly.Types.Length)} complete types, {report.UnmatchedDocuments.Length} unmatched source documents.");
return 0;
