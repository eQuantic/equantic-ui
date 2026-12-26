using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of a component asking for less motion (#499): the server states false, since it cannot know
/// the browser's answer before the browser asks for the page, a host a test draws through states what it was
/// given, and every context the realizer makes for a subtree (under a <see cref="Theme"/>, under an
/// <see cref="InFlow"/>, a bridge drawn once inside a render) answers what the context it stands in answers.
/// The browser's half is <c>utils/reduced-motion.spec.ts</c>.
/// </summary>
public class ReducedMotionOnTheWebTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>Writes what its context answers for less motion, under its name.</summary>
    private sealed class MotionReader(string name) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text($"{name} {context.ReducedMotion}", TypeRole.BodyM);
    }

    private static string Html(HtmlElement lowered) => HtmlRenderer.RenderNode(lowered.Render());

    private static Column ThemedAndInFlow() => new()
    {
        new Theme(new PhotonTheme(), new MotionReader("themed")),
        new InFlow(new MotionReader("in flow")),
    };

    [Fact]
    public void TheServersLowering_WritesFalse()
    {
        Html(WebRealizer.Lower(new MotionReader("page"), Theme)).Should().Contain("page False");
    }

    [Fact]
    public void TheServersHostsOfAPage_WriteFalse()
    {
        foreach (var host in new[] { MarkupHost.ForPage(Theme), MarkupHost.Structural(Theme) })
        {
            host.Build(new MotionReader("page"));
            var html = Html(host.Lower(new RenderChannels(Theme)));
            host.EndFrame();

            html.Should().Contain("page False");
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALiveHost_HandsItsAnswerToEveryPosition_UnderAThemeAndUnderAnInFlow(bool reducedMotion)
    {
        var host = new MarkupHost(Theme, reducedMotion: reducedMotion);
        host.Build(ThemedAndInFlow());
        var html = Html(host.Lower());
        host.EndFrame();
        host.Owner.UnmountAll();

        html.Should().Contain($"themed {reducedMotion}").And.Contain($"in flow {reducedMotion}");
    }

    [Fact]
    public void ATreeDrawnWithoutPositions_CopiesTheAnswer_UnderAThemeAndUnderAnInFlow()
    {
        // The contexts the visitor makes for a subtree when no position answers from the tree.
        var measurer = new FontlessMeasurer(new ComponentBoundary());
        var context = new ComponentContext(Theme, measureText: measurer.Measure, reducedMotion: true);
        var lowered = new WebLoweringVisitor(context, measurer).Lower(ThemedAndInFlow(), horizontalAxis: null)!;

        Html(lowered).Should().Contain("themed True").And.Contain("in flow True");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABridgeDrawnOnceInARender_BuildsWithTheRendersAnswer(bool reducedMotion)
    {
        var channels = new RenderChannels(Theme, reducedMotion: reducedMotion);

        Html(MarkupHost.DrawOnce(new MotionReader("bridge"), Theme, TypeScale.None, channels)).Should().Contain($"bridge {reducedMotion}");
    }
}
