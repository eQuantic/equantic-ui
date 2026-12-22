using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// What a page links from its own server is taken as a browser takes it (#2283): the shell's stylesheet every page
/// links, which the hydration harness's DOM refused with "CSS file loading is disabled" on every page, and the script
/// that hands the browser a theme the runtime does not carry, which it skipped, so the page hydrated with Photon's
/// colours where the server drew the app's.
/// </summary>
[Collection(nameof(HydrationSiteDrawsCollection))]
public class LinkedShellHydrationTests(TintedHydrationSiteFactory site) : IClassFixture<TintedHydrationSiteFactory>
{
    [Fact]
    public async Task APageUnderAThemeTheRuntimeDoesNotCarry_Hydrates_WithTheLinkedStylesheetLoaded()
    {
        var report = await HydrationAssert.PageAsync(site, "/");

        report.Passed.Should().BeTrue(report.ToString());
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty("the theme's script ran before the boot, so the browser drew the server's colours");
    }
}
