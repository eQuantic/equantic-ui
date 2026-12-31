using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The text of a word a diff marks as changed is drawn in the theme's primary text colour, which reads on the word's
/// wash in every theme, light and dark, at either contrast (#2435). The syntax colours are chosen for the code's own
/// surface: on the dashboard's <c>/diff</c> a type name drew at 3.63:1 on an inserted word (axe's <c>color-contrast</c>),
/// and no value of the wash's opacity above 0.02 lifted every token to 4.5:1. Inside a changed word the change is what
/// there is to read.
/// </summary>
public class AChangedWordReadsInEveryThemeTests
{
    /// <summary>WCAG 2's floor for text of this size.</summary>
    internal const double TextFloor = 4.5;

    public static TheoryData<string> Themes() => ["Photon", "Material", "Material from a red seed",
        "Material from a green seed", "Material from a violet seed"];

    internal static IAppTheme ThemeNamed(string name) => name switch
    {
        "Photon" => PhotonTheme.Instance,
        "Material" => MaterialTheme.Instance,
        "Material from a red seed" => MaterialTheme.FromSeed(Color.FromRgb(0xB0, 0x20, 0x20)),
        "Material from a green seed" => MaterialTheme.FromSeed(Color.FromRgb(0x20, 0x80, 0x30)),
        _ => MaterialTheme.FromSeed(Color.FromRgb(0x6A, 0x3D, 0xC8)),
    };

    private static double Linear(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static double Luminance(Color c) => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);

    internal static double Contrast(Color a, Color b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary><paramref name="top"/> at <paramref name="alpha"/> painted over <paramref name="ground"/>.</summary>
    internal static Color Over(Color top, float alpha, Color ground)
    {
        static byte Mix(byte t, byte g, float a) => (byte)Math.Round(t * a + g * (1 - a));
        return Color.FromRgb(Mix(top.R, ground.R, alpha), Mix(top.G, ground.G, alpha), Mix(top.B, ground.B, alpha));
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void TheWordsInk_ReadsOnItsWash_InEveryMode_AtEitherContrast(string name)
    {
        var theme = ThemeNamed(name);
        var failing = new List<string>();
        foreach (var (side, variant) in new[] { ("added", Variant.Success), ("removed", Variant.Destructive) })
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
        foreach (var level in new[] { ContrastLevel.Standard, ContrastLevel.More })
        {
            var colors = theme.Colors(variant);
            var line = colors.Subtle.Resolve(mode, level);
            var word = Over(colors.Base.Resolve(mode, level), CodeDiff.WordAlpha, line);
            var ratio = Contrast(theme.TextPrimary.Resolve(mode, level), word);
            if (ratio < TextFloor) failing.Add($"{side}, {mode}, {level}: {ratio:0.00}:1");
        }
        failing.Should().BeEmpty($"the primary text reads on a changed word's wash in {name}");
    }

    [Fact]
    public void AChangedWord_IsDrawnInThePrimaryText_AndTheRestOfTheLineInItsSyntaxColours()
    {
        IAppTheme theme = PhotonTheme.Instance;
        // Digits the gutter does not show: a one-line diff numbers its line 1 on both sides.
        var host = new PhotonHost(new CodeDiff("var total = 7;", "var total = 9;", "csharp"), theme, TestSettings.Light, 900, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(new DisplayListBuilder());
        var frame = host.RenderFrame(new DisplayListBuilder());

        // A line of code is one text, a word a run of it with the space after it, in the text's colour where it states none.
        var runs = new List<TextRun>();
        void Walk(Framework.LayoutNode node)
        {
            if (node.Source is Text text)
                runs.AddRange((text.Spans ?? [new TextRun(text.Content)]).Select(run => run with { Color = run.Color ?? text.Color }));
            foreach (var child in node.Children) Walk(child);
        }
        Walk(frame.Root);

        runs.Where(run => run.Content == "9").Should().ContainSingle()
            .Which.Color.Should().Be(theme.TextPrimary, "the word that changed is drawn in the primary text");
        runs.Where(run => run.Content == "7").Should().ContainSingle()
            .Which.Color.Should().Be(theme.TextPrimary, "and so is the word it replaced");
        // C#'s highlighter reads `var` as a type word (CSharpLanguage's TypeWords), a colour the primary text is not.
        runs.Where(run => run.Content.TrimEnd() == "var").Should().HaveCount(2)
            .And.OnlyContain(run => run.Color == theme.Code(CodeTokenKind.Type),
                "outside the changed words the code keeps its syntax colours");
    }
}
