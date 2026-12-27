using System.Text.RegularExpressions;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>Chrome, headless, as the oracle of what a lowering draws: the page it is handed writes its own answer between
/// <c>RESULT</c> and <c>END</c> in an element with id <c>out</c>.</summary>
internal static class HeadlessChrome
{
    private static readonly string[] Browsers =
    [
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/google-chrome", "/usr/bin/chromium",
        "/usr/bin/chromium-browser", @"C:\Program Files\Google\Chrome\Application\chrome.exe",
    ];

    /// <summary>The Chrome on this host, or null where there is none.</summary>
    public static string? Path => Browsers.FirstOrDefault(File.Exists);

    /// <summary>
    /// What the page wrote between RESULT and END in a Chrome whose default font size is <paramref name="fontSize"/>. The page's
    /// answer is what is judged, never Chrome's exit code: on a loaded machine Chrome hands the whole document over and is then
    /// ended by its own teardown watchdog, with 2. When there is no answer, the code and what Chrome said are the failure's text.
    /// </summary>
    public static string Reported(string chrome, string html, int fontSize = 16)
    {
        var dir = Directory.CreateTempSubdirectory("eq-chrome-");
        try
        {
            var profile = System.IO.Path.Combine(dir.FullName, "profile");
            Directory.CreateDirectory(System.IO.Path.Combine(profile, "Default"));
            File.WriteAllText(System.IO.Path.Combine(profile, "Default", "Preferences"),
                "{\"webkit\":{\"webprefs\":{\"default_font_size\":" + fontSize + ",\"minimum_font_size\":0,\"minimum_logical_font_size\":0}}}");
            var page = System.IO.Path.Combine(dir.FullName, "page.html");
            File.WriteAllText(page, html);

            var (exit, dom, said) = ChildProcess.Run(chrome,
            [
                "--headless=new", "--disable-gpu", "--no-first-run", "--no-sandbox", $"--user-data-dir={profile}",
                "--virtual-time-budget=3000", "--dump-dom", new Uri(page).AbsoluteUri,
            ], TimeSpan.FromSeconds(60));
            var answer = Regex.Match(dom, "<pre id=\"out\"[^>]*>RESULT(.*?)END", RegexOptions.Singleline).Groups[1].Value;
            answer.Should().NotBeEmpty("the page reports what it computed, and Chrome ended with {0} saying: {1}", exit, said);
            return answer;
        }
        finally
        {
            try { dir.Delete(true); } catch (IOException) { }
        }
    }
}
