using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A page that names the mask engine's types imports them from the runtime, as it imports the vocabulary's (#1970):
/// eqc routes <c>eQuantic.UI.Masking</c> to <c>@equantic/runtime</c> (<c>RuntimeProvidedTypeScanner</c>), whose
/// bundle carries the engine transpiled. Without the route the page's module would name a <c>MaskFormatter</c> it
/// never imports, and die in the browser with a ReferenceError.
/// </summary>
public class AMaskInAPageTests
{
    private const string Source = """
        using eQuantic.UI.Masking;
        using eQuantic.UI.Primitives;

        public sealed class Probe
        {
            private static readonly MaskFormatter Cpf = new(@"000\.000\.000-00");

            public string Fitted(string raw)
            {
                MaskedText read = Cpf.Read(raw);
                return read.MaskCompleted ? Cpf.Fit(read.Value) : "";
            }
        }
        """;

    [Fact]
    public void AMasksTypes_AreImportedFromTheRuntime()
    {
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(Source, path: "Probe.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (Microsoft.CodeAnalysis.MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Masking.MaskFormatter).Assembly.Location));
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("Probe", [tree], references,
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: Microsoft.CodeAnalysis.NullableContextOptions.Enable));
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var result = compiler.CompileSource(Source, "Probe.cs").Single(r => r.ComponentName == "Probe");

        result.Success.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.Message)));
        result.TypeScript.Should().MatchRegex(@"import \{[^}]*\bMaskFormatter\b[^}]*\} from ""@equantic/runtime""",
            "the page names the engine's formatter, which the runtime's bundle carries");
    }
}
