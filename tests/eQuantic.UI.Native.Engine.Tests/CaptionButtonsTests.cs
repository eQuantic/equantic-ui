using System.Runtime.Versioning;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The caption buttons a unified Windows window draws itself stand where they answer, at any scale of the screen (#3262).
/// At 150% they were drawn a third of the window away from their place, and the machines that ran the tests are at 100%,
/// where a dp is a pixel.
/// </summary>
[SupportedOSPlatform("windows")]
public class CaptionButtonsTests
{
    private const int WidthDp = 300;
    private const int HeightDp = 60;
    private static readonly Color Ink = Color.FromRgb(0x10, 0x10, 0x10);

    private static byte[] Drawn(float scale, nint hovered)
    {
        var (width, height) = ((int)(WidthDp * scale), (int)(HeightDp * scale));
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        CaptionButtons.Draw(builder, width, scale, Ink, hovered, zoomed: false);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(width, height);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    /// <summary>A lit button paints every pixel it answers at and none beside: the wash, or its own glyph over it.</summary>
    [WindowsTheory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void EachButton_LightsThePixelsItAnswersAt_AndNoOther(float scale)
    {
        var (width, height) = ((int)(WidthDp * scale), (int)(HeightDp * scale));
        foreach (var code in new[] { HTMINBUTTON, HTMAXBUTTON, HTCLOSE })
        {
            var rest = Drawn(scale, hovered: 0);
            var lit = Drawn(scale, code);
            var answered = 0;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var at = (y * width + x) * 4;
                var changed = !lit.AsSpan(at, 4).SequenceEqual(rest.AsSpan(at, 4));
                var answers = CaptionButtons.At(x, y, width, scale) == code;
                if (answers) answered++;
                // The glyph of a button that is not close keeps the ink it had, over the wash.
                var glyph = rest[at] < 0xFF;
                if (!glyph) changed.Should().Be(answers, $"button {code} at {x},{y} of a screen at {scale}");
            }
            answered.Should().Be((int)(WindowInsets.CaptionButtonWidth * scale) * (int)(WindowInsets.TitleBarHeight * scale));
        }
    }

    /// <summary>At rest a button shows its glyph at its centre's height, inside its own width.</summary>
    [WindowsTheory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void EachGlyph_IsInsideItsButton(float scale)
    {
        var width = (int)(WidthDp * scale);
        var rest = Drawn(scale, hovered: 0);

        var inked = Enumerable.Range(0, rest.Length / 4).Where(pixel => rest[pixel * 4] < 0x80)
            .Select(pixel => CaptionButtons.At(pixel % width, pixel / width, width, scale)).Distinct();

        inked.Should().BeEquivalentTo([HTMINBUTTON, HTMAXBUTTON, HTCLOSE], "every glyph is drawn, and none outside a button");
    }
}
