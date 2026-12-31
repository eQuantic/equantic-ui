using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// A null text of a class library whose project leaves nullable types off, which is C#'s default, shows nothing on both sides,
/// beside a site that turns them on: the browser showed "null" (#3321). <c>tests/UnannotatedSite</c> is built by the SDK, so what
/// reaches eqc of each project's setting is what MSBuild read.
/// </summary>
[Collection(nameof(HydrationSiteDrawsCollection))]
public class UnannotatedLibraryHydrationTests(UnannotatedSiteFactory site) : IClassFixture<UnannotatedSiteFactory>
{
    [Fact]
    public async Task ANullTextOfALibraryWithNoNullable_ShowsNothingInTheBrowser()
    {
        using (var client = site.CreateClient())
            (await client.GetStringAsync("/signed")).Should().Contain("Signed by Ana, for AnaAna.").And.Contain("Signed by , for .")
                .And.Contain("Left by [].");

        var report = await HydrationAssert.PageAsync(site, "/signed");

        report.Passed.Should().BeTrue(report.ToString());
    }
}
