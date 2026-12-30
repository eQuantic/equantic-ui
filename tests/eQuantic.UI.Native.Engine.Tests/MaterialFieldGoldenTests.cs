using eQuantic.UI.Material;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;
using FieldCell = eQuantic.UI.Native.Engine.Tests.AFieldDrawsMaterialsLookTests.Cell;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// MATERIAL'S TWO TEXT FIELDS ON ONE SHEET, ON BOTH TARGETS (#815): the filled field and the outlined one side by side in
/// seven states, Photon's reference backend as a PNG and the web's markup and rules as text, with a pixel asserted on the
/// indicator or the outline, on the container and on the label in every cell (<c>docs/PROVING.md</c>, 8: a golden alone
/// proves nothing of a state).
/// </summary>
public class MaterialFieldGoldenTests
{
    private const int Width = 584;
    private const int RowStep = 72;

    private static readonly IAppTheme M = MaterialTheme.Instance;

    private static MaterialColorRoles Roles => M.Value<MaterialColorRoles>();

    private static readonly FieldCell[] States =
        [FieldCell.Rest, FieldCell.Hovered, FieldCell.Focused, FieldCell.Populated, FieldCell.Error, FieldCell.ErrorFocused, FieldCell.Disabled];

    private static int Height => 16 + States.Length * RowStep;

    private static VisualNode Page()
    {
        var column = new Column(gap: 16) { Padding = new EdgeInsets(8, 16, 8, 0), Width = SizeValue.Fill };
        foreach (var state in States)
        {
            var row = new Row(gap: 8) { Cross = CrossAlign.Start };
            foreach (var outlined in new[] { false, true })
                row.Add(new Box(new BoxStyle { Width = 280, Height = 56 }, AFieldDrawsMaterialsLookTests.Field(state, outlined)));
            column.Add(row);
        }
        return column;
    }

    private static Color Light(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static Color Over(Color layer, Color under)
    {
        var alpha = layer.A / 255f;
        byte Mix(byte top, byte bottom) => (byte)MathF.Round(top * alpha + bottom * (1 - alpha));
        return Color.FromRgb(Mix(layer.R, under.R), Mix(layer.G, under.G), Mix(layer.B, under.B));
    }

    private static bool Near(Color a, Color b, int by = 2) =>
        Math.Abs(a.R - b.R) <= by && Math.Abs(a.G - b.G) <= by && Math.Abs(a.B - b.B) <= by;

    [Fact]
    public void FilledAndOutlined_InSevenStates_AreDrawnFromTheTokenFiles()
    {
        using var web = new ComponentTester(M, width: Width);
        web.Pump(Page());
        GoldenImage.MatchText(web.Html.Replace("><", ">\n<", StringComparison.Ordinal) + "\n" +
            web.Css.Replace("}", "}\n", StringComparison.Ordinal), "material-fields-web");

        using var photon = new PhotonTester(M, width: Width, height: Height, mode: ThemeMode.Light);
        photon.Pump(Page());
        var pixels = photon.ReadPixelsSrgb();
        GoldenImage.Match(Width, Height, pixels, "material-fields");

        Color At(int x, int y)
        {
            var i = (y * Width + x) * 4;
            return Color.FromRgb(pixels[i], pixels[i + 1], pixels[i + 2]);
        }

        var page = At(2, 2);
        var failures = new List<string>();
        for (var row = 0; row < States.Length; row++)
        {
            var state = States[row];
            var top = 16 + row * RowStep;
            var disabled = state == FieldCell.Disabled;

            // The filled field: its container, its indicator on the container's last row and its label.
            var fill = Over(Light(disabled ? Roles.OnSurface.WithOpacity(0.04f) : Roles.SurfaceContainerHighest), page);
            if (!Near(At(8 + 250, top + 20), fill)) failures.Add($"filled {state}: the container is {At(8 + 250, top + 20)}, not {fill}");
            var indicator = state switch
            {
                FieldCell.Hovered => Roles.OnSurface,
                FieldCell.Focused => Roles.Primary,
                FieldCell.Error or FieldCell.ErrorFocused => Roles.Error,
                FieldCell.Disabled => Roles.OnSurface.WithOpacity(0.38f),
                _ => Roles.OnSurfaceVariant,
            };
            var line = Over(Light(indicator), fill);
            if (!Near(At(8 + 140, top + 55), line)) failures.Add($"filled {state}: the indicator is {At(8 + 140, top + 55)}, not {line}");
            var thick = state is FieldCell.Focused or FieldCell.ErrorFocused;
            if (Near(At(8 + 140, top + 54), line) != thick) failures.Add($"filled {state}: the indicator is not {(thick ? 2 : 1)} thick");

            // The outlined field: nothing in it, its outline on its last row and its label.
            var inside = At(296 + 250, top + 20);
            if (!Near(inside, page)) failures.Add($"outlined {state}: the container is {inside}, not the page");
            var outline = state switch
            {
                FieldCell.Hovered => Roles.OnSurface,
                FieldCell.Focused => Roles.Primary,
                FieldCell.Error or FieldCell.ErrorFocused => Roles.Error,
                FieldCell.Disabled => Roles.OnSurface.WithOpacity(0.12f),
                _ => Roles.Outline,
            };
            var stroke = Over(Light(outline), page);
            if (!Near(At(296 + 140, top + 55), stroke)) failures.Add($"outlined {state}: the outline is {At(296 + 140, top + 55)}, not {stroke}");
            if (Near(At(296 + 140, top + 53), stroke) != thick) failures.Add($"outlined {state}: the outline is not {(thick ? 3 : 1)} thick");

            // The label's ink somewhere in its line, raised where the state raises it: headless, a run is a block of its
            // ink at 0.3 of its own strength.
            var raised = state is FieldCell.Focused or FieldCell.Populated or FieldCell.ErrorFocused;
            var label = state switch
            {
                FieldCell.Focused => Roles.Primary,
                FieldCell.Error or FieldCell.ErrorFocused => Roles.Error,
                FieldCell.Disabled => Roles.OnSurface.WithOpacity(0.38f),
                _ => Roles.OnSurfaceVariant,
            };
            var outlinedLabel = state == FieldCell.Hovered ? Roles.OnSurface : label;
            bool Inked(int left, int from, int lines, Color ink) => Enumerable.Range(from, lines)
                .Any(y => Enumerable.Range(left, 40).Any(x => Near(At(x, y), ink, 3)));
            Color Drawn(ColorToken token, Color under) => Over(Light(token).WithOpacity(0.30f), under);
            var filledTop = raised ? top + 8 : top + 16;
            if (!Inked(8 + 16, filledTop, raised ? 16 : 24, Drawn(label, fill))) failures.Add($"filled {state}: no label");
            var outlinedTop = raised ? top - 8 : top + 16;
            if (!Inked(296 + 16, outlinedTop, raised ? 16 : 24, Drawn(outlinedLabel, page))) failures.Add($"outlined {state}: no label");
        }
        failures.Should().BeEmpty();
    }
}
