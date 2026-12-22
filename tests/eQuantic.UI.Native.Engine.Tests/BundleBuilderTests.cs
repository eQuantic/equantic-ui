using eQuantic.UI.Native.Hosting;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What <c>builder.Bundle.UrlScheme(…)</c> stores. The rule is one file the builder and the
/// generator both compile (<c>BundleFactRule</c>), so what is pinned here is what the manifest
/// carries too.
/// </summary>
public class BundleBuilderTests
{
    /// <summary>
    /// The methods .NET's analyzer names in a phone app (<c>CA1416</c>) are the ones whose key a phone's
    /// manifest leaves out, asked of both: the mark on the method, and the key each method writes (#878). A
    /// line of the build's log was the only word on it, and an ordinary build does not show that line.
    /// </summary>
    [Fact]
    public void TheMethodsOnlyAMacReads_AreMarkedForAPhone_AndNoOtherIs()
    {
        var stated = new Dictionary<string, Action<PhotonBundleBuilder>>
        {
            ["Copyright"] = bundle => bundle.Copyright("Acme"),
            ["Category"] = bundle => bundle.Category(AppCategory.Utilities),
            ["MinimumSystemVersion"] = bundle => bundle.MinimumSystemVersion("13.0"),
            ["Agent"] = bundle => bundle.Agent(),
            ["Key"] = bundle => bundle.Key("CFBundleName", "Acme"),
            ["Flag"] = bundle => bundle.Flag("ITSAppUsesNonExemptEncryption", false),
            ["UrlScheme"] = bundle => bundle.UrlScheme("acme"),
        };
        var methods = typeof(PhotonBundleBuilder).GetMethods()
            .Where(method => method.ReturnType == typeof(PhotonBundleBuilder)).ToArray();
        methods.Select(method => method.Name).Should().BeEquivalentTo(stated.Keys, "each method is asked here");

        foreach (var method in methods)
        {
            var bundle = new PhotonBundleBuilder();
            stated[method.Name](bundle);
            var onlyAMac = bundle.Declared.Keys.Any(eQuantic.UI.Build.BundleManifest.OnlyAMacReads);

            method.GetCustomAttributes(typeof(System.Runtime.Versioning.UnsupportedOSPlatformAttribute), false)
                .Cast<System.Runtime.Versioning.UnsupportedOSPlatformAttribute>()
                .Select(mark => mark.PlatformName)
                .Should().BeEquivalentTo(onlyAMac ? ["ios", "android"] : Array.Empty<string>(), method.Name);
        }
    }

    /// <summary>
    /// Schemes compare without regard to case everywhere they are matched (RFC 3986), so two casings
    /// of one scheme are ONE manifest entry — and the one spelling is the lower-case canonical form,
    /// which is also the spelling <c>OpenUrlPolicy</c> stores its own in.
    /// </summary>
    [Fact]
    public void ASchemeIsStoredInItsCanonicalSpelling_SoTwoCasingsAreOneEntry()
    {
        var bundle = new PhotonBundleBuilder();

        bundle.UrlScheme("Acme").UrlScheme("acme").UrlScheme(" ACME ");

        bundle.UrlSchemes.Should().Equal("acme");
    }

    [Fact]
    public void DistinctSchemesAccumulate_InTheOrderTheyWereSaid()
    {
        var bundle = new PhotonBundleBuilder();

        bundle.UrlScheme("acme").UrlScheme("acme-beta");

        bundle.UrlSchemes.Should().Equal("acme", "acme-beta");
    }

    /// <summary>
    /// `file` is refused HERE, at the line that declared it, and not later: no app answers to the
    /// system's own scheme however the manifest is written, and the policy that inherits an app's
    /// schemes at Build() would otherwise be the one to throw, about OpenUrlAsync, for a line about the
    /// bundle.
    /// </summary>
    [Theory]
    [InlineData("acme://")]
    [InlineData("1acme")]
    [InlineData("ac me")]
    [InlineData("")]
    [InlineData("file")]
    [InlineData("FILE")]
    public void WhatIsNotASchemeNameThrowsAtItsOwnLine(string scheme)
    {
        var bundle = new PhotonBundleBuilder();

        var declaring = () => bundle.UrlScheme(scheme);

        declaring.Should().Throw<ArgumentException>();
        bundle.UrlSchemes.Should().BeEmpty("nothing half-accepted reaches the manifest");
    }
}
