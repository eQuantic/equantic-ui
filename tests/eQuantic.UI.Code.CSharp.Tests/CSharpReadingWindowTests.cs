using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>A window with an editor in it, given a file of a project for every question it asks, and read the way a person reads
/// code: a call written, a name asked about, a definition gone to, a body folded.</summary>
public sealed class CSharpReadingWindowTests : IDisposable
{
    private const string Shapes = """
        public class Circle
        {
            /// <summary>Makes it larger.</summary>
            /// <param name="by">How much.</param>
            public void Grow(double by, bool twice = false) { }
        }
        """;

    private readonly TestUiThread _ui = new();
    private readonly CSharpProject _project = new();
    private readonly List<CodeLocation> _opened = [];

    public void Dispose() => _ui.Dispose();

    private (PhotonHost Host, CodeEditorController Editor) Window(string marked)
    {
        _project.Add("Shapes.cs", Shapes);
        var (document, caret) = Asked.At(marked);
        var file = _project.File("Program.cs");
        var editor = new CodeEditor(document.Text, "csharp")
        {
            Autofocus = true, OnOpenRequested = _opened.Add,
            HoverProviders = [file], SignatureProviders = [file], DefinitionProviders = [file], ReferenceProviders = [file],
            SymbolProviders = [file], FoldProviders = [file],
        };
        var host = new PhotonHost(editor, PhotonTheme.Instance, new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.None,
        }, 700, 400);
        host.RenderFrame(new DisplayListBuilder());
        editor.Editor.Selection = new CodeRange(caret);
        host.RenderFrame(new DisplayListBuilder());
        return (host, editor.Editor);
    }

    /// <summary>Every text the frame draws, one after another.</summary>
    private static string Drawn(PhotonHost host)
    {
        static IEnumerable<string> Of(LayoutNode node) =>
            (node.Source is Text text ? [text.Spans is { } runs ? string.Concat(runs.Select(run => run.Content)) : text.Content] : Enumerable.Empty<string>()).Concat(node.Children.SelectMany(Of));
        return string.Join('\n', Of(host.RenderFrame(new DisplayListBuilder()).Root));
    }

    [Fact]
    public void ACallTyped_ShowsWhatItTakes_ThenTheNextArgument()
    {
        var (host, editor) = Window("var circle = new Circle();\ncircle.Grow|");

        host.TextInput("(");
        _ui.Until(() => editor.SignatureHelp.IsOpen, "the panel");
        Drawn(host).Should().Contain("Makes it larger.").And.Contain("How much.");
        editor.SignatureHelp.ActiveParameter.Should().Be(0);

        foreach (var typed in "2,") host.TextInput(typed.ToString());
        _ui.Until(() => editor.SignatureHelp.ActiveParameter == 1, "the second argument");
        Drawn(host).Should().NotContain("How much.");
    }

    [Fact]
    public void AName_SaysWhatItIs_AndLeadsToItsFile()
    {
        var (host, editor) = Window("var circle = new Circle();\ncircle.Gr|ow(2);");

        editor.Execute(CodeCommand.HoverShow, null);
        _ui.Until(() => editor.Hover.IsOpen, "the card");
        Drawn(host).Should().Contain("void Circle.Grow(double by, [bool twice = false])").And.Contain("Makes it larger.");

        host.KeyDown("F12");
        _ui.Until(() => _opened.Count > 0, "the definition");
        _opened.Should().ContainSingle().Which.Document.Should().Be("Shapes.cs");
        CodeDocument.FromText(Shapes).TextIn(_opened[0].Range).Should().Be("Grow");
    }

    [Fact]
    public void ABodyFolded_LeavesTheLineThatNamesIt()
    {
        var (host, editor) = Window("class P\n{\n    void M(|)\n    {\n        M();\n    }\n}\nclass Q { }");
        _ui.Until(() => editor.Folding.RegionAt(2) is { StartLine: 2, EndLine: 5 }, "the folds of the code");

        editor.Execute(CodeCommand.ToggleFold, null);

        Drawn(host);
        Enumerable.Range(0, 8).Where(line => !editor.Folding.IsHidden(line)).Should().Equal(0, 1, 2, 6, 7);
    }
}
