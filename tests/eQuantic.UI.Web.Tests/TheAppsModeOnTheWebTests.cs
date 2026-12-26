using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of a component showing the app's mode (#2613): the server states the one it paints the page in, a
/// host a test draws through states what it was given, and every context the realizer makes for a subtree (under a
/// <see cref="Theme"/>, under an <see cref="InFlow"/>, a bridge drawn once inside a render) answers for the app, as the
/// context it stands in does. The browser's half is <c>utils/app-mode.spec.ts</c>.
/// </summary>
public class TheAppsModeOnTheWebTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>Writes what its context answers for the app's mode, under its name.</summary>
    private sealed class ModeReader(string name) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text($"{name} {context.AppMode}", TypeRole.BodyM);
    }

    private static string Html(HtmlElement lowered) => HtmlRenderer.RenderNode(lowered.Render());

    private static Column ThemedAndInFlow() => new()
    {
        new Theme(new PhotonTheme(), new ModeReader("themed")),
        new InFlow(new ModeReader("in flow")),
    };

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void TheServersHostsOfAPage_StateTheModeOfTheRequest(ThemeMode mode)
    {
        foreach (var host in new[] { MarkupHost.ForPage(Theme, appMode: mode), MarkupHost.Structural(Theme, appMode: mode) })
        {
            host.Build(new ModeReader("page"));
            var html = Html(host.Lower(new RenderChannels(Theme, appMode: mode)));
            host.EndFrame();

            html.Should().Contain($"page {mode}");
        }
    }

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void ALiveHost_HandsItsAnswerToEveryPosition_UnderAThemeAndUnderAnInFlow(ThemeMode mode)
    {
        var host = new MarkupHost(Theme, appMode: mode);
        host.Build(ThemedAndInFlow());
        var html = Html(host.Lower());
        host.EndFrame();
        host.Owner.UnmountAll();

        html.Should().Contain($"themed {mode}").And.Contain($"in flow {mode}");
    }

    [Fact]
    public void ATreeDrawnWithoutPositions_CopiesTheAnswer_UnderAThemeAndUnderAnInFlow()
    {
        // The contexts the visitor makes for a subtree when no position answers from the tree.
        var measurer = new FontlessMeasurer(new ComponentBoundary());
        var context = new ComponentContext(Theme, measureText: measurer.Measure, appMode: ThemeMode.Dark);
        var lowered = new WebLoweringVisitor(context, measurer).Lower(ThemedAndInFlow(), horizontalAxis: null)!;

        Html(lowered).Should().Contain("themed Dark").And.Contain("in flow Dark");
    }

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void ABridgeDrawnOnceInARender_BuildsWithTheRendersAnswer(ThemeMode mode)
    {
        var channels = new RenderChannels(Theme, appMode: mode);

        Html(MarkupHost.DrawOnce(new ModeReader("bridge"), Theme, TypeScale.None, channels)).Should().Contain($"bridge {mode}");
    }
}
