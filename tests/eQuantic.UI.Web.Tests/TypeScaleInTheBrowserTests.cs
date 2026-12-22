using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The browser sets type at the size <see cref="TypeStyle.ScaledSize(TypeScale)"/> answers (#343). Chrome, headless, is started
/// with its own default font size set in its preferences (the browser's setting: never the page's root, and never
/// <c>--eq-rem</c>), loads the theme's stylesheet beside one element of every role, and reports each one's computed
/// <c>font-size</c> and <c>line-height</c>. Each is held to the C# answer at the factor the root's size makes, within a
/// hundredth of a pixel: the oracle is the browser itself, and the .NET side is what Photon sets type by.
/// <para>
/// Chrome's preference is a whole number of pixels, so the three text sizes are 16px, 21px (a factor of 1.3125) and 50px
/// (3.125, past every ceiling of the shipped themes): not the 20.8px and 49.88px the plan named, which a whole-pixel
/// setting cannot state.
/// </para>
/// </summary>
public class TypeScaleInTheBrowserTests
{
    private static readonly string[] Browsers =
    [
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/google-chrome", "/usr/bin/chromium",
        "/usr/bin/chromium-browser", @"C:\Program Files\Google\Chrome\Application\chrome.exe",
    ];

    /// <summary>Apple's Body, Large Title and Caption 2 by stops on three roles of Photon's theme.</summary>
    private static IAppTheme AppleTheme()
    {
        var factors = new[] { 14f / 17, 15f / 17, 16f / 17, 1f, 19f / 17, 21f / 17, 23f / 17, 28f / 17, 33f / 17, 40f / 17, 47f / 17, 53f / 17 };
        TypeStyle Table(float size, float line, float[] sizes, float[] lines) => new(size, line, FontWeight.Regular, 0,
            TypeScaling.Stops(factors.Select((factor, i) => new TypeStop(factor, sizes[i], lines[i])).ToArray()));
        var body = Table(17, 22, [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53], [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62]);
        var large = Table(34, 41, [31, 32, 33, 34, 36, 38, 40, 44, 48, 52, 56, 60], [38, 39, 40, 41, 43, 46, 48, 52, 57, 61, 66, 70]);
        var caption = Table(11, 13, [11, 11, 11, 11, 13, 15, 17, 20, 24, 29, 34, 40], [13, 13, 13, 13, 18, 20, 22, 25, 30, 35, 41, 48]);
        return new NamedFaceTests.RoleTheme(
            new NamedFaceTests.RoleTheme(new NamedFaceTests.RoleTheme(PhotonTheme.Instance, TypeRole.Display, large), TypeRole.BodyL, body),
            TypeRole.Caption, caption);
    }

    public static TheoryData<string, int> Cases()
    {
        var data = new TheoryData<string, int>();
        foreach (var theme in new[] { "Photon", "Material", "Apple" })
            foreach (var size in new[] { 16, 21, 50 }) data.Add(theme, size);
        return data;
    }

    private static IAppTheme Theme(string name) => name switch
    {
        "Photon" => PhotonTheme.Instance,
        "Material" => MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4)),
        _ => AppleTheme(),
    };

    [SkippableTheory]
    [MemberData(nameof(Cases))]
    public void EveryRole_IsSetAtTheSizeTheScalingAnswers(string themeName, int browserFontSize)
    {
        var chrome = Browsers.FirstOrDefault(File.Exists);
        Skip.If(chrome is null, "No Chrome on this host.");

        var theme = Theme(themeName);
        var roles = Enum.GetValues<TypeRole>();
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(theme) + "</style><body>"
            + string.Concat(roles.Select(role => $"<span class=\"eq-type-{role.ToString().ToLowerInvariant()}\" id=\"{role}\">x</span>"))
            + "<pre id=out></pre><script>const o={root:getComputedStyle(document.documentElement).fontSize};"
            + "document.querySelectorAll('span').forEach(e=>{const c=getComputedStyle(e);o[e.id]=[c.fontSize,c.lineHeight]});"
            + "document.getElementById('out').textContent='RESULT'+JSON.stringify(o)+'END';</script>";

        var dir = Directory.CreateTempSubdirectory("eq-type-scale-");
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "profile", "Default"));
            File.WriteAllText(Path.Combine(dir.FullName, "profile", "Default", "Preferences"),
                "{\"webkit\":{\"webprefs\":{\"default_font_size\":" + browserFontSize + ",\"minimum_font_size\":0,\"minimum_logical_font_size\":0}}}");
            var page = Path.Combine(dir.FullName, "page.html");
            File.WriteAllText(page, html);

            var (exit, dom, _) = ChildProcess.Run(chrome!,
            [
                "--headless=new", "--disable-gpu", "--no-first-run", "--no-sandbox", $"--user-data-dir={Path.Combine(dir.FullName, "profile")}",
                "--virtual-time-budget=3000", "--dump-dom", new Uri(page).AbsoluteUri,
            ], TimeSpan.FromSeconds(60));
            exit.Should().Be(0, "Chrome answers");
            var json = Regex.Match(dom, "RESULT(.*?)END", RegexOptions.Singleline).Groups[1].Value;
            json.Should().NotBeEmpty("the page reports what it computed");

            using var report = JsonDocument.Parse(json);
            ParsePx(report.RootElement.GetProperty("root").GetString()!).Should().Be(browserFontSize,
                "the browser's own default font size is the root's, whatever the page says");
            var factor = browserFontSize / 16f;
            foreach (var role in roles)
            {
                var style = theme.Type(role);
                var computed = report.RootElement.GetProperty(role.ToString());
                ParsePx(computed[0].GetString()!).Should().BeApproximately(style.ScaledSize(TypeScale.Proportional(factor)), 0.01f,
                    $"{themeName} {role}'s font-size at {browserFontSize}px");
                ParsePx(computed[1].GetString()!).Should().BeApproximately(style.ScaledLineHeight(TypeScale.Proportional(factor)), 0.01f,
                    $"{themeName} {role}'s line-height at {browserFontSize}px");
            }
        }
        finally
        {
            try { dir.Delete(true); } catch (IOException) { }
        }
    }

    /// <summary>
    /// A code row holds its line box at the person's text size (the preship review of #343): at a browser default of 24px the
    /// hydrated page builds a code block at a factor of 1.5, the row is the code's own line box at that factor times 1.15, and the
    /// text drawn in it is the size <c>ScaledSize</c> answers, so no line leaves its row. The row stood at the factor-1 number while
    /// the text grew to 1.3 times its size.
    /// </summary>
    [SkippableFact]
    public void ACodeRow_HoldsItsLineBox_AtADefaultFontSizeOf24()
    {
        var chrome = Browsers.FirstOrDefault(File.Exists);
        Skip.If(chrome is null, "No Chrome on this host.");

        var scale = TypeScale.Proportional(1.5f);
        var theme = PhotonTheme.Instance;
        var block = new eQuantic.UI.Components.CodeBlock("var x = 40;\nvar y = 41;", "csharp");
        var metrics = eQuantic.UI.Components.CodeBlock.MetricsFor(new ComponentContext(theme, scale), SizeVariant.Medium, true, 2);
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(theme) + "</style><body>"
            + HtmlRenderer.RenderNode(WebRealizer.Lower(block, theme, scale).Render())
            + "<pre id=out></pre><script>const rows=[];document.querySelectorAll('*').forEach(e=>{"
            + "if([...e.childNodes].some(n=>n.nodeType==3&&n.textContent.trim()=='var x = 40;'||n.nodeType==3&&n.textContent.trim()=='var')){"
            + "const c=getComputedStyle(e);let p=e;while(p&&!(p.style&&/(^|;| )height: [\\d.]+px/.test(p.style.cssText)))p=p.parentElement;"
            + "rows.push({font:c.fontSize,line:c.lineHeight,row:p?p.getBoundingClientRect().height:-1})}});"
            + "document.getElementById('out').textContent='RESULT'+JSON.stringify(rows)+'END';</script>";

        var dir = Directory.CreateTempSubdirectory("eq-code-row-");
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "profile", "Default"));
            File.WriteAllText(Path.Combine(dir.FullName, "profile", "Default", "Preferences"),
                "{\"webkit\":{\"webprefs\":{\"default_font_size\":24,\"minimum_font_size\":0,\"minimum_logical_font_size\":0}}}");
            var page = Path.Combine(dir.FullName, "page.html");
            File.WriteAllText(page, html);

            var (exit, dom, _) = ChildProcess.Run(chrome!,
            [
                "--headless=new", "--disable-gpu", "--no-first-run", "--no-sandbox", $"--user-data-dir={Path.Combine(dir.FullName, "profile")}",
                "--virtual-time-budget=3000", "--dump-dom", new Uri(page).AbsoluteUri,
            ], TimeSpan.FromSeconds(60));
            exit.Should().Be(0);
            var json = Regex.Match(dom, "RESULT(.*?)END", RegexOptions.Singleline).Groups[1].Value;
            json.Should().NotBeEmpty();
            using var report = JsonDocument.Parse(json);
            report.RootElement.GetArrayLength().Should().BeGreaterThan(0, "the page holds code text to measure");
            foreach (var found in report.RootElement.EnumerateArray())
            {
                ParsePx(found.GetProperty("font").GetString()!).Should().BeApproximately(metrics.Style.ScaledSize(scale), 0.01f);
                found.GetProperty("row").GetSingle().Should().Be(metrics.LineHeight, "the row is the code's own line box at 1.5, times 1.15");
                metrics.LineHeight.Should().BeGreaterThanOrEqualTo(metrics.Style.ScaledLineHeight(scale), "the text's line box fits the row it is drawn in");
            }
        }
        finally
        {
            try { dir.Delete(true); } catch (IOException) { }
        }
    }

    private static float ParsePx(string text) => float.Parse(text.Replace("px", ""), CultureInfo.InvariantCulture);
}
