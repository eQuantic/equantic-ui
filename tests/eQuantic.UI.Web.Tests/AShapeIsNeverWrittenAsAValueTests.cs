using eQuantic.UI.Compiler;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The runtime declares the SHAPE of a node and of a render's context and exports nothing of either name, so no module of
/// a page may write one as a value: an import of it is a link error that stops the whole page (#2552). A Server Action
/// that answers a node, a record of the app's that holds one, a construction by the target's type and
/// <c>HtmlNode.Text</c> handed over as a delegate each wrote it.
/// </summary>
public class AShapeIsNeverWrittenAsAValueTests
{
    [Theory]
    [InlineData("[ServerAction] public async Task<HtmlNode> Load() { await Task.Yield(); return HtmlNode.Text(\"a\"); } private HtmlNode? _node; protected override void OnMount() => _ = Take(); private async Task Take() { _node = await Load(); }", "a Server Action's answer")]
    [InlineData("[ServerAction] public async Task<List<Held>> Load() { await Task.Yield(); return []; } private List<Held> _held = []; protected override void OnMount() => _ = Take(); private async Task Take() { _held = await Load(); }", "a record's member, in a list")]
    [InlineData("private HtmlNode Item(string text) => new() { Tag = \"li\", TextContent = text };", "a construction by its target's type")]
    [InlineData("private RenderContext Context() => new();", "a context's construction by its target's type")]
    [InlineData("private IEnumerable<HtmlNode> Items(string[] names) => names.Select(HtmlNode.Text);", "a method group")]
    public void NoModuleImportsOne(string member, string what)
    {
        var modules = Compile($$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;
            using eQuantic.UI.Web;

            namespace App;

            public sealed record Held(HtmlNode Node, string Name);

            public class Page : StatefulComponent
            {
                {{member}}
                public override VisualNode Build(ComponentContext context) => new Text("p", TypeRole.BodyM);
            }
            """);

        foreach (var (name, module) in modules)
        {
            // An annotation is erased, and an import that only annotations name with it.
            string.Join('\n', module.Split('\n').Where(line => !line.StartsWith("import ", StringComparison.Ordinal)))
                .Should().NotMatchRegex(@"(\bof: |\bnew |\(|, )(HtmlNode|RenderContext)\b", $"{what}, in {name}")
                .And.NotContain("HtmlNode.text", $"{what}, in {name}");
        }
    }

    private static IReadOnlyDictionary<string, string> Compile(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: "Page.cs");
        var compilation = ContractAssemblies.Referenced([tree,
            CSharpSyntaxTree.ParseText("global using System; global using System.Collections.Generic; global using System.Linq; global using System.Threading.Tasks;")]);
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString()).Should().BeEmpty("the page is C# that compiles");
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var results = compiler.CompileSource(source, "Page.cs").ToList();
        results.SelectMany(result => result.Errors).Select(error => $"{error.Code}: {error.Message}").Should().BeEmpty();
        return results.GroupBy(result => result.ComponentName).ToDictionary(group => group.Key, group => group.First().TypeScript ?? "");
    }
}
