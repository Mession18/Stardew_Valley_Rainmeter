// Format only project-owned C# files. Verify that every syntax token is unchanged.
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

if (args.Length != 1) throw new ArgumentException("Pass the StardewUI project root.");
var root = Path.GetFullPath(args[0]);
var files = new[] { "src/Helper", "tests/source" }
    .SelectMany(dir => Directory.GetFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories))
    .ToArray();
foreach (var path in files)
{
    var text = File.ReadAllText(path, Encoding.UTF8);
    var tree = CSharpSyntaxTree.ParseText(text);
    var errors = tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    if (errors.Length > 0) throw new Exception(path + ": " + string.Join("; ", errors.Select(e => e.ToString())));
    var formatted = tree.GetRoot().NormalizeWhitespace("    ", "\n").ToFullString() + "\n";
    var next = CSharpSyntaxTree.ParseText(formatted);
    var before = tree.GetRoot().DescendantTokens().Select(t => (t.RawKind, t.Text));
    var after = next.GetRoot().DescendantTokens().Select(t => (t.RawKind, t.Text));
    if (!before.SequenceEqual(after)) throw new Exception("Formatting changed syntax: " + path);
    File.WriteAllText(path, formatted, new UTF8Encoding(false));
}
Console.WriteLine($"Formatted {files.Length} project files; syntax tokens preserved.");
