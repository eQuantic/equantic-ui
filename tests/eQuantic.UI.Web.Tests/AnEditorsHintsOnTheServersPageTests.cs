using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The page a server writes for an editor with something to say inside its lines (#1124). The question waits 50 ms, and a
/// server slow enough to be still writing by then drew the lines after the answer with their hints and the ones before
/// without: two requests for the dashboard's <c>/code</c> were answered with documents 650 bytes apart.
/// </summary>
public class AnEditorsHintsOnTheServersPageTests
{
    private sealed class Service : ICodeInlayHintProvider
    {
        public int Asked { get; private set; }

        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation)
        {
            Asked++;
            return Task.FromResult<IReadOnlyList<CodeInlayHint>?>([new CodeInlayHint(new CodePosition(0, 4), "amount:", CodeInlayHintKind.Parameter)]);
        }
    }

    private static bool Says(HtmlNode node, string text) =>
        node.TextContent?.Contains(text, StringComparison.Ordinal) == true || node.Children.Any(child => Says(child, text));

    [Fact]
    public void AServer_AsksNoHint_HoweverLongItTakesToWriteThePage()
    {
        var service = new Service();
        var editor = new CodeEditor("Add(1);", "csharp") { InlayHintProviders = [service] };
        // The pause over as soon as it starts, as it is to a server that takes longer than it.
        editor.Editor.InlayHints.ViewDelay = TimeSpan.Zero;

        var page = WebRealizer.Lower(editor, PhotonTheme.Instance).Render();

        service.Asked.Should().Be(0);
        Says(page, "amount:").Should().BeFalse();
        Says(page, "Add").Should().BeTrue("the code is there");
    }
}
