using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Coverage;

/// <summary>
/// The compiler's own source compiled here, so a guard asks the model what a receiver is rather than reading its
/// spelling: every file of <c>src/eQuantic.UI.Compiler</c> outside <c>obj</c> and <c>bin</c>, the files its project
/// links from beside it (<c>src/Shared</c>), and the implicit usings its build wrote into <c>obj</c>.
/// </summary>
internal sealed class CompilerSource
{
    private CompilerSource(CSharpCompilation compilation, IReadOnlyList<SyntaxTree> analysed)
    {
        Compilation = compilation;
        Analysed = analysed;
    }

    /// <summary>The compilation, which compiles with no error or the guard says why it cannot read it.</summary>
    public CSharpCompilation Compilation { get; }

    /// <summary>The compiler's files, the generated usings left out.</summary>
    public IReadOnlyList<SyntaxTree> Analysed { get; }

    public static CompilerSource Compile(string repoRoot)
    {
        var root = Path.Combine(repoRoot, "src", "eQuantic.UI.Compiler");
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        // The implicit usings are the build's, written into obj by the build this test runs after.
        var globalUsings = Directory.EnumerateFiles(Path.Combine(root, "obj"), "*.GlobalUsings.g.cs", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .First();
        // …and the files it links from beside it, which its project names (`src/Shared`).
        var linked = System.Xml.Linq.XDocument.Load(Path.Combine(root, "eQuantic.UI.Compiler.csproj"))
            .Descendants("Compile")
            .Select(item => (string?)item.Attribute("Include"))
            .OfType<string>()
            .Select(include => Path.GetFullPath(Path.Combine(root, include)));
        var trees = SourceFiles(root).Concat(linked)
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, path: file))
            .ToList();
        var analysed = trees.ToList();
        trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(globalUsings), options, path: globalUsings));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            // The source IS the compiler: its built assembly beside it would make every call ambiguous.
            .Where(path => Path.GetFileName(path) != "eQuantic.UI.Compiler.dll")
            .Select(path => (MetadataReference)TestReferences.Of(path));
        var compilation = CSharpCompilation.Create("eQuantic.UI.Compiler", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                // C# 15's syntax nodes, which the compiler reads under the same suppression.
                specificDiagnosticOptions: [new("RSEXPERIMENTAL006", ReportDiagnostic.Suppress)]));
        // A receiver the model cannot bind has no type to ask, so a missing reference would pass every
        // site in silence: the compiler's source compiles here, or the guard says why it cannot read it.
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Take(10).ToList();
        Assert.True(errors.Count == 0, "The compiler's source does not compile here:\n  " + string.Join("\n  ", errors));
        return new CompilerSource(compilation, analysed);
    }

    /// <summary>The C# files under <paramref name="root"/>, outside <c>obj</c> and <c>bin</c>.</summary>
    public static IEnumerable<string> SourceFiles(string root) =>
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));
}
