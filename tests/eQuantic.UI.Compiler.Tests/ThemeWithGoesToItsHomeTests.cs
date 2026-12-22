using eQuantic.UI.Compiler;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// <c>theme.With(…)</c> in code that crosses to the browser goes to the runtime's <c>AppThemeExtensions</c>, the
/// theme first (#2082): an extension over the vocabulary goes to its static home only when the runtime says it
/// provides it, and the call stayed a member of the theme, which the browser's theme does not have.
/// </summary>
public class ThemeWithGoesToItsHomeTests
{
    private const string Page = """
        using eQuantic.UI.Primitives;

        namespace Demo;

        public sealed class Rows : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Theme(context.Theme.With(list: new ListTheme { ItemHeight = 60 }), new Box(new BoxStyle()));
        }
        """;

    private static CompilationResult CompileWithRefs(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: "Rows.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("Probe", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
        Assert.Empty(compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()));

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        return compiler.CompileSource(source, "Rows.cs").Single();
    }

    [Fact]
    public void ThemeWith_IsACallToTheRuntimesHome_TheThemeFirst()
    {
        var result = CompileWithRefs(Page);

        Assert.True(result.Success, string.Join("\n", result.Errors.Select(e => e.Message)));
        Assert.Contains("AppThemeExtensions.with(context.theme, ", result.TypeScript);
        Assert.DoesNotContain("context.theme.with(", result.TypeScript);
        var imports = result.TypeScript.Split('\n').Where(l => l.StartsWith("import")).ToArray();
        Assert.Contains(imports, l => l.Contains("\"@equantic/runtime\"") && l.Contains("AppThemeExtensions"));
    }
}
