using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A <see cref="ThemeColor"/> and a <see cref="PartStyle"/> that holds them cross a typed boundary and come back equal
/// (#2568's review): a part look in a theme's own record, in a page's state, in a Server Action's result or its argument.
/// The type has no setter and its members are computed from one node, so it is read through the constructor that takes them
/// by name (System.Text.Json's own way to build an immutable value), which is also the shape the compiler matches the browser's
/// twin to. The twin is held to the same payloads in <c>theme-bridge.spec.ts</c>, from the fixture <c>ThemeBridgeTests</c> writes.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): with the constructor not marked for the serializer, a colour came back none, and a part
/// look's colours with it; a constructor that drops the opacity came back at 1.
/// </para>
/// </summary>
public class ThemeColorWireTests
{
    private static readonly ColorToken Brand = new ColorToken(Color.FromRgb(0x12, 0xAB, 0x34), Color.FromRgb(0x56, 0xCD, 0x78))
        .WithMore(Color.FromRgb(0x01, 0x80, 0x10), Color.FromRgb(0x90, 0xFF, 0xA0));

    public static TheoryData<string> Names() => new(Colours.Keys);

    private static readonly Dictionary<string, ThemeColor> Colours = new()
    {
        ["none"] = ThemeColor.None,
        ["a role"] = ColorRole.BorderStrong,
        ["a role of a variant"] = ThemeColor.Of(ColorRole.Base, Variant.Info),
        ["a literal with its More legs"] = Brand,
        ["a role at a third"] = ColorRole.Pressed.WithOpacity(1f / 3f),
        ["a layer over a role"] = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base),
        ["a literal over a role"] = ((ThemeColor)Brand).Over(ColorRole.Base),
        ["a composite at an opacity"] = ColorRole.OnBase.Over(ColorRole.Base).WithOpacity(0.5f),
        ["three deep"] = ColorRole.OnBase.WithOpacity(0.1f).Over(ColorRole.Base.WithOpacity(0.5f).Over(ColorRole.Surface)),
        ["half way between two roles"] = ColorRole.Subtle.MidpointWith(ColorRole.Pressed.WithOpacity(0.24f)),
        ["a midpoint over a role, at an opacity"] = ColorRole.Base.MidpointWith(Brand).Over(ColorRole.Surface).WithOpacity(0.5f),
    };

    [Theory]
    [MemberData(nameof(Names))]
    public void AColour_ComesBackEqual_FromTheWireItWasWrittenOn(string name)
    {
        var colour = Colours[name];

        var json = JsonSerializer.Serialize(colour, EqJson.Options);
        var back = JsonSerializer.Deserialize<ThemeColor>(json, EqJson.Options);

        back.Should().Be(colour, $"{name}: {json}");
        back.Opacity.Should().Be(colour.Opacity, "the opacity is the single it was, not four decimals of it");
    }

    [Fact]
    public void APartLook_ComesBackEqual_ColoursAndDiffsIncluded()
    {
        var look = new PartStyle
        {
            Background = ColorRole.Base,
            Foreground = Brand,
            Border = new ThemeBorder(1, ColorRole.BorderStrong.WithOpacity(0.5f)),
            Elevation = 2,
            Hover = new PartDiff { Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base), Elevation = 3 },
            Pressed = new PartDiff { Background = ((ThemeColor)Brand).Over(ColorRole.Base) },
            Disabled = new PartDiff { Foreground = ThemeColor.None },
        };

        var back = JsonSerializer.Deserialize<PartStyle>(JsonSerializer.Serialize(look, EqJson.Options), EqJson.Options);

        back.Should().Be(look);
    }

    /// <summary>A box's border, four sides of its own, comes back from the wire as it went (#712): the constructor the
    /// wire builds it with is the one that takes the four.</summary>
    [Fact]
    public void ABorder_ComesBackEqual_SideBySide()
    {
        var box = new BoxStyle
        {
            Border = new Border(new BorderSide(3, Brand, BorderLine.Dashed), default, new BorderSide(1, Brand), default),
        };
        var outline = new Border(2, Brand, BorderLine.Dotted) { Align = BorderAlign.Outside };

        JsonSerializer.Deserialize<Border>(JsonSerializer.Serialize(box.Border, EqJson.Options), EqJson.Options)
            .Should().Be(box.Border);
        JsonSerializer.Deserialize<Border>(JsonSerializer.Serialize(outline, EqJson.Options), EqJson.Options)
            .Should().Be(outline);
    }

    [Fact]
    public void AColour_IsWrittenAsTheMembersItIsMadeOf()
    {
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base), EqJson.Options));
        var written = json.RootElement;

        written.GetProperty("role").GetString().Should().Be("onBase");
        written.GetProperty("opacity").GetSingle().Should().Be(0.08f);
        written.GetProperty("under").GetProperty("role").GetString().Should().Be("base");
    }

    [Fact]
    public void AColourMadeOfSeveralOrOfNothing_IsRefused()
    {
        var several = () => new ThemeColor(Brand, ColorRole.Base, null, null);
        var nothingWithAnOpacity = () => new ThemeColor(null, null, null, null, 0.5f);

        several.Should().Throw<ArgumentException>();
        nothingWithAnOpacity.Should().Throw<ArgumentException>();
    }
}
