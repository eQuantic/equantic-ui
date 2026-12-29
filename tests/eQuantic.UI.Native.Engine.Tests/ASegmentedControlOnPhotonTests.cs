using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The segmented control on Photon (#814): what it does when its segments do not fit, the looks its slot lays over a
/// segment by its place and its selection, its mark, and what a keyboard and a screen reader meet, which no line of a
/// wrapped control changes. The browser's twin is <c>ASegmentedControlInTheBrowserTests</c>.
/// </summary>
public class ASegmentedControlOnPhotonTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    private static readonly string[] Ranges = ["Day", "Week", "Month"];

    private static readonly string[] Filters =
        ["Todos · 7", "Por verificar · 7", "Em verificação · 0", "Verificado · 0", "Não elegível · 0"];

    private static IAppTheme Styled(SegmentedTheme slot) => Photon.With(segmented: slot);

    private static IAppTheme Wrapping => Styled(new SegmentedTheme { Overflow = SegmentedOverflow.Wrap });

    /// <summary>The five filters at the small size, whose labels of 13 take three lines of one and two of the other in
    /// 390; at the default size three of them do not fit a line.</summary>
    private static SegmentedControl SmallFilters(int selected, Action<int>? chosen = null) =>
        new(Filters, selected, chosen ?? (_ => { }), size: SizeVariant.Small);

    private sealed record Drawn(LayoutNode Root, IReadOnlyList<SemanticNode> Semantics, DisplayList Frame)
    {
        public IEnumerable<LayoutNode> All => Walk(Root);

        /// <summary>Each segment's box, in the order given: what its pressable holds.</summary>
        public LayoutNode[] Segments => All.Where(node => node.Source is Pressable)
            .Select(node => Walk(node).First(inner => inner.Source is Box)).ToArray();

        /// <summary>The box around the segments.</summary>
        public LayoutNode Track => All.First(node => node.Source is Box);

        public LayoutNode[] Labels => All.Where(node => node.Source is Text).ToArray();
    }

    private static Drawn Draw(VisualNode control, IAppTheme theme, float width = 390)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(control);
        var host = new PhotonHost(page, theme, TestSettings.Light, width, 400);
        try
        {
            var builder = new DisplayListBuilder();
            var frame = host.RenderFrame(builder);
            return new Drawn(frame.Root, host.Semantics(), builder.Build());
        }
        finally
        {
            host.Unmount();
        }
    }

    private static BoxStyle Style(LayoutNode box) => ((Box)box.Source).Style;

    [Fact]
    public void FiveFiltersOnAPhone_UnderWrap_AreWhole_OnTwoLines_InTheSameTrack()
    {
        var drawn = Draw(SmallFilters(0), Wrapping);

        drawn.Labels.SelectMany(label => label.Text!.Lines).Should()
            .HaveCount(5, "each label is one line").And.OnlyContain(line => !line.Ellipsized);
        var tops = drawn.Segments.Select(segment => segment.Bounds.Y).Distinct().ToList();
        tops.Should().HaveCount(2, "the five do not fit one line of 390");
        var height = drawn.Segments[0].Bounds.Height;
        drawn.Track.Bounds.Height.Should().Be(2 * height + 6, "the track grows by the second line, its lip kept");
        foreach (var line in drawn.Segments.GroupBy(segment => segment.Bounds.Y))
        {
            line.First().Bounds.X.Should().Be(3);
            line.Last().Bounds.Right.Should().BeApproximately(387, 0.01f, "the segments of a line share what it has left");
        }
    }

    [Fact]
    public void FiveFiltersOnAPhone_Cut_AreOneLine_AndSomeEndInAnEllipsis()
    {
        var drawn = Draw(new SegmentedControl(Filters, 0, _ => { }), Photon);

        drawn.Segments.Select(segment => segment.Bounds.Y).Distinct().Should().ContainSingle();
        drawn.Labels.SelectMany(label => label.Text!.Lines).Should().Contain(line => line.Ellipsized);
        drawn.Segments.Select(segment => segment.Bounds.Width).Distinct().Should().ContainSingle();
    }

    [Fact]
    public void AHuggingControlWiderThanWhatHoldsIt_IsCutWithinIt()
    {
        var drawn = Draw(new SegmentedControl(Filters, 0, _ => { }, stretch: false), Photon);

        drawn.Track.Bounds.Width.Should().BeLessThanOrEqualTo(390);
        drawn.Segments[^1].Bounds.Right.Should().BeLessThanOrEqualTo(387.01f);
    }

    [Fact]
    public void SegmentsThatFit_AreDrawnAlike_UnderEitherOverflow()
    {
        Rect[] Of(IAppTheme theme) => Draw(new SegmentedControl(Ranges, 1, _ => { }), theme).Segments
            .Select(segment => segment.Bounds).ToArray();

        Of(Wrapping).Should().Equal(Of(Photon));
    }

    [Fact]
    public void AThumbIsTheSelectedSegment_InsideTheTracksLip()
    {
        var drawn = Draw(new SegmentedControl(Ranges, 1, _ => { }), Photon);

        var thumb = drawn.Segments[1];
        thumb.Bounds.Y.Should().Be(drawn.Track.Bounds.Y + 3);
        thumb.Bounds.Height.Should().Be(drawn.Track.Bounds.Height - 6);
        Style(thumb).Elevation.Should().Be(1);
        Style(drawn.Segments[0]).Background.Should().BeNull();
    }

    [Fact]
    public void MaterialsSegments_AreJoined_TheOuterCornersRound_AndTheChosenOneMarked()
    {
        var drawn = Draw(new SegmentedControl(Ranges, 1, _ => { }), MaterialTheme.Instance);

        var segments = drawn.Segments;
        segments.Select(segment => segment.Bounds.Height).Should().OnlyContain(height => height == 40);
        segments[1].Bounds.X.Should().BeApproximately(segments[0].Bounds.Right - 1, 0.01f, "one line between two");
        segments[2].Bounds.X.Should().BeApproximately(segments[1].Bounds.Right - 1, 0.01f);
        Style(segments[0]).CornerRadius.Should().Be(new CornerRadii(999, 0, 0, 999));
        Style(segments[1]).CornerRadius.Should().Be(CornerRadii.Zero);
        Style(segments[2]).CornerRadius.Should().Be(new CornerRadii(0, 999, 999, 0));

        var check = drawn.All.Where(node => node.Source is Icon).ToList();
        var label = drawn.Labels[1].Bounds;
        var shown = check.Where(icon => icon.Parent!.Bounds.Width > 0).Should().ContainSingle().Subject;
        shown.Bounds.Width.Should().Be(18);
        shown.Bounds.Right.Should().BeApproximately(label.X - 8, 0.01f, "8 from its label");
        var middle = segments[1].Bounds;
        ((shown.Bounds.X + label.Right) / 2).Should().BeApproximately(middle.X + middle.Width / 2, 0.5f,
            "the check and the label are centred as one group");
    }

    [Fact]
    public void MaterialsOutlines_AreDrawnOnce_RoundOutside_AndAroundTheCheck()
    {
        // 391 wide, three segments that share their two outlines are 131 each, on whole pixels.
        var drawn = Draw(new SegmentedControl(Ranges, 0, _ => { }), MaterialTheme.Instance, width: 391);
        var segments = drawn.Segments;
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(391, 40);
        backend.Render(drawn.Frame, surface);
        var pixels = new byte[391 * 40 * 4];
        surface.ReadPixelsSrgb(pixels);
        uint At(float x, int y) => BitConverter.ToUInt32(pixels, (y * 391 + (int)x) * 4);

        var outline = At(segments[1].Bounds.X + 30, 0);
        var nothing = At(0, 0);
        foreach (var seam in new[] { segments[1].Bounds.X, segments[2].Bounds.X })
        {
            At(seam + 0.5f, 6).Should().Be(outline, "the two outlines share a line");
            At(seam - 1.5f, 6).Should().NotBe(outline);
            At(seam + 1.5f, 6).Should().NotBe(outline, "one line, not two side by side");
        }
        outline.Should().NotBe(nothing, "the outer corners are round, and leave the surface's corners empty");
        At(390, 0).Should().Be(nothing);
        At(0, 39).Should().Be(nothing);
        At(390, 39).Should().Be(nothing);
        At(segments[1].Bounds.X + 0.5f, 0).Should().NotBe(nothing, "an inner corner is square");

        var check = drawn.All.Single(node => node.Source is Icon && node.Parent!.Bounds.Width > 0).Bounds;
        var fill = At(segments[0].Bounds.X + 24, 6);
        var drawnInTheMark = Enumerable.Range(0, 18 * 18)
            .Count(i => At(check.X + i % 18, (int)check.Y + i / 18) != fill);
        drawnInTheMark.Should().BeGreaterThan(10, "the check is drawn before the chosen label");
    }

    /// <summary>A control whose choice a test moves, with a mark whose width glides linearly over 100 ms.</summary>
    private sealed class Choosing : StatelessComponent
    {
        public int Chosen;

        public override VisualNode Build(ComponentContext context) =>
            new SegmentedControl(Ranges, Chosen, _ => { }, new SegmentedTheme
            {
                SelectedGlyph = Icons.Check,
                SelectedMark = new PartStyle
                {
                    IconSize = 18,
                    Padding = new EdgeInsets(0, 0, 8, 0),
                    Transition = new TransitionSpec(StyleChannels.Size, 100) { Easing = new Curve(0, 0, 1, 1) },
                },
            });
    }

    [Fact]
    public void TheMarksWidth_Glides_WhereItsLookSaysSo()
    {
        var screen = new Choosing();
        var host = new PhotonHost(screen, Photon, TestSettings.Light, 390, 400);
        float[] Marks(double time) => Walk(host.RenderFrame(new DisplayListBuilder(), time).Root)
            .Where(node => node.Source is Box { Style.Clip: true }).Select(node => node.Bounds.Width).ToArray();
        try
        {
            Marks(0).Should().Equal(26, 0, 0);
            screen.Chosen = 1;
            host.Invalidate();
            Marks(1000);
            Marks(1050).Should().Equal(13, 13, 0);
            Marks(1100).Should().Equal(0, 26, 0);
        }
        finally
        {
            host.Unmount();
        }
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var found in Walk(child))
                yield return found;
    }

    [Fact]
    public void AScreenReaderHearsThreeRadios_TheSecondSelected_AndNoImage()
    {
        var drawn = Draw(new SegmentedControl(Ranges, 1, _ => { }), MaterialTheme.Instance);

        drawn.Semantics.Where(node => node.Role == SemanticRole.Radio).Select(node => (node.Label, node.Checked == SemanticCheck.On))
            .Should().Equal(("Day", false), ("Week", true), ("Month", false));
        drawn.Semantics.Should().NotContain(node => node.Role == SemanticRole.Image);
    }

    [Fact]
    public void TheSelectedLookWinsOverThePlaces()
    {
        var drawn = Draw(new SegmentedControl(Ranges, 0, _ => { }), Styled(new SegmentedTheme
        {
            First = new PartStyle { CornerRadius = new CornerRadii(9, 0, 0, 9) },
            Selected = new PartStyle { CornerRadius = new CornerRadii(9) },
        }));

        Style(drawn.Segments[0]).CornerRadius.Should().Be(new CornerRadii(9));
    }

    [Fact]
    public void AControlOfOneSegment_TakesOnly_AndNeitherEnd()
    {
        var drawn = Draw(new SegmentedControl(["All"], 0, _ => { }), Styled(new SegmentedTheme
        {
            First = new PartStyle { Elevation = 2 },
            Last = new PartStyle { Elevation = 3 },
            Only = new PartStyle { Opacity = 0.5f },
        }));

        var only = Style(drawn.Segments[0]);
        only.Opacity.Should().Be(0.5f);
        only.Elevation.Should().Be(1, "the selected thumb's, not an end's");
    }

    [Fact]
    public void ADisabledControl_DrawsEachPartsDisabledLook_AndNoOpacityOverTheWhole()
    {
        var control = new SegmentedControl(Ranges, 0, _ => { }, disabled: true);
        var drawn = Draw(control, MaterialTheme.Instance);

        (Style(drawn.Track).Opacity ?? 1).Should().Be(1);
        var ink = MaterialTheme.Instance.TextPrimary;
        ((Text)drawn.Labels[1].Source).Color.Should().Be(ink.WithOpacity(0.38f));
        var outline = Style(drawn.Segments[1]).Border;
        outline.Top.Color.Should().Be(ink.WithOpacity(0.12f));
    }

    [Fact]
    public void AStepperTakesItsContainerFromTheStepperParts_AndTheTrackDoesNot()
    {
        var fill = new ColorToken(Color.FromRgb(1, 2, 3));
        var theme = Styled(new SegmentedTheme
        {
            Stepper = new StepperParts { Container = new PartStyle { Background = fill } },
        });

        Style(Draw(new Stepper(2), theme).Track).Background.Should().Be((Brush)fill);
        Style(Draw(new SegmentedControl(Ranges, 0, _ => { }), theme).Track).Background.Should().NotBe((Brush)fill);
    }

    /// <summary>A slot whose large size states a look of its own, and nothing about the others.</summary>
    private static SegmentedTheme Large(PartStyle look, PartStyle? segment = null) => new()
    {
        Segment = segment,
        Controls = new ControlsTheme { Container = new SizeStyles { Large = look } },
    };

    [Fact]
    public void WhatASizeStates_ReachesTheSegments_AndItsCornersTheTrack()
    {
        var theme = Styled(Large(new PartStyle
        {
            Padding = EdgeInsets.Symmetric(20, 4),
            Background = ColorRole.SurfaceSubtle,
            Opacity = 0.9f,
            CornerRadius = new CornerRadii(16),
            Pressed = new PartDiff { CornerRadius = new CornerRadii(12) },
        }));
        Drawn Of(SizeVariant size) => Draw(new SegmentedControl(Ranges, 1, _ => { }, size: size), theme);

        var large = Of(SizeVariant.Large);
        var segment = Style(large.Segments[0]);
        segment.Padding.Should().Be(EdgeInsets.Symmetric(20, 4));
        segment.Background.Should().Be((Brush)Photon.SurfaceSubtle);
        segment.Opacity.Should().Be(0.9f);
        segment.Pressed!.CornerRadius.Should().Be(new CornerRadii(12));
        Style(large.Track).CornerRadius.Should().Be(new CornerRadii(16));
        segment.CornerRadius.Should().Be(new CornerRadii(13), "a segment follows the track's corners inside its lip of 3");

        var medium = Of(SizeVariant.Medium);
        Style(medium.Segments[0]).Background.Should().BeNull("the look is the large size's");
        Style(medium.Track).CornerRadius.Should().NotBe(new CornerRadii(16));
    }

    [Fact]
    public void ANearerSegmentBeatsTheThemesSize_AndTheNearerSizeBeatsIt()
    {
        var theme = Styled(Large(new PartStyle { Opacity = 0.9f, Elevation = 2 }, segment: new PartStyle { Opacity = 0.8f }));
        BoxStyle Of(SegmentedTheme? style) =>
            Style(Draw(new SegmentedControl(Ranges, 1, _ => { }, style, size: SizeVariant.Large), theme).Segments[0]);

        Of(null).Opacity.Should().Be(0.9f, "a size refines the segment of its own layer");
        Of(new SegmentedTheme { Segment = new PartStyle { Opacity = 0.5f } }).Opacity.Should().Be(0.5f);
        Of(new SegmentedTheme { Segment = new PartStyle { Opacity = 0.5f } }).Elevation.Should().Be(2, "what it leaves unsaid stays");
        Of(Large(new PartStyle { Opacity = 0.4f }, segment: new PartStyle { Opacity = 0.5f })).Opacity.Should().Be(0.4f);
    }

    [Fact]
    public void ASizesOutlineAndGap_AreTheSegmentsOutlines_AndTheMarksDistance()
    {
        var theme = Styled(new SegmentedTheme
        {
            Segment = new PartStyle { Border = new ThemeBorder(1, ColorRole.BorderStrong) },
            SelectedGlyph = Icons.Check,
            Controls = new ControlsTheme
            {
                OutlineWidth = new SizeLadder { Large = 2 },
                Gap = new SizeLadder { Large = 11 },
            },
        });
        Drawn Of(SizeVariant size) => Draw(new SegmentedControl(Ranges, 1, _ => { }, size: size), theme);
        static float Mark(Drawn drawn) => drawn.All.Single(node => node.Source is Icon && node.Parent!.Bounds.Width > 0).Parent!.Bounds.Width;

        Style(Of(SizeVariant.Large).Segments[0]).Border.Top.Width.Should().Be(2);
        Style(Of(SizeVariant.Medium).Segments[0]).Border.Top.Width.Should().Be(1);
        Mark(Of(SizeVariant.Large)).Should().Be(IconSize.Dense + 11);
        Mark(Of(SizeVariant.Medium)).Should().Be(IconSize.Dense + Sizing.Gap(SizeVariant.Medium), "the ladder's, where none is stated");
    }

    [Fact]
    public void AStepperOfASize_TakesItsLookOnTheFrame_ItsTypeOnTheValue_AndItsIconSizeOnTheGlyphs()
    {
        var theme = Styled(new SegmentedTheme
        {
            Controls = new ControlsTheme
            {
                Container = new SizeStyles { Large = new PartStyle { Elevation = 2, Role = TypeRole.Title, IconSize = 28 } },
                OutlineWidth = new SizeLadder { Large = 3 },
            },
        });
        Drawn Of(SizeVariant size) => Draw(new Stepper(2, size: size), theme);

        var large = Of(SizeVariant.Large);
        Style(large.Track).Elevation.Should().Be(2);
        Style(large.Track).Border.Top.Width.Should().Be(3);
        ((Text)large.Labels[0].Source).StyleOverride.Should().Be(Photon.Type(TypeRole.Title));
        large.All.Where(node => node.Source is Icon).Select(node => node.Bounds.Width).Should().Equal(28, 28);

        var medium = Of(SizeVariant.Medium);
        Style(medium.Track).Elevation.Should().Be(0);
        medium.All.Where(node => node.Source is Icon).Select(node => node.Bounds.Width).Should().Equal(IconSize.Dense, IconSize.Dense);
    }

    /// <summary>What the forward and back arrows choose on a wrapped control whose <paramref name="selected"/> segment is
    /// chosen: the control is one stop, which Tab reaches.</summary>
    private static List<int> Arrow(int selected, string key)
    {
        var chosen = new List<int>();
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(SmallFilters(selected, chosen.Add));
        var host = new PhotonHost(page, Wrapping, TestSettings.Light, 390, 400);
        try
        {
            host.RenderFrame(new DisplayListBuilder());
            host.KeyDown("Tab").Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder());
            host.KeyDown(key).Should().BeTrue();
            return chosen;
        }
        finally
        {
            host.Unmount();
        }
    }

    [Fact]
    public void TheArrowsReachEverySegmentOfAWrappedControl_InTheOrderGiven()
    {
        var lines = Draw(SmallFilters(0), Wrapping).Segments
            .GroupBy(segment => segment.Bounds.Y).Select(line => line.Count()).ToList();
        lines.Should().Equal([3, 2], "the case is a line of three and one of two");

        Arrow(2, "ArrowRight").Should().Equal([3], "from the end of the first line to the start of the second");
        Arrow(4, "ArrowRight").Should().Equal([0], "from the last to the first");
        Arrow(3, "ArrowLeft").Should().Equal([2]);
    }

    [Fact]
    public void TheTreeIsTheSameUnderEitherOverflow()
    {
        (SemanticRole, string, SemanticCheck?)[] Read(IAppTheme theme) =>
            Draw(new SegmentedControl(Filters, 1, _ => { }), theme).Semantics
                .Select(node => (node.Role, node.Label, node.Checked)).ToArray();

        var wrapped = Read(Wrapping);
        wrapped.Should().Equal(Read(Photon));
        wrapped.Count(node => node.Item1 == SemanticRole.Radio).Should().Be(5);
    }

    [Fact]
    public void ALabelThatBreaks_GrowsItsSegmentAlone_AndTheOthersKeepTheirHeightCentred()
    {
        var drawn = Draw(new SegmentedControl(["Day", "Em verificação · 0 de 7 processos abertos", "Month"], 0, _ => { }),
            MaterialTheme.Instance);

        var segments = drawn.Segments;
        drawn.Labels[1].Text!.Lines.Count.Should().BeGreaterThan(1);
        drawn.Labels[1].Text!.Lines.Should().OnlyContain(line => !line.Ellipsized);
        segments[1].Bounds.Height.Should().BeGreaterThan(40);
        segments[0].Bounds.Height.Should().Be(40);
        segments[2].Bounds.Height.Should().Be(40);
        var centre = segments[1].Bounds.Y + segments[1].Bounds.Height / 2;
        (segments[0].Bounds.Y + 20).Should().BeApproximately(centre, 0.01f);
        (drawn.Labels[0].Bounds.Y + drawn.Labels[0].Bounds.Height / 2).Should().BeApproximately(centre, 0.5f,
            "a short label is centred in the height its segment keeps");
    }
}
