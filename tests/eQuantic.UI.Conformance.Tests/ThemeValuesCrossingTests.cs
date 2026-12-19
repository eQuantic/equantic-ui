using System.Text.RegularExpressions;
using eQuantic.UI.Conformance.Tests.Hydration;
using eQuantic.UI.Conformance.Tests.Infrastructure;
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

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(typeof(CrossingInksPage).Assembly)
            .UseTheme(PhotonTheme.Instance.With(values: [new CrossingInks(), new CrossingInksPage.Accent("sky", 3)])));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        await using var _ = app;
        var client = app.GetTestClient();

        var html = await client.GetStringAsync("/crossing-inks");
        var link = Regex.Match(html, "<script src=\"(/_equantic/shell/[0-9a-f]{16}\\.js)\"");
        link.Success.Should().BeTrue("a theme that carries records is not the runtime's own, so it crosses as data");
        var theme = await client.GetStringAsync(link.Groups[1].Value);
        theme.Should().Contain("\"eQuantic.UI.Conformance.Tests.Hydration.CrossingInksPage+Accent\"",
            "the server writes a nested record under Type.FullName, which the read's name has to match");

        var drawn = twins.DrawInTheme(nameof(CrossingInksPage), theme);

        var texts = new[] { "label ink visits 9007199254740994 shade leaf 0.1", "accent sky 3", "same True", "forest" };
        foreach (var text in texts) html.Should().Contain(text, "the server reads the records it renders with");
        drawn.Where(line => !line.StartsWith("class ", StringComparison.Ordinal)).Should().Equal(texts,
            "the browser revives each record from what the server wrote: the long as the long it is, the nested record on "
            + "its twin and its float as the single it is, and a second read answers the same instance");
        var classes = drawn.Where(line => line.StartsWith("class ", StringComparison.Ordinal)).Select(line => line[6..]).ToList();
        classes.Should().NotBeEmpty("the box the record's colour fills writes its classes");
        foreach (var written in classes)
            html.Should().Contain($"class=\"{written}\"", "the browser's first build writes the classes the server wrote");
    }
}
