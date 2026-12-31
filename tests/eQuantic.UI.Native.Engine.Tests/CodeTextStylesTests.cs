using System.Runtime.Versioning;
using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A heading and strong text stand out by weight, and emphasised text by its slant (#3085), and the code keeps its columns: a face
/// whose bold is wider than its regular draws them in the regular.
/// </summary>
public class CodeTextStylesTests
{
    private const string Page = "# One\nplain **two** *three*";

    /// <summary>A face whose letters are as wide as their style says.</summary>
    private sealed class Face(Func<TypeStyle, float> advance) : ITextRasterizer, ITextMeasurer
    {
        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            var width = content.Length * advance(style);
            return new TextMeasurement(width, style.LineHeight, style.LineHeight, [new MeasuredLine(width, false, 0, content.Length)]);
        }

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines, float scale, TextAlignment align)
        {
            if (content.Length == 0) return null;
            var width = Math.Max(1, (int)Math.Ceiling(Math.Min(content.Length * advance(style), maxWidth) * scale));
            var height = Math.Max(1, (int)(style.LineHeight * scale));
            return new TextRaster(width, height, new byte[width * height]);
        }
    }

    /// <summary>What the block draws, run by run, in a face whose letters are as wide as <paramref name="advance"/> says.</summary>
    private static List<(string Content, TypeStyle Style)> Runs(Func<TypeStyle, float> advance)
    {
        var face = new Face(advance);
        var host = new PhotonHost(new CodeBlock(Page, "markdown"), PhotonTheme.Instance, TestSettings.Light, 700, 300, face) { TextRasterizer = face };
        host.RenderFrame(new DisplayListBuilder());
        var runs = new List<(string, TypeStyle)>();
        void Walk(LayoutNode node)
        {
            // A line in one style is a text of it, and one of several is laid out run by run.
            if (node.TextRuns is { Count: > 0 } drawn) runs.AddRange(drawn.Select(run => (run.Content.Trim(), run.Style)));
            else if (node.Source is Text text) runs.Add((text.Content.Trim(), text.StyleOverride!.Value));
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.RenderFrame(new DisplayListBuilder()).Root);
        return runs;
    }

    private static TypeStyle StyleOf(List<(string Content, TypeStyle Style)> runs, string content) =>
        runs.First(run => run.Content == content).Style;

    [Fact]
    public void AHeadingAndStrongText_AreBold_AndEmphasisIsSlanted()
    {
        var runs = Runs(_ => 8f);
        var plain = StyleOf(runs, "plain");
        plain.Weight.Should().Be(FontWeight.Regular);
        plain.Italic.Should().BeFalse();
        StyleOf(runs, "# One").Should().Be(plain with { Weight = FontWeight.Bold });
        StyleOf(runs, "**two**").Should().Be(plain with { Weight = FontWeight.Bold });
        StyleOf(runs, "*three*").Should().Be(plain with { Italic = true });
    }

    [Fact]
    public void AFaceWhoseBoldOrWhoseSlantIsWider_DrawsTheRegular()
    {
        var bold = Runs(style => style.Weight == FontWeight.Bold ? 8.1f : 8f);
        StyleOf(bold, "# One").Should().Be(StyleOf(bold, "plain"));
        StyleOf(bold, "*three*").Italic.Should().BeTrue();

        var slanted = Runs(style => style.Italic ? 7.9f : 8f);
        StyleOf(slanted, "*three*").Should().Be(StyleOf(slanted, "plain"));
        StyleOf(slanted, "**two**").Weight.Should().Be(FontWeight.Bold);
    }

    /// <summary>The faces the two desktops draw code in, at the sizes the block has.</summary>
    [MacFact]
    public void TheMacsBoldAndItsSlant_KeepTheColumns() => KeepsTheColumns(new CoreTextService());

    [WindowsFact]
    [SupportedOSPlatform("windows")]
    public void WindowssBoldAndItsSlant_KeepTheColumns()
    {
        using var service = new DirectWriteTextService();
        KeepsTheColumns(service);
    }

    private static void KeepsTheColumns(ITextMeasurer service)
    {
        foreach (var size in new[] { SizeVariant.Small, SizeVariant.Medium, SizeVariant.Large })
        {
            var context = new ComponentContext(PhotonTheme.Instance, measureText: (shown, style) => service.Measure(shown, style, TypeScale.None, float.PositiveInfinity, 1).Width);
            var metrics = CodeBlock.MetricsFor(context, size, showLineNumbers: false, 1);
            var bold = metrics.Style with { Weight = FontWeight.Bold };
            var slanted = metrics.Style with { Italic = true };
            context.MonoAdvance(bold).Should().BeApproximately(metrics.ColumnWidth, metrics.ColumnWidth / 400, $"{size}");
            context.MonoAdvance(slanted).Should().BeApproximately(metrics.ColumnWidth, metrics.ColumnWidth / 400, $"{size}");
        }
    }

    /// <summary>A heading is read on the code's own surface in every theme, and told from the text under it.</summary>
    [Theory]
    [MemberData(nameof(AChangedWordReadsInEveryThemeTests.Themes), MemberType = typeof(AChangedWordReadsInEveryThemeTests))]
    public void AHeading_ReadsOnTheCode(string name)
    {
        var theme = AChangedWordReadsInEveryThemeTests.ThemeNamed(name);
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
            foreach (var level in new[] { ContrastLevel.Standard, ContrastLevel.More })
                AChangedWordReadsInEveryThemeTests.Contrast(theme.Code(CodeTokenKind.Heading).Resolve(mode, level),
                    CodeBlock.SurfaceFor(inverse: false, theme).Resolve(mode, level)).Should().BeGreaterThanOrEqualTo(4.5, $"{mode}, {level}");
    }
}
