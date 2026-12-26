using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A link's tap on Photon is a press like a control's (#2756): it joins the pointer's arena, so a recognizer of the app's that
/// takes the pointer takes it from the link too, and it follows only the link it began on.
/// </summary>
public class ALinksTapIsAPressTests
{
    private const float Width = 300;
    private static readonly ColorToken Fill = new(Color.FromRgb(0x10, 0x20, 0x30));

    /// <summary>Takes the pointer once it went <see cref="Slop"/> across, and never when that is null.</summary>
    private sealed class AcrossRecognizer : GestureRecognizer
    {
        public float? Slop { get; set; }
        public List<string> Heard { get; } = [];
        private Point _from;

        protected override void AddAllowedPointer(PointerEvent down) => _from = down.Position;

        protected override void HandleEvent(PointerEvent ev)
        {
            if (ev.Phase == PointerPhase.Move && Slop is { } slop && MathF.Abs(ev.Position.X - _from.X) > slop)
                Resolve(GestureDisposition.Accepted);
        }

        public override void AcceptGesture(int pointer) => Heard.Add("accept");
        public override void RejectGesture(int pointer) => Heard.Add("reject");
    }

    private static Box Filled(float height) => new(new BoxStyle { Width = Width, Height = height, Background = Fill });

    private static Column Stacked(params VisualNode[] children)
    {
        var column = new Column(gap: 0);
        foreach (var child in children) column.Add(child);
        return column;
    }

    private static (PhotonHost Host, List<string> Followed) Open(VisualNode page)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Width, 300) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        var followed = new List<string>();
        host.NavigationRequested = followed.Add;
        return (host, followed);
    }

    private static RawGestureDetector Detecting(AcrossRecognizer recognizer, VisualNode child) =>
        new(child, [new GestureRecognizerFactoryWithHandlers<AcrossRecognizer>(() => recognizer, _ => { })]);

    private static void Drag(PhotonHost host, PointerKind kind, params (float X, float Y)[] through)
    {
        host.PressDown(through[0].X, through[0].Y, kind: kind);
        foreach (var (x, y) in through[1..]) host.PointerMove(x, y, kind);
        host.PressUp(through[^1].X, through[^1].Y, kind);
    }

    [Theory]
    [InlineData(PointerKind.Mouse)]
    [InlineData(PointerKind.Touch)]
    public void ADragARecognizerWon_FollowsNoLink(PointerKind kind)
    {
        var recognizer = new AcrossRecognizer { Slop = 8 };
        var (host, followed) = Open(Detecting(recognizer, new Link("/orders", Filled(60))));

        Drag(host, kind, (40, 30), (60, 30), (90, 30));

        recognizer.Heard.Should().Equal("accept");
        followed.Should().BeEmpty();
    }

    [Fact]
    public void ADragARecognizerWon_FollowsNoLinkOfAParagraph()
    {
        var recognizer = new AcrossRecognizer { Slop = 8 };
        var (host, followed) = Open(Detecting(recognizer, new Text("", TypeRole.BodyM, spans:
        [
            new TextRun("Read the "),
            new TextRun("terms of this service") { Destination = "/terms" },
        ])));
        var link = host.LastFrame!.LinkRegions[0].Bounds;

        Drag(host, PointerKind.Mouse, (link.X + 4, link.Center.Y), (link.X + 20, link.Center.Y), (link.X + 30, link.Center.Y));

        recognizer.Heard.Should().Equal("accept");
        followed.Should().BeEmpty();
    }

    [Fact]
    public void ATap_FollowsTheLinkInsideADetector_WhoseRecognizerIsRejected()
    {
        // With nothing decided at the release, the innermost of the two takes the pointer.
        var recognizer = new AcrossRecognizer();
        var (host, followed) = Open(Detecting(recognizer, new Link("/orders", Filled(60))));

        Drag(host, PointerKind.Touch, (40, 30), (42, 30));

        followed.Should().Equal("/orders");
        recognizer.Heard.Should().Equal("reject");
    }

    [Fact]
    public void ATap_IsTheRecognizersInsideALink()
    {
        var recognizer = new AcrossRecognizer();
        var (host, followed) = Open(new Link("/orders", Detecting(recognizer, Filled(60))));

        Drag(host, PointerKind.Touch, (40, 30), (42, 30));

        recognizer.Heard.Should().Equal("accept");
        followed.Should().BeEmpty();
    }

    [Fact]
    public void AButtonInsideTheLink_KeepsItsPress()
    {
        var pressed = 0;
        var recognizer = new AcrossRecognizer();
        var (host, followed) = Open(Detecting(recognizer, new Link("/orders", new Pressable(Filled(60), () => pressed++))));

        Drag(host, PointerKind.Touch, (40, 30), (42, 30));

        pressed.Should().Be(1);
        followed.Should().BeEmpty();
    }

    [Fact]
    public void ADisabledButtonInsideTheLink_KeepsTheTapFromIt()
    {
        var recognizer = new AcrossRecognizer();
        var (host, followed) = Open(Detecting(recognizer,
            new Link("/orders", new Pressable(Filled(60), () => { }) { Disabled = true })));

        Drag(host, PointerKind.Touch, (40, 30), (42, 30));

        recognizer.Heard.Should().Equal("accept");
        followed.Should().BeEmpty();
    }

    [Theory]
    [InlineData(20f, 110f, "a press beside every link")]
    [InlineData(20f, 30f, "a press on the link above")]
    public void ARelease_FollowsOnlyTheLinkThePressBeganOn(float x, float y, string from)
    {
        var (host, followed) = Open(Stacked(new Link("/orders", Filled(60)), Filled(100), new Link("/invoices", Filled(60))));

        Drag(host, PointerKind.Mouse, (x, y), (20, 150), (20, 190));

        followed.Should().BeEmpty(from + " that ends on another link follows neither, as in a browser");
    }

    [Fact]
    public void ARelease_OnAnotherLinkOfTheSameParagraph_FollowsNeither()
    {
        var (host, followed) = Open(new Text("", TypeRole.BodyM, spans:
        [
            new TextRun("terms") { Destination = "/terms" },
            new TextRun(" and "),
            new TextRun("privacy") { Destination = "/privacy" },
        ]));
        var links = host.LastFrame!.LinkRegions;
        links.Should().HaveCount(2);
        links[0].Element.Should().BeSameAs(links[1].Element, "the two share their paragraph's position");
        var (terms, privacy) = (links[0].Bounds.Center, links[1].Bounds.Center);

        Drag(host, PointerKind.Mouse, (terms.X, terms.Y), (privacy.X, privacy.Y));
        followed.Should().BeEmpty();

        Drag(host, PointerKind.Mouse, (privacy.X, privacy.Y), (privacy.X, privacy.Y));
        followed.Should().Equal("/privacy");
    }

    [Fact]
    public void AFieldInsideTheLink_TakesTheCaret_AndTheLinkIsFollowed()
    {
        var (host, followed) = Open(new Link("/orders", new TextInput("", _ => { }, title: "Quantity")));
        var field = host.LastFrame!.TextRegions[0].Bounds.Center;

        Drag(host, PointerKind.Mouse, (field.X, field.Y), (field.X, field.Y));

        host.HasTextFocus.Should().BeTrue("the caret went into the field");
        followed.Should().Equal(["/orders"], "Chromium and Firefox follow the link of a field that was clicked");
    }

    [Fact]
    public void APressThatComesBackToItsLink_FollowsIt()
    {
        var (host, followed) = Open(Stacked(new Link("/orders", Filled(60)), Filled(100)));

        Drag(host, PointerKind.Mouse, (20, 30), (20, 110), (30, 40));

        followed.Should().Equal("/orders");
    }

    [Fact]
    public void ALinkRebuiltUnderThePress_IsStillTheOneItBeganOn()
    {
        var page = new Rebuilt();
        var (host, followed) = Open(page);

        host.PressDown(20, 30);
        page.Again();
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.PressUp(20, 30);

        page.Builds.Should().BeGreaterThan(1);
        followed.Should().Equal("/orders/2");
    }

    private sealed class Rebuilt : StatefulComponent
    {
        public int Builds { get; private set; }

        public void Again() => SetState(() => { });

        public override VisualNode Build(ComponentContext context) => new Link($"/orders/{++Builds}", Filled(60));
    }
}
