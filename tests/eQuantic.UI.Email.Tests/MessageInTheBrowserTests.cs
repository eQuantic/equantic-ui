using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>
/// A message measured in a browser at the widths it is read at (#3442): two phones and a desktop. The markup alone could not
/// say it: the sheet stated <c>max-width: 100%</c> and a phone of 390 drew it 600 wide, because the cell around it grew with it.
/// </summary>
public class MessageInTheBrowserTests
{
    private const string Hero = "https://example.com/hero.svg";

    private static readonly string[] Browsers =
    [
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/google-chrome", "/usr/bin/chromium",
        "/usr/bin/chromium-browser", @"C:\Program Files\Google\Chrome\Application\chrome.exe",
    ];

    [SkippableFact]
    public void AMessageFitsWhereItIsRead_AndItsBoxesKeepTheirSizes()
    {
        var chrome = Browsers.FirstOrDefault(File.Exists);
        Skip.If(chrome is null, "No Chrome on this host.");

        // The picture is the file's own shape, 2 to 1. The address is replaced after the render, which refuses a data: URI.
        var message = EmailRenderer.Render(Message(), PhotonTheme.Instance).Html.Replace(Hero,
            "data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='1000' height='500'/%3E");
        using var report = JsonDocument.Parse(Measured(chrome!, message, [320, 390, 1280]));

        foreach (var at in report.RootElement.EnumerateArray())
        {
            var width = at.GetProperty("width").GetInt32();
            var sheet = Math.Min(600, width - 24);
            at.GetProperty("page").GetInt32().Should().Be(width, "nothing scrolls sideways at {0}", width);
            Side(at, "sheet", 0).Should().Be(sheet, "the sheet is the screen less its margins, and 600 at most, at {0}", width);
            at.GetProperty("initials").EnumerateArray().Select(side => side.GetSingle()).Should().Equal([60f, 60f], "at {0}", width);
            at.GetProperty("swatch").EnumerateArray().Select(side => side.GetSingle()).Should().Equal([18f, 18f], "at {0}", width);
            at.GetProperty("floor").EnumerateArray().Select(side => side.GetSingle()).Should().Equal([200f, 100f], "at {0}", width);
            at.GetProperty("names").EnumerateArray().Select(name => name.GetSingle()).Should().Equal([120f, 120f], "at {0}", width);
            // 48 is the sheet's padding. The picture keeps its shape
            var hero = Math.Min(500, sheet - 48);
            Side(at, "hero", 0).Should().Be(hero, "a picture is no wider than the sheet at {0}", width);
            Side(at, "hero", 1).Should().Be(hero / 2f, "and it is never squashed at {0}", width);
            at.GetProperty("icon").EnumerateArray().Select(side => side.GetSingle()).Should().Equal([40f, 20f],
                "a picture beside a sentence gives it no room at {0}", width);
            Side(at, "card", 0).Should().Be(Math.Min(480, sheet - 48), "a box wider than the sheet takes its width at {0}", width);
            Side(at, "linked", 0).Should().Be(Math.Min(480, sheet - 48), "and so does one a link holds, at {0}", width);
            Side(at, "button", 0).Should().BeInRange(40, 200, "a button is as wide as its label at {0}", width);
            Side(at, "poster", 0).Should().Be(hero, "a linked picture is no wider than the sheet at {0}", width);
            at.GetProperty("beside").GetInt32().Should().Be(1, "a word beside a wide box stays whole at {0}", width);
            at.GetProperty("total").GetInt32().Should().Be(1, "a short word beside a long sentence stays whole at {0}", width);
        }
    }

    private static float Side(JsonElement at, string what, int side) => at.GetProperty(what)[side].GetSingle();

    private static VisualNode Message()
    {
        var theme = PhotonTheme.Instance;
        var column = new Column(gap: 12);
        column.Add(new Image(new ImageSource(Hero, 1000, 500), width: 500, label: "hero"));
        column.Add(new Box(new BoxStyle { Width = 60, Height = 60, Background = theme.Surface }, new Text("initials")
            { StyleOverride = new TypeStyle(10, 20, FontWeight.Regular, 0, TypeScaling.Platform) }));
        // A word longer than any phone
        column.Add(new Text("", spans: [new TextRun("Write to "), new TextRun("the.residents.association.of.the.old.town@a-very-long-name.example") { Destination = "mailto:a@b.example" }]));
        foreach (var (name, value) in new[] { ("name", "Ana"), ("name", "A value that takes more than one line on a phone") })
        {
            var row = new Row(gap: 16);
            row.Add(new Box(new BoxStyle { Width = 120 }, new Text(name)));
            row.Add(new Text(value));
            column.Add(row);
        }
        var colour = new Row(gap: 8);
        colour.Add(new Box(new BoxStyle { Width = 18, Height = 18, Background = Brush.Linear(GradientDirection.ToBottom, theme.Border, theme.Border) }));
        colour.Add(new Text("Green"));
        column.Add(colour);
        column.Add(new Box(new BoxStyle { MaxWidth = 200, MinHeight = 100, Padding = EdgeInsets.All(10), Border = new Border(2, theme.Border) }, new Text("floor")));
        column.Add(new Box(new BoxStyle { Width = 480, Background = theme.Surface }, new Text("card")));
        column.Add(new Link("https://example.com/a", new Box(new BoxStyle { Width = 480, Background = theme.Surface }, new Text("linked"))));
        var label = new Column(gap: 0);
        label.Add(new Text("button"));
        column.Add(new Link("https://example.com/b", new Box(new BoxStyle { Padding = EdgeInsets.All(12) }, label)));
        column.Add(new Link("https://example.com/c", new Image(new ImageSource(Hero, 1000, 500), width: 500)));
        var beside = new Row(gap: 16);
        beside.Add(new Text("Sum"));
        beside.Add(new Box(new BoxStyle { Width = 200, Background = theme.Surface }, new Text("sized")));
        column.Add(beside);
        var said = new Row(gap: 8);
        said.Add(new Image(new ImageSource(Hero, 1000, 500), width: 40));
        said.Add(new Text("The sentence beside the picture is long enough to take all the room there is, and then some more of it."));
        column.Add(said);
        var pair = new Row(gap: 16);
        pair.Add(new Text("Total"));
        pair.Add(new Text("The sentence beside it is long enough to take all the room there is, and then some more of it."));
        column.Add(pair);
        return column;
    }

    /// <summary>The message in a frame of each width, which a window cannot be made as narrow as, and what each frame measured.</summary>
    private static string Measured(string chrome, string message, int[] widths)
    {
        var frames = string.Concat(widths.Select(width =>
            $"<iframe scrolling=\"no\" style=\"border: 0; width: {width}px; height: 900px\" srcdoc=\"{WebUtility.HtmlEncode(message)}\"></iframe>"));
        var page = "<!doctype html><meta charset=utf-8><body>" + frames + """
            <pre id=out></pre><script>
            addEventListener('load', () => {
              const all = [...document.querySelectorAll('iframe')].map(frame => {
                const doc = frame.contentDocument, tables = [...doc.querySelectorAll('table')];
                const size = e => { const r = e.getBoundingClientRect(); return [r.width, r.height]; };
                const text = words => [...doc.querySelectorAll('span')].filter(e => e.textContent === words);
                return {
                  width: frame.clientWidth, page: doc.documentElement.scrollWidth, sheet: size(tables[1]),
                  initials: size(text('initials')[0].closest('table')), floor: size(text('floor')[0].closest('table')),
                  names: text('name').map(e => size(e.closest('table'))[0]),
                  swatch: size(tables.find(e => e.style.width === '18px')), hero: size(doc.images[0]), icon: size(doc.images[2]), poster: size(doc.images[1]),
                  card: size(text('card')[0].closest('table')), linked: size(text('linked')[0].closest('table')), button: size(text('button')[0].closest('a')), beside: text('Sum')[0].getClientRects().length,
                  total: text('Total')[0].getClientRects().length };
              });
              document.getElementById('out').textContent = 'RESULT' + JSON.stringify(all) + 'END';
            });
            </script>
            """;
        var folder = Directory.CreateTempSubdirectory("eq-message-");
        try
        {
            var file = Path.Combine(folder.FullName, "page.html");
            File.WriteAllText(file, page);
            var (exit, dom, said) = ChildProcess.Run(chrome,
            [
                "--headless=new", "--disable-gpu", "--no-first-run", "--no-sandbox", "--hide-scrollbars", $"--user-data-dir={Path.Combine(folder.FullName, "profile")}",
                "--virtual-time-budget=3000", "--dump-dom", new Uri(file).AbsoluteUri,
            ], TimeSpan.FromSeconds(60));
            var answer = Regex.Match(dom, "<pre id=\"out\"[^>]*>RESULT(.*?)END", RegexOptions.Singleline).Groups[1].Value;
            answer.Should().NotBeEmpty("the page reports what it measured, and Chrome ended with {0} saying: {1}", exit, said);
            return WebUtility.HtmlDecode(answer);
        }
        finally
        {
            try { folder.Delete(true); } catch (IOException) { }
        }
    }
}
