using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHERE A FIELD'S LABEL SITS (#815): above its container, or inside it, at its middle while the field is empty and under
/// its top padding once it holds text, or cut out, at its middle while empty and on its top edge once it holds text. Read
/// from the frame: the label's glyphs under their transforms against the container's fill, at the standard text size and at
/// one and a half.
/// </summary>
public class TheFieldsLabelSitsWhereItIsPlacedTests
{
    private static readonly ColorToken LabelInk = new(Color.FromRgb(0x12, 0x34, 0x56));
    private static readonly ColorToken Fill = new(Color.FromRgb(0x65, 0x43, 0x21));

    private static InputTheme Placed(LabelPlacement placement) => new()
    {
        LabelPlacement = placement,
        Rest = new FieldParts
        {
            Container = new PartStyle { Background = Fill, Padding = EdgeInsets.Symmetric(16, 8) },
            Label = new PartStyle
            {
                Foreground = LabelInk,
                Role = TypeRole.BodyL,
                Populated = new PartDiff { Role = TypeRole.Caption },
            },
        },
    };

    private static (Rect Container, Rect Label) Drawn(LabelPlacement placement, string value, float factor, int lines = 1)
    {
        var field = new TextInput(value, _ => { }, title: "Name", lines: lines, style: Placed(placement));
        var builder = new DisplayListBuilder();
        var settings = TestSettings.Light with { TypeScale = TypeScale.Proportional(factor) };
        new PhotonHost(field, PhotonTheme.Instance, settings, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        }.RenderFrame(builder);
        var commands = builder.Build().Commands.ToArray();

        var fill = Fill.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var ink = LabelInk.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var container = commands.First(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == fill);
        var glyphs = commands.Where(c => c.Glyphs && c.Paint.Color == ink)
            .Select(c => c.Transform.TransformBounds(c.Shape.Rect)).ToArray();
        glyphs.Should().NotBeEmpty("the label is drawn");
        var top = glyphs.Min(r => r.Y);
        var bottom = glyphs.Max(r => r.Y + r.Height);
        var left = glyphs.Min(r => r.X);
        var right = glyphs.Max(r => r.X + r.Width);
        return (container.Transform.TransformBounds(container.Shape.Rect), new Rect(left, top, right - left, bottom - top));
    }

    private static float Middle(Rect rect) => rect.Y + rect.Height / 2;

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    public void Above_TheLabelStandsOverTheContainer(float factor)
    {
        foreach (var value in new[] { "", "Ada" })
        {
            var (container, label) = Drawn(LabelPlacement.Above, value, factor);
            (label.Y + label.Height).Should().BeLessThanOrEqualTo(container.Y + 0.5f);
        }
    }

    [Theory]
    [InlineData(LabelPlacement.Inside, 1f)]
    [InlineData(LabelPlacement.Inside, 1.5f)]
    [InlineData(LabelPlacement.Cutout, 1f)]
    [InlineData(LabelPlacement.Cutout, 1.5f)]
    public void AtRest_TheLabelSitsAtTheContainersMiddle(LabelPlacement placement, float factor)
    {
        var (container, label) = Drawn(placement, "", factor);

        Middle(label).Should().BeApproximately(Middle(container), 1.5f * factor);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    public void Inside_WithText_TheLabelSitsUnderTheTopPadding(float factor)
    {
        var (container, label) = Drawn(LabelPlacement.Inside, "Ada", factor);

        label.Y.Should().BeInRange(container.Y + 8 - 1, container.Y + 8 + 4 * factor);
        Middle(label).Should().BeLessThan(Middle(container) - 4);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    public void CutOut_WithText_TheLabelSitsOnTheTopEdge(float factor)
    {
        var (container, label) = Drawn(LabelPlacement.Cutout, "Ada", factor);

        Middle(label).Should().BeApproximately(container.Y, 2f * factor);
    }

    /// <summary>Several lines rest the label on their first line, as Compose's two fields place it
    /// (<c>TextFieldImpl.kt</c>): cut out at the top padding, inside at the top padding and half a raised line.</summary>
    [Theory]
    [InlineData(LabelPlacement.Inside, 1f)]
    [InlineData(LabelPlacement.Inside, 1.5f)]
    [InlineData(LabelPlacement.Cutout, 1f)]
    [InlineData(LabelPlacement.Cutout, 1.5f)]
    public void AtRest_SeveralLines_TheLabelSitsOnTheFirst(LabelPlacement placement, float factor)
    {
        var (container, label) = Drawn(placement, "", factor, lines: 4);

        var top = container.Y + 8 + (placement == LabelPlacement.Inside ? 8 * factor : 0);
        label.Y.Should().BeInRange(top - 1, top + 4 * factor);
    }
}
