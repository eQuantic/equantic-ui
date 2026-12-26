using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// MATERIAL 3'S ICON BUTTONS AND FILTER CHIP, DRAWN ON BOTH TARGETS (#2997): each kind of icon button plain, off and on, at
/// the small and the large size, at rest, pressed and disabled, and a filter chip off and on, at rest and disabled: the
/// web's markup and rules as a text golden and Photon's reference backend as a PNG, with an assertion beside each of the
/// container the token files state (<c>docs/PROVING.md</c>, 8: a golden alone proves nothing of a state).
/// </summary>
public class MaterialIconButtonAndChipGoldenTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;
    private static MaterialColorRoles Roles => M.Value<MaterialColorRoles>();

    private static readonly IconButtonKind[] Kinds =
        [IconButtonKind.Standard, IconButtonKind.Tonal, IconButtonKind.Filled, IconButtonKind.Outline];

    private static readonly (string Name, bool? Toggle)[] Toggles = [("plain", null), ("off", false), ("on", true)];

    private static (string Name, Func<bool, VisualNode> Make)[] IconButtons(SizeVariant size) =>
    [
        .. from kind in Kinds
           from toggle in Toggles
           let name = $"{kind} {toggle.Name}"
           select (name, (Func<bool, VisualNode>)(disabled => new IconButton(new Icon(Icons.Info), name, kind, size,
               selectedIcon: toggle.Toggle is null ? null : new Icon(Icons.Check))
           { Selected = toggle.Toggle == true, Disabled = disabled })),
    ];

    private static readonly (string Name, Func<bool, VisualNode> Make)[] Chips =
    [
        ("Off", disabled => new Chip("Off", onPressed: () => { }) { Disabled = disabled }),
        ("On", disabled => new Chip("On", selected: true, onPressed: () => { }) { Disabled = disabled }),
    ];

    /// <summary>The container each row is filled with at rest, or null for none.</summary>
    private static ColorToken? Container(string kind, string toggle) => (kind, toggle) switch
    {
        ("Tonal", "on") => M.Colors(Variant.Secondary).Base,
        ("Tonal", _) => M.Colors(Variant.Secondary).Subtle,
        ("Filled", "off") => Roles.SurfaceContainer,
        ("Filled", _) => M.Colors(Variant.Primary).Base,
        ("Outline", "on") => Roles.InverseSurface,
        _ => null,
    };

    private static Color Light(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static bool Near(Color a, Color b) =>
        Math.Abs(a.R - b.R) <= 2 && Math.Abs(a.G - b.G) <= 2 && Math.Abs(a.B - b.B) <= 2;

    [Theory]
    [InlineData(SizeVariant.Small, ButtonLook.Rest, 584)]
    [InlineData(SizeVariant.Small, ButtonLook.Pressed, 584)]
    [InlineData(SizeVariant.Small, ButtonLook.Disabled, 584)]
    [InlineData(SizeVariant.Large, ButtonLook.Rest, 1256)]
    [InlineData(SizeVariant.Large, ButtonLook.Pressed, 1256)]
    [InlineData(SizeVariant.Large, ButtonLook.Disabled, 1256)]
    public void IconButtons_AreDrawnFromTheTokenFiles(SizeVariant size, ButtonLook look, float height)
    {
        var rows = IconButtons(size);
        var sheet = new ButtonSheet(M, rows, look, width: 160, height: height);
        var name = $"material-icon-buttons-{size.ToString().ToLowerInvariant()}-{look.ToString().ToLowerInvariant()}";
        var drawn = sheet.Photon();
        GoldenImage.Match(drawn.Width, drawn.Height, drawn.Pixels, name);
        GoldenImage.MatchText(sheet.Web(), name + "-web");

        var side = size == SizeVariant.Small ? 40 : 96;
        var failures = new List<string>();
        for (var i = 0; i < rows.Length; i++)
        {
            var parts = rows[i].Name.Split(' ');
            var bounds = drawn.Buttons[i];
            if (bounds.Width != side || bounds.Height != side) failures.Add($"{rows[i].Name}: {bounds.Width}x{bounds.Height}");
            var container = Container(parts[0], parts[1]);
            if (look != ButtonLook.Rest || container is null) continue;
            if (!Near(drawn.Inside(i), Light(container.Value)))
                failures.Add($"{rows[i].Name}: the container is {drawn.Inside(i)}, the token files make it {Light(container.Value)}");
        }
        failures.Should().BeEmpty($"{size} {look}");

        // A pressed button's shape: CornerSmall (8) at the small size, CornerLarge (16) at the large one, where a resting one
        // is a circle. Read on the filled button, three pixels in from its corner along the diagonal.
        if (look == ButtonLook.Disabled) return;
        var filled = drawn.Buttons[6];
        var inset = size == SizeVariant.Small ? 4 : 8;
        var colors = M.Colors(Variant.Primary);
        // While pressed the container has the ink's state layer over it.
        var drawnAs = look == ButtonLook.Pressed ? colors.OnBase.WithOpacity(0.1f).Over(colors.Base) : colors.Base;
        Near(drawn.At((int)filled.X + inset, (int)filled.Y + inset), Light(drawnAs)).Should()
            .Be(look == ButtonLook.Pressed, $"{look}: that point is inside the container only while its corners are square");
    }

    [Theory]
    [InlineData(ButtonLook.Rest)]
    [InlineData(ButtonLook.Disabled)]
    public void FilterChips_AreDrawnFromTheTokenFiles(ButtonLook look)
    {
        var sheet = new ButtonSheet(M, Chips, look, width: 160, height: 100);
        var name = $"material-filter-chips-{look.ToString().ToLowerInvariant()}";
        var drawn = sheet.Photon();
        GoldenImage.Match(drawn.Width, drawn.Height, drawn.Pixels, name);
        GoldenImage.MatchText(sheet.Web(), name + "-web");

        drawn.Buttons.Should().OnlyContain(bounds => bounds.Height == 32);
        var selected = look == ButtonLook.Disabled
            ? Roles.OnSurface.WithOpacity(0.12f).Resolve(ThemeMode.Light, ContrastLevel.Standard)
            : Light(M.Colors(Variant.Secondary).Subtle);
        var alpha = selected.A / 255f;
        byte Over(byte layer, byte page) => (byte)MathF.Round(layer * alpha + page * (1 - alpha));
        var page = drawn.Page;
        Near(drawn.Inside(1), Color.FromRgb(Over(selected.R, page.R), Over(selected.G, page.G), Over(selected.B, page.B)))
            .Should().BeTrue($"the selected chip is {drawn.Inside(1)}");
        Near(drawn.Inside(0), page).Should().BeTrue("an unselected filter chip has no container");
    }
}
