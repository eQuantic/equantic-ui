using System.Text.RegularExpressions;
using eQuantic.UI.Conformance.Tests.Hydration;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A theme's own values cross with the theme (#2464), both halves executed: the server renders a page that reads two
/// records of its theme and writes them into the theme's data, and the page's twin, transpiled from the same source,
/// builds in the embedded Bun under the theme that data describes. eqc lowers each read with the record's full name,
/// which finds what the server wrote, and its twin, which revives it, so the first build there draws what the server
/// drew and writes the classes it wrote. Either half alone agrees with itself: the name was a guess until the twin
/// read what the server sent.
/// </summary>
public class ThemeValuesCrossingTests(CrossingTwins twins) : IClassFixture<CrossingTwins>
{
    [Fact]
    public async Task APageThatReadsTheThemesRecords_BuildsInTheBrowserAsTheServerDrewIt()
    {
        JsExecutor.RequireBun().Should().NotBeNullOrEmpty();
        await using var app = await Served();
        var (html, theme) = await Page(app, "/crossing-inks");
        theme.Should().Contain("\"eQuantic.UI.Conformance.Tests.Hydration.CrossingInksPage+Accent\"",
            "the server writes a nested record under Type.FullName, which the read's name has to match");

        var drawn = twins.DrawInTheme(nameof(CrossingInksPage), theme);

        var texts = new[] { "label ink visits 9007199254740994 shade leaf 0.1", "accent sky 3", "same True", "forest", "paper", "moss 191 True", "dawn 138 True", "room True" };
        foreach (var text in texts) html.Should().Contain(text, "the server reads the records it renders with");
        drawn.Where(line => !line.StartsWith("class ", StringComparison.Ordinal)).Should().Equal(texts,
            "the browser revives each record from what the server wrote: the long as the long it is, the nested record on "
            + "its twin and its float as the single it is, and a second read answers the same instance");
        var classes = drawn.Where(line => line.StartsWith("class ", StringComparison.Ordinal)).Select(line => line[6..]).ToList();
        classes.Should().NotBeEmpty("the box the record's colour fills writes its classes");
        foreach (var written in classes)
            html.Should().Contain($"class=\"{written}\"", "the browser's first build writes the classes the server wrote");
    }

    /// <summary>
    /// A read kept as a delegate (decision 5): a group of the theme's read, of the set's read and of the context's two
    /// lookups, each made on a receiver the component then changes, answers in the browser what it answers on the
    /// server, the record revived from what the server wrote and the <see cref="Theme"/> above found. Bound to its
    /// receiver with the type argument gone, the read had no name and no twin, and the lookups had nothing to look for.
    /// </summary>
    [Fact]
    public async Task AReadKeptAsADelegate_AnswersInTheBrowserAsOnTheServer()
    {
        JsExecutor.RequireBun().Should().NotBeNullOrEmpty();
        await using var app = await Served();
        var (html, theme) = await Page(app, "/crossing-groups");

        var drawn = twins.DrawInTheme(nameof(CrossingGroupsPage), theme);

        var texts = new[] { "read ink True", "asked ink", "scope True depends True" };
        foreach (var text in texts) html.Should().Contain(text, "the server answers each delegate as the call it is");
        drawn.Where(line => !line.StartsWith("class ", StringComparison.Ordinal)).Should().Equal(texts,
            "each delegate answers in the browser what the call it stands for answers on the server");
    }

    /// <summary>
    /// The web half of a Material role read by an app (4.4, 5.4): under <c>MaterialTheme.FromSeed(seed)</c> a page fills
    /// a box with <see cref="MaterialColorRoles.InverseSurface"/>, the server renders it, and the browser builds it again
    /// from the theme the page carries, with Material's sources compiled as an app's build compiles a package that
    /// carries them. Its first build writes the classes the server wrote, the fill is that seed's inverse surface in each
    /// mode, and a section the page seeds itself draws that seed's roles. With Material shipped as an assembly the read
    /// was refused (EQ2020), and the section built with no diagnostic and named a class the browser never had.
    /// </summary>
    [Fact]
    public async Task AMaterialRole_IsReadInTheBrowserAsTheServerDrewIt()
    {
        JsExecutor.RequireBun().Should().NotBeNullOrEmpty();
        var seed = Color.FromRgb(0x00, 0x50, 0xA0);
        await using var app = await Served(MaterialTheme.FromSeed(seed));
        var (html, theme) = await Page(app, "/crossing-material");

        var drawn = twins.DrawInTheme(nameof(CrossingMaterialPage), theme);

        var ours = MaterialTheme.FromSeed(seed).Value<MaterialColorRoles>();
        var section = MaterialTheme.FromSeed(CrossingMaterialPage.SectionSeed).Value<MaterialColorRoles>();
        var baseline = MaterialTheme.Instance.Value<MaterialColorRoles>();
        ours.InverseSurface.Should().NotBe(baseline.InverseSurface, "the seed is one whose inverse surface is not the baseline's");
        ours.InverseSurface.Should().NotBe(ours.Surface, "and not another role's");
        html.Should().Contain(Fill(ours.InverseSurface), "the server fills the box with the seed's inverse surface, light and dark")
            .And.Contain(Fill(section.InverseSurface), "and the section's with its own seed's");
        var texts = new[] { "inverse", section.ToString(), "section" };
        foreach (var text in texts) html.Should().Contain(text, "the server writes the section's roles as the record prints them");
        drawn.Where(line => !line.StartsWith("class ", StringComparison.Ordinal)).Should().Equal(texts,
            "the browser derives the section's roles from its seed as .NET does, and reads the page's from what the server wrote");
        var classes = drawn.Where(line => line.StartsWith("class ", StringComparison.Ordinal)).Select(line => line[6..]).ToList();
        classes.Should().NotBeEmpty("the boxes the roles fill write their classes");
        foreach (var written in classes)
            html.Should().Contain($"class=\"{written}\"", "the browser's first build writes the classes the server wrote");
    }

    /// <summary>A token's two legs as the web writes a fill that follows the mode.</summary>
    private static string Fill(ColorToken token) => $"light-dark({Hex(token.Light)}, {Hex(token.Dark)})";

    private static string Hex(Color color) => $"#{color.R:x2}{color.G:x2}{color.B:x2}";

    /// <summary>The app, serving this assembly's pages under a theme that carries two records, or the one given.</summary>
    private static async Task<WebApplication> Served(IAppTheme? theme = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(typeof(CrossingInksPage).Assembly)
            .UseTheme(theme ?? PhotonTheme.Instance.With(values: [new CrossingInks(), new CrossingInksPage.Accent("sky", 3)])));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    /// <summary>A page's HTML, and the script that carries the theme it was rendered under.</summary>
    private static async Task<(string Html, string Theme)> Page(WebApplication app, string route)
    {
        var client = app.GetTestClient();
        var html = await client.GetStringAsync(route);
        var link = Regex.Match(html, "<script src=\"(/_equantic/shell/[0-9a-f]{16}\\.js)\"");
        link.Success.Should().BeTrue("a theme that carries records is not the runtime's own, so it crosses as data");
        return (html, await client.GetStringAsync(link.Groups[1].Value));
    }
}
