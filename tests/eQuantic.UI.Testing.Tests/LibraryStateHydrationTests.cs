using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// What a base class loads on the server is in the browser too, wherever the base is declared (#2958): the <c>/live</c> page
/// of <c>samples/SharedLibrary</c> has a row over a base of its own project and one over each way a library's base keeps what
/// it loads, a private field, a protected one and a property only it sets, and stands on one itself. The server drew every
/// one with its value, and the browser put four of the five back to what they are before anything is loaded.
/// </summary>
[Collection(nameof(HydrationSiteDrawsCollection))]
public class LibraryStateHydrationTests(SharedLibrarySiteFactory site) : IClassFixture<SharedLibrarySiteFactory>
{
    [Fact]
    public async Task WhatALibrarysBaseLoads_IsDrawnByTheBrowserAsByTheServer()
    {
        using (var client = site.CreateClient())
        {
            var served = await client.GetStringAsync("/live");
            // The site draws in the culture of the machine that serves it, so a number is written here in that culture too.
            served.Should().Contain("Good morning").And.Contain($"1 EUR = {1.0875m} USD")
                .And.Contain("9007199254740994 after the next delivery").And.Contain($"Last order: {13m:0.00} EUR");
        }

        var report = await HydrationAssert.PageAsync(site, "/live");

        report.Page.Should().Be("LivePage");
        report.Differences.Should().BeEmpty();
    }
}
