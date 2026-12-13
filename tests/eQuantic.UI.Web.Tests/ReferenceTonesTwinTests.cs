using System.Globalization;
using System.Runtime.CompilerServices;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The tones a formula's references are drawn in are derived in the browser too (#989, 7d): a theme built there, a
/// <c>Theme</c> section's, carries no list the server resolved, and Photon derives the tones for the same theme, so the
/// two must derive the same ones. C# is the oracle: this writes what <see cref="ReferenceTones.Derive"/> answers, for the
/// series of every theme the SDK ships over the surface of its sheet and for a sweep of hues over surfaces on either side
/// of the luminance the walk turns at, to a fixture the runtime's twin replays through its own arithmetic
/// (<c>reference-tones.spec.ts</c>), the 8-bit colour of every leg equal. Regenerate the fixture with
/// <c>EQ_UPDATE_REFERENCE_TONES_FIXTURE=1</c>.
/// </summary>
[Collection(ReferenceTonesTests.Cache)]
public class ReferenceTonesTwinTests
{
    private static Color Rgb(uint hex) => Color.FromRgb((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);

    private static string Hex(Color color) => $"#{color.R:x2}{color.G:x2}{color.B:x2}{color.A:x2}";

    /// <summary>A token as its four legs, <c>light dark more-light more-dark</c>, each as <c>#rrggbbaa</c>.</summary>
    private static string Written(ColorToken token) =>
        string.Join(' ', Hex(token.Light), Hex(token.Dark), Hex(token.MoreLight), Hex(token.MoreDark));

    private sealed record Case(string Name, string[] Hues, string Surface, string[] Tones);

    private static Case Derived(string name, IReadOnlyList<ColorToken> hues, ColorToken surface) =>
        new(name, [.. hues.Select(Written)], Written(surface), [.. ReferenceTones.Derive(hues, surface).Select(Written)]);

    private static Case OfTheme(string name, IAppTheme theme) =>
        Derived(name, theme.Data.Series, theme.Sheet?.CellBackground ?? theme.Surface);

    /// <summary>The hues of a sweep: a fixed generator, so the fixture is the same on every host. A seventh carries an
    /// alpha, a seventh of the rest a distinct More pair, and the first are the corners of the cube and the greys, where
    /// chroma is nothing or the largest the gamut holds.</summary>
    private static List<ColorToken> Sweep()
    {
        var hues = new List<ColorToken>();
        foreach (var hex in new uint[] { 0x000000, 0xFFFFFF, 0xFF0000, 0x00FF00, 0x0000FF, 0xFFFF00, 0x00FFFF, 0xFF00FF,
                     0x808080, 0x767676, 0x757575, 0x202020 })
            hues.Add(new ColorToken(Rgb(hex)));
        var state = 2210u;
        uint Next()
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return state >> 8;
        }

        Color Pick(int index)
        {
            var color = Rgb(Next() & 0xFFFFFF);
            return index % 7 == 6 ? color with { A = 128 } : color;
        }

        for (var i = 0; i < 90; i++)
        {
            var token = new ColorToken(Pick(i), Pick(i + 1));
            hues.Add(i % 7 == 3 ? token.WithMore(Pick(i + 2), Pick(i + 3)) : token);
        }
        return hues;
    }

    private static List<Case> Cases()
    {
        var cases = new List<Case>
        {
            OfTheme("Photon", PhotonTheme.Instance),
            OfTheme("Material", MaterialTheme.Instance),
            OfTheme("Material #6750A4", MaterialTheme.FromSeed(Rgb(0x6750A4))),
            OfTheme("Material #0050A0", MaterialTheme.FromSeed(Rgb(0x0050A0))),
        };
        var sweep = Sweep();
        // Both sides of the luminance the walk turns at (0.18: #757575 is under it, #767676 over), the cell's own white
        // and dark, and a surface whose legs fall on different sides.
        foreach (var (name, surface) in new[]
        {
            ("white over #14181E", new ColorToken(Rgb(0xFFFFFF), Rgb(0x14181E))),
            ("#757575 and #767676", new ColorToken(Rgb(0x757575), Rgb(0x767676))),
            ("#767676 and #757575, More #FFFFFF and #000000",
                new ColorToken(Rgb(0x767676), Rgb(0x757575)).WithMore(Rgb(0xFFFFFF), Rgb(0x000000))),
            ("a cream and a navy", new ColorToken(Rgb(0xF4ECD8), Rgb(0x0B1E3F))),
        })
            cases.Add(Derived($"sweep over {name}", sweep, surface));
        return cases;
    }

    [Fact]
    public void TheFixture_IsWhatTheDerivationAnswers()
    {
        var cases = Cases().Select(c => new { name = c.Name, hues = c.Hues, surface = c.Surface, tones = c.Tones });
        var text = FixtureJson.Write(new { cases }, FixtureJson.Readable);

        var path = FixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_REFERENCE_TONES_FIXTURE") == "1")
        {
            File.WriteAllText(path, text);
            return;
        }
        File.Exists(path).Should().BeTrue("the fixture is written with EQ_UPDATE_REFERENCE_TONES_FIXTURE=1 and committed");
        File.ReadAllText(path, System.Text.Encoding.UTF8).Replace("\r\n", "\n").Should().Be(text,
            "the browser's derivation replays this fixture: regenerate it with EQ_UPDATE_REFERENCE_TONES_FIXTURE=1 when the "
            + "derivation changes, and the twin in reference-tones.ts with it");
    }

    /// <summary>The fixture holds the cases it is for: hues the walk moves and hues that already read, so a twin that
    /// walked nothing, or walked everything, is caught on the sweep.</summary>
    [Fact]
    public void TheSweep_HoldsHuesTheWalkMoves_AndHuesItKeeps()
    {
        var surface = new ColorToken(Rgb(0xFFFFFF), Rgb(0x14181E));
        var sweep = Sweep();
        var tones = ReferenceTones.Derive(sweep, surface);

        tones.Zip(sweep).Count(pair => pair.First.Light != pair.Second.Light).Should().BeGreaterThan(20, "hues that moved");
        tones.Zip(sweep).Count(pair => pair.First.Light == pair.Second.Light).Should().BeGreaterThan(5, "hues that already read");
    }

    private static string FixturePath([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared",
            "reference-tones.fixture.json");
}
