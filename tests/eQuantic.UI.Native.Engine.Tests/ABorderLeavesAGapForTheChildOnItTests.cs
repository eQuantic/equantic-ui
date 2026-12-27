using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A border that states a cutout leaves its top or bottom side undrawn where the child the box claims lies across it
/// (#3011), drawn through the Reference backend at a scale of 2: the scenes of <see cref="BorderScenes.Cutout"/> into the
/// goldens the web is compared with, and the rules of the gap, read from the pixels.
/// </summary>
public class ABorderLeavesAGapForTheChildOnItTests
{
    private const float Scale = 2;

    private static readonly ColorToken Black = new(Color.Black);
    private static readonly ColorToken White = new(Color.White);
    private static readonly ColorToken Red = new(Color.FromRgb(0xFF, 0, 0));

    private sealed record Frame(byte[] Pixels, int Width, int Height)
    {
        public Color At(float x, float y)
        {
            var i = ((int)(y * Scale) * Width + (int)(x * Scale)) * 4;
            return Color.FromRgb(Pixels[i], Pixels[i + 1], Pixels[i + 2]);
        }

        /// <summary>Whether the pixel is the black line, and not the ground behind it.</summary>
        public bool Inked(float x, float y) => At(x, y) is { R: < 0x30, G: < 0x30, B: < 0x30 };

        /// <summary>The length of the top or bottom side left undrawn between two points, in dp.</summary>
        public float Gap(float y, float from, float to)
        {
            var undrawn = 0;
            for (var x = (int)(from * Scale); x < (int)(to * Scale); x++)
                if (!Inked((x + 0.5f) / Scale, y)) undrawn++;
            return undrawn / Scale;
        }
    }

    private static PhotonHost Host(VisualNode root, float width, float height) =>
        new(root, PhotonTheme.Instance, TestSettings.Light, width, height) { RenderScale = Scale, SmoothScroll = false };

    private static Frame Draw(PhotonHost host, float width, float height, double at = 0, string? golden = null)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, at);
        var (w, h) = ((int)(width * Scale), (int)(height * Scale));
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(w, h);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[w * h * 4];
        surface.ReadPixelsSrgb(pixels);
        if (golden is not null) GoldenImage.Match(w, h, pixels, golden);
        return new Frame(pixels, w, h);
    }

    private static Frame Scene(float start, string golden) => Draw(Host(BorderScenes.Cutout(start), 240, 96), 240, 96, golden: golden);

    /// <summary>The box of the spec's scenarios on white at (20, 20), with the marked child in a stack over it.</summary>
    private static VisualNode On(BoxStyle style, float start, float top, float width = 60, float height = 16, float padding = 4) =>
        new Box(new BoxStyle { Width = 240, Height = 96, Background = White },
            Filling(new Positioned(new Box(style,
                Filling(new Positioned(new BorderCutout(new Box(new BoxStyle { Width = width, Height = height }), padding),
                    top: top, start: start))), top: 20, start: 20)));

    private static Stack Filling(VisualNode child)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(child);
        return stack;
    }

    private static BoxStyle Field(float radius = 4, float borderWidth = 1, bool overlay = true) => new()
    {
        Width = 200,
        Height = 56,
        CornerRadius = new CornerRadii(radius),
        Border = new Border(borderWidth, Black) { Overlay = overlay, Cutout = true },
    };

    [Theory]
    [InlineData(16f, "border-cutout", 32f, 100f)]
    // Photon lays out left to right, so a right to left page's label is where the page lays it: at the end of the box.
    [InlineData(124f, "border-cutout-end", 140f, 208f)]
    public void TheTopSide_IsUndrawnAlongTheLabel_AndThePaddingEachSide(float start, string golden, float from, float to)
    {
        var frame = Scene(start, golden);
        const float top = 20.25f;

        foreach (var x in new[] { from + 3, (from + to) / 2, to - 3 })
        {
            frame.Inked(x, top).Should().BeFalse($"the gap runs from {from} to {to}: {x} is inside it");
            var ground = frame.At(x, 18f);
            var through = frame.At(x, top);
            Math.Abs(through.R - ground.R).Should().BeLessThanOrEqualTo(2, "the ground shows through");
            Math.Abs(through.B - ground.B).Should().BeLessThanOrEqualTo(2, "the ground shows through");
        }
        frame.Inked(from - 1, top).Should().BeTrue("the side is drawn 1 before the gap");
        frame.Inked(to + 1, top).Should().BeTrue("the side is drawn 1 past the gap");
        frame.Inked((from + to) / 2, 75.25f).Should().BeTrue("the bottom side is whole");
        frame.Inked(20.25f, 48).Should().BeTrue("the start side is whole");
        frame.Inked(219.75f, 48).Should().BeTrue("the end side is whole");
        frame.Gap(top, 25, 215).Should().Be(68, "the child's 60 and 4 at each end");
    }

    /// <summary>The scenes the web is compared with beyond the field's: a gap in a bottom side and in a centred border,
    /// and in sides of their own, one box with no top side.</summary>
    [Fact]
    public void ABottomSide_AndACentredBorder_AreCut()
    {
        var frame = Draw(Host(BorderScenes.CutoutBottomAndCentred(), 240, 176), 240, 176, golden: "border-cutout-bottom");

        frame.Gap(75.25f, 25, 215).Should().Be(68, "the first box's bottom side, under the child");
        frame.Gap(20.25f, 25, 215).Should().Be(0, "and its top side is whole");
        frame.Gap(99, 25, 215).Should().Be(68, "the second box's centred border, above its edge");
        frame.Gap(155, 25, 215).Should().Be(0);
    }

    [Fact]
    public void SidesOfTheirOwn_AreCut_AndASideOfNoWidthHasNothingToCut()
    {
        var frame = Draw(Host(BorderScenes.CutoutSides(), 240, 176), 240, 176, golden: "border-cutout-sides");

        // Each box keeps its border's room, so the child stands in by the start width: its gap from 36 to 104 in the
        // first box, whose start side is 4, and from 34 to 102 in the second, whose start side is 2.
        frame.Gap(21, 25, 205).Should().Be(68, "the first box's top side of 2");
        frame.Inked(35, 21).Should().BeTrue("drawn before the gap");
        frame.Inked(105, 21).Should().BeTrue("and past it");
        frame.Gap(74.5f, 36, 104).Should().Be(0, "its bottom side of 3 is whole");
        frame.Gap(155, 25, 205).Should().Be(68, "the box with no top side is cut below");
        frame.Inked(33, 155).Should().BeTrue("drawn before the gap");
        frame.Inked(103, 155).Should().BeTrue("and past it");
    }

    [Fact]
    public void AChildInsideTheBox_CutsNothing()
    {
        var frame = Draw(Host(On(Field(), 16, 4), 240, 96), 240, 96);

        frame.Gap(20.25f, 25, 215).Should().Be(0);
        frame.Gap(75.25f, 25, 215).Should().Be(0);
    }

    [Fact]
    public void AChildAcrossTheBottomEdge_CutsTheBottomSideAlone()
    {
        var frame = Draw(Host(On(Field(), 16, 48), 240, 96), 240, 96);

        frame.Gap(20.25f, 25, 215).Should().Be(0);
        frame.Gap(75.25f, 25, 215).Should().Be(68);
    }

    [Fact]
    public void AGapNeverEntersACorner()
    {
        var frame = Draw(Host(On(Field(radius: 12), 2, -8), 240, 96), 240, 96);

        frame.Gap(20.25f, 32, 208).Should().Be(54, "from the corner's end at 32 to the child's end and its padding at 86");
        frame.Inked(30, 20.6f).Should().BeTrue("the corner is drawn whole");
    }

    /// <summary>A line drawn inside the box's edge is painted with the box's chrome, under its content, and is cut there
    /// as one drawn over the box is.</summary>
    [Fact]
    public void ALineInsideTheEdge_IsCutToo()
    {
        var frame = Draw(Host(On(Field(borderWidth: 2, overlay: false), 16, -8), 240, 96), 240, 96);

        // The border keeps 2 of room, so the child, and its gap from 34 to 102, stand 2 further in.
        frame.Gap(21, 25, 215).Should().Be(68);
        frame.Inked(33, 21).Should().BeTrue("the side is drawn 1 before the gap");
        frame.Inked(103, 21).Should().BeTrue("the side is drawn 1 past the gap");
        frame.Inked(150, 74.5f).Should().BeTrue("the bottom side is whole");
    }

    /// <summary>A line outside the box's edge is a band around a larger shape, and the gap stands where the child is all the
    /// same: 4 wide, over the 4 above the box's edge.</summary>
    [Fact]
    public void ALineOutsideTheEdge_IsCutWhereTheChildStands()
    {
        var style = Field(borderWidth: 4) with { Border = new Border(4, Black) { Align = BorderAlign.Outside, Cutout = true } };
        var frame = Draw(Host(On(style, 16, -8), 240, 96), 240, 96);

        frame.Inked(31, 18).Should().BeTrue("the side is drawn 1 before the gap");
        frame.Inked(33, 18).Should().BeFalse("the gap starts at the child's start less its padding, at 32");
        frame.Inked(99, 18).Should().BeFalse("and ends at the child's end and its padding, at 100");
        frame.Inked(101, 18).Should().BeTrue("the side is drawn 1 past the gap");
        frame.Gap(18, 25, 215).Should().Be(68);
    }

    /// <summary>A child near the end of the side never opens the corner there.</summary>
    [Fact]
    public void AGapNeverEntersTheEndsCorner()
    {
        var frame = Draw(Host(On(Field(radius: 12), 138, -8), 240, 96), 240, 96);

        frame.Gap(20.25f, 32, 208).Should().Be(54, "from the child's start less its padding, at 154, to the corner at 208");
        frame.Inked(210, 20.6f).Should().BeTrue("the corner is drawn whole");
    }

    /// <summary>The gap grows from the start of the side, so on its way the pixel near its start is open and the one near
    /// its end is not yet.</summary>
    [Fact]
    public void TheGapOpens_FromTheStartOfTheSide()
    {
        var style = Field() with
        {
            Border = new Border(1, Black) { Overlay = true },
            Focus = new StyleDiff { Border = new Border(1, Black) { Overlay = true, Cutout = true } },
            Transition = new TransitionSpec(StyleChannels.Size, 200),
        };
        var host = Host(new Pressable(On(style, 16, -8)) { Label = "Field", OnPressed = () => { } }, 240, 96);
        Draw(host, 240, 96);
        host.FocusNext();
        Draw(host, 240, 96, 16);

        var halfway = Draw(host, 240, 96, 116);

        halfway.Gap(20.25f, 25, 215).Should().BeInRange(2, 66, "the gap is on its way");
        halfway.Inked(33, 20.25f).Should().BeFalse("it has opened 1 past its start, at 32");
        halfway.Inked(99, 20.25f).Should().BeTrue("and not yet 1 short of its end, at 100");
    }

    [Fact]
    public void ADashedSide_IsCutToo()
    {
        var style = Field() with { Border = new Border(1, Black, BorderLine.Dashed) { Overlay = true, Cutout = true } };
        var frame = Draw(Host(On(style, 16, -8), 240, 96), 240, 96);

        frame.Gap(20.25f, 32, 100).Should().Be(68);
    }

    [Fact]
    public void ACutoutWithNothingToMakeWayFor_IsRefused()
    {
        var box = new Box(Field(), new Box(new BoxStyle { Width = 60, Height = 16 }));
        var host = Host(new Column(gap: 0) { box }, 240, 96);

        var draw = () => host.RenderFrame(new DisplayListBuilder());

        draw.Should().Throw<InvalidOperationException>().WithMessage("*Border.Cutout*BorderCutout*");
    }

    [Fact]
    public void AMarkNoBoxClaims_IsOnlyItsChild()
    {
        var style = Field() with { Border = new Border(1, Black) { Overlay = true } };
        var frame = Draw(Host(On(style, 16, -8), 240, 96), 240, 96);

        frame.Gap(20.25f, 25, 215).Should().Be(0);
    }

    [Fact]
    public void AFocusStatesTheGap_WhichOpensFromTheStart_AndOnlyGrows()
    {
        var style = Field() with
        {
            Border = new Border(1, Black) { Overlay = true },
            Focus = new StyleDiff { Border = new Border(2, Red) { Overlay = true, Cutout = true } },
            Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, 200),
        };
        var host = Host(new Pressable(On(style, 16, -8)) { Label = "Field", OnPressed = () => { } }, 240, 96);
        // Red or black, whichever the side is on its way through: whatever is not the white ground.
        static float Open(Frame frame)
        {
            var undrawn = 0;
            for (var x = 25 * (int)Scale; x < 215 * (int)Scale; x++)
                if (frame.At((x + 0.5f) / Scale, 20.25f) is { R: > 0xF0, G: > 0xF0, B: > 0xF0 }) undrawn++;
            return undrawn / Scale;
        }

        Open(Draw(host, 240, 96)).Should().Be(0, "at rest the side is whole");
        host.FocusNext();
        var opening = new[] { 16d, 66, 116, 166, 216, 400 }.Select(at => Open(Draw(host, 240, 96, at))).ToArray();

        opening.Should().BeInAscendingOrder("an opening gap is never shorter than in the frame before");
        opening[2].Should().BeInRange(1, 67, "halfway it is on its way");
        opening[^1].Should().Be(68, "and whole at the end");
        var open = Draw(host, 240, 96, 400);
        open.At(27, 20.25f).Should().Be(Color.FromRgb(0xFF, 0, 0), "the side is the focus state's, before the gap");
        open.At(27, 21.25f).Should().Be(open.At(27, 20.25f), "2 wide");
    }

    [Fact]
    public void UnderLessMotion_TheGapIsDrawnAtOnce()
    {
        var style = Field() with
        {
            Border = new Border(1, Black) { Overlay = true },
            Focus = new StyleDiff { Border = new Border(1, Black) { Overlay = true, Cutout = true } },
            Transition = new TransitionSpec(StyleChannels.Size, 200),
        };
        var host = new PhotonHost(new Pressable(On(style, 16, -8)) { Label = "Field", OnPressed = () => { } },
            PhotonTheme.Instance, TestSettings.Light with { ReducedMotion = true }, 240, 96)
        { RenderScale = Scale };

        Draw(host, 240, 96);
        host.FocusNext();

        Draw(host, 240, 96, 16).Gap(20.25f, 25, 215).Should().Be(68);
    }
}
