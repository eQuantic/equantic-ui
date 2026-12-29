using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The colours a language service gives the names, as Photon draws them (#1123): from the component's own providers, over
/// the grammar's, and again after the code is typed in. The rules of when it is asked are CodeSemanticTokensTests'.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeSemanticTokensViewTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeSemanticTokensViewTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>Calls every <c>amount</c> a parameter, a <c>Total</c> a property and an <c>Add</c> a method.</summary>
    private sealed class Meanings : ICodeSemanticTokenProvider
    {
        public Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation)
        {
            var found = new List<CodeSemanticToken>();
            foreach (var (name, kind) in new[] { ("amount", CodeTokenKind.Parameter), ("Total", CodeTokenKind.Property), ("Add", CodeTokenKind.Function) })
                foreach (var range in new CodeEditorController(document.Text).FindAll(new CodeSearch(name) { WholeWord = true, MatchCase = true }))
                    found.Add(new CodeSemanticToken(range, kind));
            return Task.FromResult<IReadOnlyList<CodeSemanticToken>?>(found);
        }
    }

    /// <summary>Every run the frame draws: a line of code is one text, whose words are its spans (#3157).</summary>
    private static List<TextRun> Runs(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        var frame = host.RenderFrame(new DisplayListBuilder());
        var runs = new List<TextRun>();
        void Walk(Framework.LayoutNode node)
        {
            if (node.Source is Text text) runs.AddRange(text.Spans ?? [new TextRun(text.Content, text.Color)]);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(frame.Root);
        return runs;
    }

    /// <summary>The ink of the run that draws a word, which holds the space after it too (#3157).</summary>
    private static ColorToken? InkOf(PhotonHost host, string text) => Runs(host).Single(run => run.Content.TrimEnd() == text).Color;

    private static PhotonHost Host(CodeEditor editor, IAppTheme theme) =>
        new(editor, theme, TestSettings.Light, 700, 300) { TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false };

    [Fact]
    public void ATypeAMethodAndAParameter_AreDrawnInThreeColours_AndKeepThemAsTheCodeIsTyped()
    {
        IAppTheme theme = PhotonTheme.Instance;
        var editor = new CodeEditor("Total = Add(amount);", "csharp") { ShowLineNumbers = false, SemanticTokenProviders = [new Meanings()] };
        editor.Editor.SemanticTokens.Delay = TimeSpan.Zero;
        var host = Host(editor, theme);

        InkOf(host, "Total").Should().Be(theme.Code(CodeTokenKind.Property));
        InkOf(host, "Add").Should().Be(theme.Code(CodeTokenKind.Function));
        InkOf(host, "amount").Should().Be(theme.Code(CodeTokenKind.Parameter));

        editor.Editor.Apply(new CodeRange(CodePosition.Start), "var x = 1;\n");
        InkOf(host, "amount").Should().Be(theme.Code(CodeTokenKind.Parameter));
    }

    [Fact]
    public void WithNoProvider_TheGrammarColoursAlone()
    {
        IAppTheme theme = PhotonTheme.Instance;
        var host = Host(new CodeEditor("Total = Add(amount);", "csharp") { ShowLineNumbers = false }, theme);

        InkOf(host, "Total").Should().Be(theme.Code(CodeTokenKind.Type));
        Runs(host).Should().NotContain(run => run.Color == theme.Code(CodeTokenKind.Parameter));
    }

    /// <summary>What a service tells apart is seen apart, in every theme, and read on the code's own surface.</summary>
    [Theory]
    [MemberData(nameof(AChangedWordReadsInEveryThemeTests.Themes), MemberType = typeof(AChangedWordReadsInEveryThemeTests))]
    public void ATypeAFunctionAndAParameter_AreThreeColours_ThatReadOnTheCode(string name)
    {
        var theme = AChangedWordReadsInEveryThemeTests.ThemeNamed(name);
        CodeTokenKind[] kinds = [CodeTokenKind.Type, CodeTokenKind.Function, CodeTokenKind.Parameter, CodeTokenKind.Property];
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
        {
            kinds.Select(kind => theme.Code(kind).Resolve(mode, ContrastLevel.Standard)).Should().OnlyHaveUniqueItems($"{mode}");
            foreach (var level in new[] { ContrastLevel.Standard, ContrastLevel.More })
                foreach (var kind in kinds)
                    AChangedWordReadsInEveryThemeTests.Contrast(theme.Code(kind).Resolve(mode, level),
                            CodeBlock.SurfaceFor(inverse: false, theme).Resolve(mode, level))
                        .Should().BeGreaterThanOrEqualTo(4.5, $"{kind}, {mode}, {level}");
        }
    }
}
