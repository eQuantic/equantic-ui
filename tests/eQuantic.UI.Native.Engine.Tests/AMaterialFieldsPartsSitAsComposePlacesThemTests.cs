using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHERE THE PARTS OF MATERIAL'S FIELDS SIT (#815): the room Compose's <c>TextFieldImpl.kt</c> and Material Web give the
/// affixes, the icons, the supporting line and the count, a field in a narrow parent, its two
/// multiline places, the search bar (<c>SearchBarTokens.kt</c>) and the menu's field, read from a Photon frame.
/// </summary>
public class AMaterialFieldsPartsSitAsComposePlacesThemTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    private static MaterialColorRoles Roles => M.Value<MaterialColorRoles>();

    private static Color Light(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static readonly Rect Whole = new(0, 0, 400, 56);

    private static Rect Bounds(DrawCommand command) => command.Transform.TransformBounds(command.Shape.Rect);

    /// <summary>Where a run that starts at <paramref name="run"/> ends in the layout: the headless raster cuts its width at
    /// whole pixels, so the end is read from the measurer the layout asks.</summary>
    private static float End(Rect run, string text, TypeRole role) => run.X
        + ApproximateTextMeasurer.Instance.Measure(text, M.Type(role), TypeScale.None, float.PositiveInfinity, 1).Width;

    /// <summary>A glyph drawn headless: its placeholder disc, its ink at 0.3.</summary>
    private static Rect Disc(DrawCommand[] commands, ColorToken ink) =>
        Bounds(commands.First(c => !c.Glyphs && c.Paint.Color == Light(ink).WithOpacity(0.30f)));

    /// <summary>The field's container: what its indicator or outline is drawn on.</summary>
    private static Rect Container(DrawCommand[] commands) =>
        Bounds(commands.First(c => c.Kind == DrawCommandKind.Border && c.Paint.Color.A > 0));

    [Fact]
    public void AnAffixSitsTwoFromTheText_AndTheSuffixSixteenFromTheEnd()
    {
        var commands = MaterialFrame.Of(new TextInput("12", _ => { }, title: "Amount", prefix: "$", suffix: ".00"));
        // The raised label wears the affixes' colour, and the empty line holding its place the value's, both above the text.
        var value = MaterialFrame.Words(commands, Light(Roles.OnSurface), Whole, below: 20);
        var affixes = MaterialFrame.Words(commands, Light(Roles.OnSurfaceVariant), Whole, below: 20);

        affixes.X.Should().BeApproximately(16, 0.5f);
        // Compose's TextFieldImpl.kt places the text at the prefix's measured width, its 2dp padding in it. The layout's
        // measurer gives "$" its advance in BodyLarge, tracking included, where the headless raster counts 8 a character.
        var prefix = ApproximateTextMeasurer.Instance.Measure("$", M.Type(TypeRole.BodyL), TypeScale.None,
            float.PositiveInfinity, 1).Width;
        value.X.Should().BeApproximately(16 + prefix + 2, 0.5f, "2 lie between the prefix and the text");
        var suffix = commands.Where(c => c.Glyphs && c.Paint.Color == Light(Roles.OnSurfaceVariant))
            .Select(Bounds).Where(r => r.Y >= 20).MaxBy(r => r.X);
        End(suffix, ".00", TypeRole.BodyL).Should().BeApproximately(400 - 16, 0.5f, "the suffix ends the row");
    }

    [Theory]
    [InlineData("filled, labelled")]
    [InlineData("filled")]
    [InlineData("outlined, labelled")]
    [InlineData("outlined")]
    public void TheIconsAreTwelveFromTheEnds_AndSixteenFromTheText(string field)
    {
        // TextFieldImpl.kt centres an icon of 24 in a box of 48 at the container's edge, and starts the text 4 past it.
        var commands = MaterialFrame.Of(new TextInput("Ada", _ => { }, title: field.EndsWith("labelled") ? "Name" : null,
            leading: new Icon(Icons.Search), trailing: new Icon(Icons.Close),
            style: field.StartsWith("outlined") ? MaterialFields.Outlined : null));
        var discs = commands.Where(c => !c.Glyphs && c.Paint.Color == Light(Roles.OnSurfaceVariant).WithOpacity(0.30f))
            .Select(Bounds).OrderBy(r => r.X).ToArray();

        discs.Should().HaveCount(2);
        discs[0].X.Should().BeApproximately(12, 0.5f);
        discs[0].Width.Should().BeApproximately(24, 0.5f);
        (discs[1].X + discs[1].Width).Should().BeApproximately(400 - 12, 0.5f);
        var value = MaterialFrame.Words(commands, Light(Roles.OnSurface), Whole, below: field == "filled, labelled" ? 20 : 0);
        value.X.Should().BeApproximately(12 + 24 + 16, 0.5f);
    }

    [Theory]
    [InlineData("labelled")]
    [InlineData("unlabelled")]
    [InlineData("several lines")]
    [InlineData("unlabelled, several lines")]
    [InlineData("with an icon")]
    public void TheSidesAnInstanceStates_AreItsSidesInEveryCase(string field)
    {
        var several = field.EndsWith("several lines");
        var icon = field == "with an icon";
        TextInput Drawn(InputTheme style) => new("Ada", _ => { }, title: field.StartsWith("unlabelled") ? null : "Name",
            lines: several ? 3 : 1, leading: icon ? new Icon(Icons.Search) : null, style: style);
        InputTheme[] styles =
        [
            new() { Rest = new FieldParts { Container = new PartStyle { Padding = EdgeInsets.Symmetric(30, 0) } } },
            new() { Controls = new ControlsTheme { PaddingX = MaterialTheme.OneSize(30) } },
        ];

        foreach (var style in styles)
        {
            var commands = MaterialFrame.Of(Drawn(style));
            var value = MaterialFrame.Words(commands, Light(Roles.OnSurface), new Rect(0, 0, 400, 120),
                below: field.StartsWith("unlabelled") ? 0 : 20);

            value.X.Should().BeApproximately(icon ? 30 + 24 + 16 : 30, 0.5f);
            // The room over several lines is their case's: an instance's one line says nothing of it.
            if (several) value.Y.Should().BeApproximately(field.StartsWith("unlabelled") ? 16 : 24, 0.5f);
        }
    }

    [Fact]
    public void AnEndWithNoIconKeepsItsSixteen()
    {
        var commands = MaterialFrame.Of(new TextInput("Ada", _ => { }, title: "Name", trailing: new Icon(Icons.Close)));

        MaterialFrame.Words(commands, Light(Roles.OnSurface), Whole, below: 20).X.Should().BeApproximately(16, 0.5f);
        var disc = Disc(commands, Roles.OnSurfaceVariant);
        (disc.X + disc.Width).Should().BeApproximately(400 - 12, 0.5f);
    }

    [Fact]
    public void ACutOutLabelRisesPastALeadingIconToTheContainersStart()
    {
        InputTheme outlined = MaterialFields.Outlined;
        Rect Label(VisualNode node, ColorToken ink)
        {
            var commands = MaterialFrame.Of(node);
            return MaterialFrame.Words(commands, Light(ink), Whole);
        }

        VisualNode Field() => new TextInput("", _ => { }, title: "Name", leading: new Icon(Icons.Search), style: outlined);

        Label(Field(), Roles.OnSurfaceVariant).X.Should().BeApproximately(12 + 24 + 16, 0.5f, "at rest it lies where the text does");
        Label(new Simulated(SimulatedState.Focused, Field()), Roles.Primary).X.Should().BeApproximately(16, 0.5f);
    }

    [Fact]
    public void TheSupportingLineIsFourUnderTheContainer_AndSixteenFromEachEnd()
    {
        var commands = MaterialFrame.Of(new TextInput("Ada", _ => { }, title: "Name", helper: "Help",
            counter: new Text("3/10")));
        var container = Container(commands);
        var under = new Rect(0, container.Y + container.Height, 400, 40);
        var runs = commands.Where(c => c.Glyphs && c.Paint.Color == Light(Roles.OnSurfaceVariant))
            .Select(Bounds).Where(r => r.Y >= under.Y).OrderBy(r => r.X).ToArray();

        runs.Should().HaveCount(2);
        runs[0].X.Should().BeApproximately(16, 0.5f);
        (runs[0].Y - under.Y).Should().BeApproximately(4, 0.5f);
        runs[0].Height.Should().BeApproximately(16, 0.5f, "BodySmall");
        End(runs[1], "3/10", TypeRole.Caption).Should().BeApproximately(400 - 16, 0.5f);
    }

    [Fact]
    public void AFieldInANarrowParentTakesWhatItOffers()
    {
        // TextFieldDefaults.MinWidth is 280 under defaultMinSize, which a parent that offers less overrides.
        var commands = MaterialFrame.Of(new TextInput("Ada", _ => { }, title: "Name"), width: 200);

        Container(commands).Width.Should().BeApproximately(200, 0.5f);
    }

    [Fact]
    public void ADateAndATimeSideBySide_TakeAHalfEach_OnAPhone()
    {
        var commands = MaterialFrame.Of(new DateTimePicker(new DateTime(2026, 3, 4, 9, 30, 0), _ => { }), width: 360);
        var lines = commands.Where(c => c.Kind == DrawCommandKind.Border && c.Paint.Color.A > 0).Select(Bounds).ToArray();

        lines.Should().HaveCount(2);
        lines.Should().OnlyContain(line => line.X + line.Width <= 360.5f, "each half is as wide as its share");
    }

    [Theory]
    [InlineData(null, 16)]
    [InlineData("Note", 24)]
    public void SeveralLinesStartAtSixteen_OrUnderTheRaisedLabel(string? title, float top)
    {
        var commands = MaterialFrame.Of(new TextInput("Ada", _ => { }, title: title, lines: 3));
        var value = MaterialFrame.Words(commands, Light(Roles.OnSurface), new Rect(0, 0, 400, 120), below: title is null ? 0 : 20);

        value.Y.Should().BeApproximately(top, 0.5f);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Note")]
    public void AnIconStandsInTheMiddleOfSeveralLines_AndAPrefixOnTheFirst(string? title)
    {
        // TextFieldImpl.kt centres the icons over the height, whatever the lines, and lays the prefix where the text starts.
        var commands = MaterialFrame.Of(new TextInput("12", _ => { }, title: title, leading: new Icon(Icons.Search), prefix: "$", lines: 4));
        var container = Container(commands);
        var room = new Rect(0, 0, 400, 200);
        var value = MaterialFrame.Words(commands, Light(Roles.OnSurface), room, below: title is null ? 0 : 20);
        var prefix = MaterialFrame.Words(commands, Light(Roles.OnSurfaceVariant), room, below: title is null ? 0 : 20);
        var icon = Disc(commands, Roles.OnSurfaceVariant);

        container.Height.Should().BeApproximately((title is null ? 16 + 16 : 24 + 8) + 4 * 24, 0.5f);
        (icon.Y + icon.Height / 2).Should().BeApproximately(container.Height / 2, 0.5f);
        prefix.Y.Should().BeApproximately(value.Y, 0.5f);
        value.Y.Should().BeApproximately(title is null ? 16 : 24, 0.5f);
    }

    [Fact]
    public void ALineWithNoLabelAndAButtonAtItsEnd_KeepsItsFiftySix()
    {
        var commands = MaterialFrame.Of(new TextInput("Ada", _ => { },
            trailing: new IconButton(new Icon(Icons.Close), "Clear", onPressed: () => { })));

        Container(commands).Height.Should().BeApproximately(56, 0.5f);
        var value = MaterialFrame.Words(commands, Light(Roles.OnSurface), Whole);
        value.Y.Should().BeApproximately(16, 0.5f);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ada")]
    public void TheSearchFieldIsMaterialsSearchBar(string query)
    {
        var commands = MaterialFrame.Of(new SearchField(query, _ => { }, placeholder: "Search people"));
        var fill = commands.First(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Light(Roles.SurfaceContainerHigh));
        var container = Bounds(fill);

        container.Height.Should().BeApproximately(56, 0.5f);
        fill.Shape.Radii.TopLeft.Should().BeApproximately(28, 0.5f, "fully rounded");
        fill.Shape.Radii.BottomRight.Should().BeApproximately(28, 0.5f);
        commands.Should().Contain(c => c.Kind == DrawCommandKind.ShadowRRect, "SearchBarTokens' ContainerElevation is Level3");
        commands.Where(c => c.Kind == DrawCommandKind.Border && c.Paint.Color.A > 0).Should().BeEmpty("a search bar draws no line");

        Disc(commands, Roles.OnSurface).X.Should().BeApproximately(16, 0.5f);
        var text = MaterialFrame.Words(commands, Light(query.Length == 0 ? Roles.OnSurfaceVariant : Roles.OnSurface), container);
        text.X.Should().BeApproximately(16 + 24 + 16, 0.5f);
        text.Height.Should().BeApproximately(24, 0.5f, "BodyLarge");
    }

    [Fact]
    public void TheMenusArrowIsTwelveFromTheEnd()
    {
        var commands = MaterialFrame.Of(new Select(["Lisbon", "Porto"], 0, title: "City"));
        var arrow = Disc(commands, Roles.OnSurfaceVariant);

        (arrow.X + arrow.Width).Should().BeApproximately(400 - 12, 0.5f, "ExposedDropdownMenu.kt puts it in the field's trailing icon");
    }

    [Theory]
    [InlineData("rest")]
    [InlineData("hovered")]
    [InlineData("focused")]
    public void TheMenusFieldIsTheTextField(string state)
    {
        // Its container is the button that opens the menu, so the states are a pointer's and a keyboard's own.
        var host = new PhotonHost(new Select(["Lisbon", "Porto"], 0, title: "City"), M, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(new DisplayListBuilder());
        if (state == "hovered") host.PointerMove(100, 28);
        if (state == "focused") host.KeyDown("Tab");
        host.RenderFrame(new DisplayListBuilder(), 1000);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 2000);
        var commands = builder.Build().Commands.ToArray();
        var line = commands.Where(c => c.Kind == DrawCommandKind.Border && c.Paint.Color.A > 0).Should()
            .ContainSingle("the menu's field draws the indicator and no outline").Subject;

        line.Border!.Value.Widths.Should().Be(new EdgeInsets(0, 0, 0, state == "focused" ? 2 : 1));
        line.Paint.Color.Should().Be(Light(state switch
        {
            "hovered" => Roles.OnSurface,
            "focused" => Roles.Primary,
            _ => Roles.OnSurfaceVariant,
        }));
        commands.Should().Contain(c => c.Kind == DrawCommandKind.FillRRect
            && c.Paint.Color == Light(Roles.SurfaceContainerHighest) && c.Shape.Radii == new CornerRadii(4, 4, 0, 0));
    }

    [Fact]
    public void TheMenusPanelRoundsAllFourCorners()
    {
        var select = new Select(["Lisbon", "Porto"], 0, title: "City");
        var host = new PhotonHost(select, M, TestSettings.Light, 400, 400) { TextRasterizer = new FixedWidthRasterizer() };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        host.PressDown(100, 28);
        host.PressUp(100, 28);
        builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var commands = builder.Build().Commands.ToArray();

        var panel = commands.Where(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Light(M.Surface)).ToArray();
        panel.Should().NotBeEmpty("the panel is up");
        panel.Should().Contain(c => c.Shape.Radii == new CornerRadii(4), "a menu is extra-small on all four corners");
    }
}
