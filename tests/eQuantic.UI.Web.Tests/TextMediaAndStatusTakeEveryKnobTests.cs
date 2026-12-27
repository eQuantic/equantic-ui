using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every knob of a text, an image, an avatar, a badge, an empty state, a markdown document and a page indicator is a
/// constructor parameter the factory mirrors (#2147). The factory hands them on by position, so a factory that passed
/// two of the same type in each other's place would compile: each knob here gets a value no other one has, and each is
/// read back from the node, with the defaults an initializer used to start from when none is given.
/// </summary>
public class TextMediaAndStatusTakeEveryKnobTests
{
    private static readonly ColorToken Ink = new(Color.FromRgb(0x20, 0x40, 0x60));
    private static readonly ColorToken Paper = new(Color.FromRgb(0xF0, 0xE0, 0xD0));

    [Fact]
    public void AText_TakesItsFiveKnobs_EachFromItsOwnArgument()
    {
        TextRun[] runs = [new TextRun("Read "), new TextRun("this", Mono: true)];
        var gradient = Brush.Linear(GradientDirection.ToRight, Ink, Paper);
        var transition = new TransitionSpec(StyleChannels.Opacity, 120);

        var text = Components.UI.Text("x", italic: true, excludeFromSemantics: false, spans: runs, gradient: gradient,
            transition: transition);

        text.Italic.Should().BeTrue();
        text.ExcludeFromSemantics.Should().BeFalse();
        text.Spans.Should().BeSameAs(runs);
        text.Gradient.Should().Be(gradient);
        text.Transition.Should().Be(transition);

        // And the other boolean alone, so a swap between the two is seen.
        var hidden = Components.UI.Text("x", excludeFromSemantics: true);
        hidden.ExcludeFromSemantics.Should().BeTrue();
        hidden.Italic.Should().BeFalse();

        var plain = Components.UI.Text("x");
        plain.Spans.Should().BeNull();
        plain.Gradient.Should().BeNull();
        plain.Transition.Should().BeNull();
    }

    [Fact]
    public void AnImage_TakesItsKnobs_AndKeepsItsDefaults()
    {
        var image = Components.UI.Image("a.png", 40, 30, darkSource: "a-dark.png", cornerRadius: new CornerRadii(6),
            focalPoint: new Point(0.2f, 0.8f), zoom: 2, aspectRatio: 1.5f);

        image.DarkSource!.Location.Should().Be("a-dark.png");
        image.AspectRatio.Should().Be(1.5f);
        image.CornerRadius.Should().Be(new CornerRadii(6));
        image.FocalPoint.Should().Be(new Point(0.2f, 0.8f));
        image.Zoom.Should().Be(2);

        var plain = Components.UI.Image("a.png", 40, 30);
        plain.DarkSource.Should().BeNull();
        plain.CornerRadius.Should().Be(default(CornerRadii));
        plain.FocalPoint.Should().Be(new Point(0.5f, 0.5f), "a focal point left out is the centre");
        plain.Zoom.Should().Be(1);
        plain.AspectRatio.Should().Be(0);

        var filling = Components.UI.Image(new ImageSource("a.png", 40, 30), SizeValue.Fill);
        filling.Width.Should().Be(SizeValue.Fill);
        filling.Height.Should().Be(SizeValue.Hug, "a size left out is the hug");
    }

    [Fact]
    public void AnImage_RefusesAFocalPointOffThePictureAndAZoomBelowItsFit_NamingTheArgument()
    {
        var off = () => Components.UI.Image("a.png", 40, 30, focalPoint: new Point(1.2f, 0.5f));
        var far = () => Components.UI.Image("a.png", 40, 30, zoom: 0.5f);

        off.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("focalPoint");
        far.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("zoom");
    }

    [Fact]
    public void ABadge_TakesEachOfItsThreeLooks_FromItsOwnArgument()
    {
        // One true at a time, so any two of the three swapped are seen.
        var neutral = Components.UI.Badge(3, neutral: true);
        (neutral.Neutral, neutral.Dot, neutral.Ring).Should().Be((true, false, false));
        var dot = Components.UI.Badge(dot: true);
        (dot.Neutral, dot.Dot, dot.Ring).Should().Be((false, true, false));
        var ring = Components.UI.Badge(3, ring: true);
        (ring.Neutral, ring.Dot, ring.Ring).Should().Be((false, false, true));

        Badge.AsDot().Dot.Should().BeTrue("the dot shortcut builds the same badge");
    }

    [Fact]
    public void AnAvatarAnEmptyStateAMarkdownAndAPageIndicator_TakeTheirKnobs_AndKeepTheirDefaults()
    {
        var avatar = Components.UI.Avatar(name: "Ana", imageSource: "ana.jpg", status: PresenceStatus.Online);
        avatar.ImageSource!.Location.Should().Be("ana.jpg");
        avatar.Status.Should().Be(PresenceStatus.Online);
        Components.UI.Avatar().Status.Should().Be(PresenceStatus.None);

        var retry = new Button("Retry");
        var back = new Button("Back");
        var empty = Components.UI.EmptyState(new Text("?"), "Nothing here", action: retry, secondaryAction: back);
        empty.Action.Should().BeSameAs(retry);
        empty.SecondaryAction.Should().BeSameAs(back);

        var theme = new MarkdownTheme();
        Components.UI.Markdown("# Hi", style: theme).Style.Should().BeSameAs(theme);
        Components.UI.Markdown("# Hi").Style.Should().BeNull();

        Components.UI.PageIndicator(3, 0, variant: Variant.Secondary).Variant.Should().Be(Variant.Secondary);
        Components.UI.PageIndicator(3, 0).Variant.Should().Be(Variant.Primary);
    }
}
