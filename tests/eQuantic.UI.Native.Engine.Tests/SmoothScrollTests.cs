using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A wheel notch that TELEPORTS the content reads as a redraw rather than as movement, and the eye
/// loses its place. The offset glides to where the wheel sent it — subtly, and without ever
/// arriving anywhere the wheel did not ask for.
/// </summary>
public class SmoothScrollTests
{
    private sealed class LongPage : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: 0, width: SizeValue.Fill);
            for (var i = 0; i < 40; i++)
                column.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }));
            return new ScrollView(column, width: SizeValue.Fill, height: SizeValue.Fill);
        }
    }

    /// <summary>A view of 200 over 3000 of content, built with an offset of its own.</summary>
    private sealed class OpenedAt(float offset) : Primitives.StatefulComponent
    {
        public float Offset { get; } = offset;

        public List<float> Reported { get; } = new();

        public override VisualNode Build(ComponentContext context) =>
            new ScrollView(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 3000 }),
                width: SizeValue.Fill,
                height: SizeValue.Fill,
                offset: Offset,
                onScrolled: Reported.Add);
    }

    private static PhotonHost Mount(OpenedAt page)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 0);
        ContentTop(host, 0).Should().Be(-page.Offset);
        return host;
    }

    private static PhotonHost Mount(bool smooth = true)
    {
        var host = new PhotonHost(new LongPage(), PhotonTheme.Instance, TestSettings.Light, 300, 200)
        {
            SmoothScroll = smooth,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    private static float ContentTop(PhotonHost host, float timeMs) =>
        host.RenderFrame(new DisplayListBuilder(), timeMs).Root.Children[0].Children[0].Bounds.Y;

    [Fact]
    public void AWheelNotch_GlidesInsteadOfJumping()
    {
        var host = Mount();
        host.ScrollBy(150, 100, 0, 200);

        ContentTop(host, 16).Should().Be(0, "the first frame is where it starts");
        host.WantsFrame(16).Should().BeTrue("and the next one moves it");
        var afterOneStep = ContentTop(host, 32);
        afterOneStep.Should().BeLessThan(0, "it started moving");
        afterOneStep.Should().BeGreaterThan(-200, "…but did not arrive in one frame");
    }

    /// <summary>A window at rest draws no frame, so the whole pause counted as one step of the glide that ended it:
    /// after 300 ms the list was where the wheel sent it on the very next frame (#2861).</summary>
    [Theory]
    [InlineData(17)]
    [InlineData(100)]
    [InlineData(300)]
    [InlineData(3_600_000)]
    public void AWheelNotchAfterAPause_GlidesAsOneWithNoPauseDoes(float pause)
    {
        List<float> GlideAfter(float rest)
        {
            var host = Mount();
            host.ScrollBy(150, 100, 0, 200);
            return Enumerable.Range(0, 6).Select(frame => ContentTop(host, rest + frame * 16)).ToList();
        }

        var glide = GlideAfter(pause);

        glide.Should().Equal(GlideAfter(16));
        glide.Should().OnlyHaveUniqueItems("each frame moves it").And.BeInDescendingOrder();
    }

    /// <summary>The same pause between two glides: the first one landed, and its last frame is no beginning of the
    /// second.</summary>
    [Fact]
    public void AGlideAfterOneThatLanded_StartsFromItsOwnFirstFrame()
    {
        var host = Mount();
        host.ScrollBy(150, 100, 0, 100);
        var time = 16f;
        while (host.WantsFrame(time)) ContentTop(host, time += 16);
        ContentTop(host, time).Should().Be(-100);

        host.ScrollBy(150, 100, 0, 100);

        ContentTop(host, time + 5000).Should().Be(-100);
        ContentTop(host, time + 5016).Should().BeInRange(-199, -101, "one frame's part of the glide");
    }

    [Fact]
    public void ItArrivesExactlyWhereTheWheelSentIt()
    {
        var host = Mount();
        host.ScrollBy(150, 100, 0, 200);

        for (var t = 16f; t < 4000; t += 16) ContentTop(host, t);
        ContentTop(host, 4016).Should().Be(-200, "a glide is a path, not a destination of its own");
    }

    [Fact]
    public void NotchesThatARRIVEMidGlide_Accumulate()
    {
        var host = Mount();
        host.ScrollBy(150, 100, 0, 100);
        ContentTop(host, 16);
        host.ScrollBy(150, 100, 0, 100);   // a second notch before the first settled

        for (var t = 32f; t < 4000; t += 16) ContentTop(host, t);
        ContentTop(host, 4016).Should().Be(-200, "both notches counted, neither restarted the other");
    }

    [Fact]
    public void TurnedOff_ItLandsAtOnce()
    {
        var host = Mount(smooth: false);
        host.ScrollBy(150, 100, 0, 200);
        ContentTop(host, 16).Should().Be(-200);
    }

    [Fact]
    public void ReduceMotion_TurnsItOffWhateverTheAppAsked()
    {
        var host = Mount();
        host.Settings = host.Settings with { ReducedMotion = true };
        host.ScrollBy(150, 100, 0, 200);
        ContentTop(host, 16).Should().Be(-200, "smooth scrolling IS movement");
    }

    /// <summary>The first movement of a view opened at an offset (a restored position, a list opened at an item) glided
    /// from the top of the content, which jumped there and came back (#2631).</summary>
    [Theory]
    [InlineData(100)]
    [InlineData(-100)]
    public void AViewOpenedAtAnOffset_GlidesFromThere(float notch)
    {
        var page = new OpenedAt(1000);
        var host = Mount(page);
        host.ScrollBy(150, 100, 0, notch).Should().BeTrue();

        for (var t = 16f; t < 4000; t += 16) ContentTop(host, t);

        var (low, high) = notch > 0 ? (1000f, 1100f) : (900f, 1000f);
        page.Reported.Should().NotBeEmpty().And.OnlyContain(offset => offset >= low && offset <= high);
        ContentTop(host, 4016).Should().Be(-(1000 + notch));
    }

    [Fact]
    public void AFlickOfAViewOpenedAtAnOffset_CarriesOnFromWhereTheFingerLeftIt()
    {
        var page = new OpenedAt(1000);
        var host = Mount(page);
        host.PressDown(150, 150, kind: PointerKind.Touch);
        for (var step = 1; step <= 4; step++)
        {
            ContentTop(host, step * 16);
            host.PointerMove(150, 150 - step * 20, PointerKind.Touch);
        }
        host.PressUp(150, 70, PointerKind.Touch);
        for (var t = 80f; t < 4000; t += 16) ContentTop(host, t);

        page.Reported.Should().NotBeEmpty().And.BeInAscendingOrder().And.OnlyContain(offset => offset >= 1000);
        page.Reported[^1].Should().BeGreaterThan(1080, "the flick went on after the finger's 80");
    }

    [Fact]
    public void AStillPage_AsksForNoFrames()
    {
        var host = Mount();
        host.ScrollBy(150, 100, 0, 200);
        for (var t = 16f; t < 4000; t += 16) ContentTop(host, t);

        host.RenderFrame(new DisplayListBuilder(), 4016);
        host.NeedsRender.Should().BeFalse("nothing is moving any more");
    }
}
