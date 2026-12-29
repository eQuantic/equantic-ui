using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What Photon picks for itself inside a section takes the section's colours, at every contrast level and in both modes
/// (#2310, #2311): the ink of what names no colour, a field's text, caret, selection and placeholder, the carets of code
/// and of a sheet, the focus ring, a drawing, a pattern and a table's scrollbars. A foreground stated above wins over the
/// section's ink, outside the section too. Each was the host's theme's: the section's was read only by the components.
/// </summary>
public class SubtreeThemeColoursTests
{
    private static readonly IAppTheme App = PhotonTheme.Instance;

    /// <summary>A token with a colour of its own in each of its six legs, so a paint names the leg it was resolved to.</summary>
    private static ColorToken Own(byte tone) => new ColorToken(new Color(tone, 1, 1, 255), new Color(tone, 2, 2, 255))
        .WithMore(new Color(tone, 3, 3, 255), new Color(tone, 4, 4, 255))
        .WithMedium(new Color(tone, 5, 5, 255), new Color(tone, 6, 6, 255));

    private static readonly ColorToken Ink = Own(200), Ring = Own(180), Gap = Own(160), Hint = Own(140), Wash = Own(120),
        Thumb = Own(100), Track = Own(80), Stated = Own(60);

    private static readonly IAppTheme Brand = RecolouredTheme.Of(App,
        (nameof(IAppTheme.TextPrimary), Ink), (nameof(IAppTheme.FocusRing), Ring), (nameof(IAppTheme.Surface), Gap),
        (nameof(IAppTheme.Placeholder), Hint), (nameof(IAppTheme.Selection), Wash),
        (nameof(IAppTheme.ScrollbarThumb), Thumb), (nameof(IAppTheme.ScrollbarTrack), Track));

    public static TheoryData<ThemeMode, ContrastLevel> Levels()
    {
        var levels = new TheoryData<ThemeMode, ContrastLevel>();
        foreach (var mode in Enum.GetValues<ThemeMode>())
            foreach (var contrast in Enum.GetValues<ContrastLevel>())
                levels.Add(mode, contrast);
        return levels;
    }

    private static readonly VectorDrawing Square = new(0, 0, 20, 20, [new VectorShape("M0 0 H20 V20 H0 Z", VectorPaint.Inherit)]);

    /// <summary>The colour of every fill of <paramref name="node"/> with no platform text or icon service, where a text and a
    /// drawing are bars at 30% of the colour their glyphs would take.</summary>
    private static Color[] Bars(VisualNode node, ThemeMode mode = ThemeMode.Light, ContrastLevel contrast = ContrastLevel.Standard)
    {
        var builder = new DisplayListBuilder();
        PhotonRealizer.Realize(node, 300, 300, App, TestSettings.In(mode) with { Contrast = contrast }, builder);
        return builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.FillRRect).Select(c => c.Paint.Color).ToArray();
    }

    private static Color Bar(ColorToken token, ThemeMode mode = ThemeMode.Light, ContrastLevel contrast = ContrastLevel.Standard) =>
        token.Resolve(mode, contrast).WithOpacity(0.30f);

    private static Column Column(params VisualNode[] children)
    {
        var column = new Column(gap: Space.S2);
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary>What names no colour: a text, an icon and a drawing.</summary>
    private static Column Unnamed() => Column(new Text("a"), new Icon(Icons.Info), new Drawing(Square, 20));

    [Theory]
    [MemberData(nameof(Levels))]
    public void WhatNamesNoColour_IsDrawnInTheSectionsInk_AndTheHostsOutsideIt(ThemeMode mode, ContrastLevel contrast)
    {
        var bars = Bars(Column(Unnamed(), new Theme(Brand, Unnamed()), Unnamed()), mode, contrast);

        var (inside, outside) = (Bar(Ink, mode, contrast), Bar(App.TextPrimary, mode, contrast));
        bars.Should().Equal(outside, outside, outside, inside, inside, inside, outside, outside, outside);
    }

    [Fact]
    public void AForegroundStatedAbove_WinsOverTheSectionsInk_InsideItAndOutsideIt()
    {
        var above = new Box(new BoxStyle { Foreground = Stated }, new Theme(Brand, Unnamed()));
        var inside = new Theme(Brand, new Box(new BoxStyle { Foreground = Stated }, Unnamed()));

        Bars(above).Should().Equal(Enumerable.Repeat(Bar(Stated), 3), "the colour a box states reaches what stands under it, a drawing too");
        Bars(inside).Should().Equal(Enumerable.Repeat(Bar(Stated), 3));
    }

    /// <summary>A foreground only a state says is in effect while the box is in that state, as on the web.</summary>
    [Fact]
    public void AForegroundOnlyAStateSays_WinsWhileTheBoxIsInIt()
    {
        VisualNode Box() => new Box(new BoxStyle { Hover = new StyleDiff { Foreground = Stated } }, new Theme(Brand, new Text("a")));

        Bars(Box()).Should().Equal(Bar(Ink));
        Bars(new Simulated(SimulatedState.Hovered, Box())).Should().Equal(Bar(Stated));
    }

    [Fact]
    public void ANearerSection_Wins_AndTheOuterOneIsInEffectAfterIt()
    {
        Bars(new Theme(Brand, Column(new Theme(App, new Text("a")), new Text("b")))).Should().Equal(Bar(App.TextPrimary), Bar(Ink));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void AField_IsDrawnInTheSectionsColours(ThemeMode mode, ContrastLevel contrast)
    {
        Bars(new Theme(Brand, new TextEntry("typed", _ => { })), mode, contrast).Should().Equal(Bar(Ink, mode, contrast));
        Bars(new Theme(Brand, new TextEntry("", _ => { }, placeholder: "hint")), mode, contrast).Should().Equal(Bar(Hint, mode, contrast));

        var host = Host(new Theme(Brand, new TextEntry("typed", _ => { }, label: "Field")), TestSettings.In(mode) with { Contrast = contrast });
        var field = host.RenderFrame(new DisplayListBuilder()).TextRegions.Single().Bounds;
        host.PressDown(field.Center.X, field.Center.Y);
        host.PressUp(field.Center.X, field.Center.Y);
        host.KeyDown("End");
        host.KeyDown("ArrowLeft", KeyModifiers.Shift);

        var frame = Frame(host);

        frame.Single(c => c.Kind == DrawCommandKind.Texture).Paint.Color.Should().Be(Ink.Resolve(mode, contrast), "the text");
        Fills(frame).Should().Equal([Wash.Resolve(mode, contrast), Ink.Resolve(mode, contrast)], "the band of the selected character, then the caret");
    }

    /// <summary>
    /// A theme may answer an opaque selection. The band stands under the text, never over it, and the selected characters are
    /// drawn once, in the colour the theme answers for them, as a browser's <c>::selection</c> draws them.
    /// </summary>
    [Fact]
    public void AFieldsOpaqueSelection_StandsUnderItsText_WhoseSelectedCharactersTakeOnSelection()
    {
        var (plain, marked) = (Selecting(Brand), Selecting(RecolouredTheme.Of(Brand, (nameof(IAppTheme.OnSelection), Stated))));

        plain.Select(command => command.Paint.Color).Should().Equal([Wash.Light, Ink.Light, Ink.Light], "the band, the text, the caret");
        plain[1].Kind.Should().Be(DrawCommandKind.Texture);

        marked.Select(command => command.Paint.Color).Should().Equal(
            [Wash.Light, Ink.Light, Stated.Light, Ink.Light, Ink.Light], "the band, the text before, the selected, the text after, the caret");
        var band = marked[0].Shape.Rect;
        var windows = marked[1..4].Select(command => command.Clip!.Value.Rect).ToArray();
        windows[1].X.Should().Be(band.X);
        windows[1].Right.Should().Be(band.Right);
        windows[0].Right.Should().Be(band.X, "no character is drawn in two colours");
        windows[2].X.Should().Be(band.Right);

        static DrawCommand[] Selecting(IAppTheme theme)
        {
            var host = Host(new Theme(theme, new TextEntry("typed", _ => { }, label: "Field")), TestSettings.Light);
            var field = host.RenderFrame(new DisplayListBuilder()).TextRegions.Single().Bounds;
            host.PressDown(field.Center.X, field.Center.Y);
            host.PressUp(field.Center.X, field.Center.Y);
            host.KeyDown("Home");
            host.KeyDown("ArrowRight");
            host.KeyDown("ArrowRight", KeyModifiers.Shift);
            return Frame(host).Where(command => command.Kind is DrawCommandKind.FillRRect or DrawCommandKind.Texture).ToArray();
        }
    }

    /// <summary>A surface whose carets name no colour of their own, of code and of a sheet: the ink is the section's.</summary>
    [Fact]
    public void TheCaretsOfCodeAndOfASheet_AreDrawnInTheSectionsInk()
    {
        var code = new CodeEditorController("x");
        var sheet = new SheetController(rows: 4, cols: 4);
        foreach (var (surface, carets) in new (VisualNode, Func<int>)[]
                 {
                     (new CodeSurface(Filled(), code), () => ((ICodeSurfaceModel)code).Carets.Count),
                     (new SheetSurface(Filled(), sheet), () => ((ISheetSurfaceModel)sheet).Carets.Count),
                 })
        {
            var host = Host(new Theme(Brand, surface), TestSettings.Light);
            host.RenderFrame(new DisplayListBuilder());
            host.PressDown(60, 40);
            host.PressUp(60, 40);
            if (surface is SheetSurface) host.KeyDown("F2");
            host.RenderFrame(new DisplayListBuilder());

            var fills = Fills(Frame(host));

            carets().Should().BePositive($"{surface.NodeKind} is being edited");
            fills.Should().Contain(Ink.Light).And.NotContain(App.TextPrimary.Light, $"{surface.NodeKind} draws its caret in the section");
        }

        static Box Filled() => new(new BoxStyle { Width = 200, Height = 150 });
    }

    /// <summary>What a surface explains is drawn after the page (#1024), and in the section the surface stands in all the same.</summary>
    [Fact]
    public void WhatASurfaceExplains_IsDrawnInTheInkOfItsSection()
    {
        var surfaces = new VisualNode[]
        {
            new CodeSurface(Empty(), new CodeEditorController("x")) { Notes = [Note()] },
            new SheetSurface(Empty(), new SheetController(rows: 4, cols: 4)) { Notes = [Note()] },
        };
        foreach (var surface in surfaces)
            Bars(Column(new Theme(Brand, surface), new Text("after"))).Should().Equal(
                [Bar(App.TextPrimary), Bar(Ink)], $"{surface.NodeKind} explains over the page, in its section");

        static Positioned Note() => new(new Text("note"), top: 160, start: 0);
        static Box Empty() => new(new BoxStyle { Width = 200, Height = 150 });
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void TheFocusRingAndItsGap_AreTheSections(ThemeMode mode, ContrastLevel contrast)
    {
        VisualNode Control() => new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => { });
        var host = Host(Column(new Theme(Brand, Control()), Control()), TestSettings.In(mode) with { Contrast = contrast });
        host.RenderFrame(new DisplayListBuilder());

        host.FocusNext().Should().BeTrue();
        Strokes(Frame(host)).Should().Equal(Gap.Resolve(mode, contrast), Ring.Resolve(mode, contrast));

        host.FocusNext();
        Strokes(Frame(host)).Should().Equal(App.Surface.Resolve(mode, contrast), App.FocusRing.Resolve(mode, contrast));
    }

    /// <summary>A control with no room around it has its ring inside, over what it holds (#2807): in the colours of the
    /// section the control stands in, whatever section it holds. The web draws that one on the control too.</summary>
    [Theory]
    [MemberData(nameof(Levels))]
    public void ARingInsideAControl_IsTheSectionsTheControlStandsIn(ThemeMode mode, ContrastLevel contrast)
    {
        VisualNode Filled() => new Box(new BoxStyle { Width = 40, Height = 40 });
        VisualNode Cut(VisualNode child) => new Box(new BoxStyle { Width = 40, Height = 40, Clip = true }, new Pressable(child, () => { }));
        var host = Host(Column(new Theme(Brand, Cut(Filled())), Cut(new Theme(Brand, Filled()))), TestSettings.In(mode) with { Contrast = contrast });
        host.RenderFrame(new DisplayListBuilder());

        host.FocusNext().Should().BeTrue();
        Strokes(Frame(host)).Should().Equal([Ring.Resolve(mode, contrast), Gap.Resolve(mode, contrast)], "the control is in the section");

        host.FocusNext();
        Strokes(Frame(host)).Should().Equal([App.FocusRing.Resolve(mode, contrast), App.Surface.Resolve(mode, contrast)],
            "the section is in the control");
    }

    [Fact]
    public void APatternThatNamesNoTint_IsDrawnInTheSectionsInk()
    {
        var box = new Box(new BoxStyle { Width = 40, Height = 40, Background = new DrawingPattern(Square, 20) });
        var host = Host(new Theme(Brand, box), TestSettings.Light, 40, 40);
        host.IconRasterizer = new PortableIconRasterizer();
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(40, 40);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[40 * 40 * 4];
        surface.ReadPixelsSrgb(pixels);

        var at = (20 * 40 + 10) * 4;
        new Color(pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]).Should().Be(Ink.Light);
    }

    [Fact]
    public void ATablesScrollbars_AreTheSections()
    {
        var table = new TableView(new UniformTableSpans(1_000, 28), new UniformTableSpans(100, 96),
            (row, column) => new Text($"{row}:{column}", TypeRole.BodyM));
        var host = Host(new Theme(Brand, table), TestSettings.Light with { ReducedMotion = true });
        for (var frame = 0; frame < 4; frame++) host.RenderFrame(new DisplayListBuilder(), frame * 16);

        Fills(Frame(host)).Should().Contain([Thumb.Light, Track.Light]);
    }

    /// <summary>A layer is laid out against the window, and stands in the section where it was opened.</summary>
    [Fact]
    public void ALayerOpenedInASection_KeepsTheSectionsInk()
    {
        var bars = Bars(Column(new Theme(Brand, Column(new Overlay(new Text("in a layer")))), new Text("after")));

        bars.Should().Equal(Bar(App.TextPrimary), Bar(Ink));
    }

    /// <summary>With the platform's own glyphs, which is what a Mac draws: the pixels of a line are the section's ink.</summary>
    [MacFact]
    public void RealGlyphs_InASection_AreItsInk()
    {
        var host = Host(new Theme(Brand, new Text("HHHH", TypeRole.Display)), TestSettings.Light);
        host.TextRasterizer = new CoreTextService();
        var texture = Frame(host).Single(c => c.Kind == DrawCommandKind.Texture);

        texture.Paint.Color.Should().Be(Ink.Light);
    }

    private static PhotonHost Host(VisualNode node, SystemSettings settings, int width = 300, int height = 300) =>
        new(node, App, settings, width, height) { TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false };

    private static DrawCommand[] Frame(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray();
    }

    private static Color[] Fills(DrawCommand[] frame) =>
        frame.Where(c => c.Kind == DrawCommandKind.FillRRect).Select(c => c.Paint.Color).ToArray();

    private static Color[] Strokes(DrawCommand[] frame) =>
        frame.Where(c => c.Kind == DrawCommandKind.StrokeRRect).Select(c => c.Paint.Color).ToArray();
}
