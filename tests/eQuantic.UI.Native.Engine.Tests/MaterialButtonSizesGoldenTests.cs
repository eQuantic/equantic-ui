using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// MATERIAL 3'S BUTTON AT ITS FIVE SIZES, DRAWN ON BOTH TARGETS (#2570, task 8.2): the filled and the outlined button at
/// rest and pressed, and the square style at rest, the web's markup and rules as a text golden and Photon's reference
/// backend as a PNG, and beside each an assertion of the size's tokens (Compose Material 3 at 41.1.19): the height, the
/// outline's width and the corners. A golden alone proves nothing of a size (<c>docs/PROVING.md</c>, 8).
/// </summary>
public class MaterialButtonSizesGoldenTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    /// <summary>A size's tokens: the container's height, the outlined button's outline, the pressed corner and the square
    /// style's corner.</summary>
    private sealed record Token(SizeVariant Size, float Height, float Outline, float Pressed, float Square);

    private static readonly Token[] Tokens =
    [
        new(SizeVariant.XSmall, 32, 1, 8, 12),
        new(SizeVariant.Small, 40, 1, 8, 12),
        new(SizeVariant.Medium, 56, 1, 12, 16),
        new(SizeVariant.Large, 96, 2, 16, 28),
        new(SizeVariant.XLarge, 136, 3, 16, 28),
    ];

    private static readonly (string Name, Func<bool, VisualNode> Make)[] FilledAndOutlined =
    [
        .. Tokens.Select(token => Kind("Filled", token.Size, Variant.Primary)),
        .. Tokens.Select(token => Kind("Outlined", token.Size, Variant.Outline)),
    ];

    private static readonly (string Name, Func<bool, VisualNode> Make)[] Square =
        [.. Tokens.Select(token => Kind("Square", token.Size, Variant.Primary, MaterialButtons.Square))];

    private static (string, Func<bool, VisualNode>) Kind(string kind, SizeVariant size, Variant variant, ButtonTheme? style = null)
    {
        var name = $"{kind} {size}";
        return (name, disabled => new Button(name, variant, size, style: style) { Disabled = disabled });
    }

    /// <summary>A canvas the buttons of five sizes fit, one under the other: their heights, the gaps and the edge.</summary>
    private static float Canvas(int columns) => columns * Tokens.Sum(token => token.Height) + 8 * (columns * Tokens.Length + 1);

    private static ButtonSheet Sheet((string, Func<bool, VisualNode>)[] kinds, ButtonLook look) =>
        new(M, kinds, look, width: 520, height: Canvas(kinds.Length / Tokens.Length));

    [Theory]
    [InlineData(ButtonLook.Rest)]
    [InlineData(ButtonLook.Pressed)]
    public void TheFilledAndTheOutlinedButton_AreDrawnAtEachSize(ButtonLook look)
    {
        var sheet = Sheet(FilledAndOutlined, look);
        var photon = sheet.Photon();
        var name = $"material-button-sizes-{look.ToString().ToLowerInvariant()}";
        GoldenImage.Match(photon.Width, photon.Height, photon.Pixels, name);
        GoldenImage.MatchText(sheet.Web(), name + "-web");

        for (var i = 0; i < FilledAndOutlined.Length; i++)
        {
            var token = Tokens[i % Tokens.Length];
            var css = sheet.WebCss(i);
            var what = $"{FilledAndOutlined[i].Name}, {look}";

            photon.Buttons[i].Height.Should().Be(token.Height, what);
            css.Should().Contain($"{{height:{token.Height}px}}", what);
            css.Should().Contain($"{{border-radius:{token.Pressed}px}}", $"{what}: the pressed corner is written");
            if (look == ButtonLook.Rest)
                css.Should().Contain($"{{border-radius:{token.Height / 2}px}}", $"{what}: the pill, held to half the height");
            if (i >= Tokens.Length)
                css.Should().Contain($"{{outline:{token.Outline}px solid", what)
                    .And.Contain($"{{outline-offset:-{token.Outline}px}}", $"{what}: the outline lies over the button and takes no room");
        }

        // Photon's corner, read on the filled buttons: a point on the diagonal midway between where an arc of the pressed
        // corner crosses it and where the pill's, of half the height, does.
        for (var i = 0; i < Tokens.Length; i++)
        {
            var button = photon.Buttons[i];
            var inset = (int)(0.29f * (Tokens[i].Pressed + Tokens[i].Height / 2) / 2);
            var corner = photon.At((int)button.X + inset, (int)button.Y + inset);
            corner.Equals(photon.Page).Should().Be(look == ButtonLook.Rest,
                $"{FilledAndOutlined[i].Name}, {look}: that point is the page's only outside the pill's corner");
        }
    }

    [Fact]
    public void TheSquareStyle_HasEachSizesCorner()
    {
        var sheet = Sheet(Square, ButtonLook.Rest);
        var photon = sheet.Photon();
        GoldenImage.Match(photon.Width, photon.Height, photon.Pixels, "material-button-sizes-square");
        GoldenImage.MatchText(sheet.Web(), "material-button-sizes-square-web");

        for (var i = 0; i < Square.Length; i++)
        {
            var token = Tokens[i];
            photon.Buttons[i].Height.Should().Be(token.Height, Square[i].Name);
            sheet.WebCss(i).Should().Contain($"{{border-radius:{token.Square}px}}", Square[i].Name);
        }
    }
}
