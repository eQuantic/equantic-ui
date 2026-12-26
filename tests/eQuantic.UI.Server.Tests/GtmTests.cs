using eQuantic.UI.Gtm;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// UseGtm installs three things into the shell — the container snippet, the installer declaration
/// that arms the runtime's IAnalytics, and the SPA page-view listener — and refuses a wrong
/// container id at STARTUP, because a typo'd id installs a container that silently collects
/// nothing, discovered weeks later in an empty report.
/// </summary>
public class GtmTests
{
    private static List<string> HeadOf(Action<GtmOptions>? configure = null,
        string containerId = "GTM-ABC1234") =>
        Rendered(ConfiguredOptions.Of(options => options.UseGtm(containerId, configure)));

    private static List<string> Rendered(UIOptions options) =>
        options.HtmlShell.HeadTags.Select(tag => tag.Render(nonce: null)).ToList();

    [Fact]
    public void InstallsTheContainer_TheInstallerDeclaration_AndThePageViewListener()
    {
        var head = HeadOf();

        var all = string.Join("\n", head);
        all.Should().Contain("googletagmanager.com/gtm.js?id='+i");
        all.Should().Contain("\"GTM-ABC1234\"");
        // The declaration is what flips the runtime's IAnalytics from no-op to dataLayer pushes —
        // and it must be a HEAD script, so it runs before the app bundle boots.
        all.Should().Contain("window.__EQ_ANALYTICS__={dataLayer:\"dataLayer\"}");
        // The navigations a tag manager cannot see: the router's own event becomes page_view,
        // under GA4's own field names so existing tags pick them up unchanged.
        all.Should().Contain("eq:navigate");
        all.Should().Contain("page_path");
    }

    /// <summary>Renaming the dataLayer reaches all three scripts — half-renamed is broken in the
    /// exact way that looks fine locally and collects nothing in production.</summary>
    [Fact]
    public void ARenamedDataLayerReachesEveryScript()
    {
        var head = HeadOf(gtm => gtm.DataLayerName = "eqData");

        var all = string.Join("\n", head);
        all.Should().Contain("{dataLayer:\"eqData\"}");
        all.Should().Contain("'script',\"eqData\"");
        all.Should().Contain("window[\"eqData\"].push");
        all.Should().NotContain("'script',\"dataLayer\"");
    }

    [Fact]
    public void PageViewsCanBeTurnedOff_ForContainersThatTrackHistoryThemselves()
    {
        var head = HeadOf(gtm => gtm.TrackSpaPageViews = false);

        string.Join("\n", head).Should().NotContain("eq:navigate");
    }

    [Fact]
    public void AnEnvironmentPairRidesTheContainerUrl()
    {
        var head = HeadOf(gtm =>
        {
            gtm.EnvironmentAuth = "abc123";
            gtm.EnvironmentPreview = "env-5";
        });

        var all = string.Join("\n", head);
        all.Should().Contain("gtm_auth=abc123");
        all.Should().Contain("gtm_preview=env-5");
    }

    /// <summary>The id is validated where the developer is LOOKING — at startup, not in next
    /// month's empty report.</summary>
    [Theory]
    [InlineData("GTM-")]
    [InlineData("G-ABC1234")]
    [InlineData("gtm-abc1234")]
    [InlineData("UA-123456-1")]
    public void AWrongContainerIdRefusesAtStartup(string wrong)
    {
        var options = new UIOptions();

        var act = () => options.UseGtm(wrong);

        act.Should().Throw<ArgumentException>().WithMessage("*container id*");
    }

    [Fact]
    public void WithoutUseGtm_TheShellCarriesNoAnalytics()
    {
        ConfiguredOptions.Of().HtmlShell.HeadTags.Should().BeEmpty();
    }

    /// <summary>The agency-plus-client case: two containers, ONE dataLayer, one declaration, one
    /// page-view listener. Per-page containers are not a thing this supports — the container loads
    /// into the document and never unloads, and per-route variation is what its own triggers do.</summary>
    [Fact]
    public void ASecondContainerAddsOnlyItsSnippet()
    {
        var all = string.Join("\n", Rendered(ConfiguredOptions.Of(options => options.UseGtm("GTM-CLIENT1").UseGtm("GTM-AGENCY1"))));

        all.Should().Contain("\"GTM-CLIENT1\"").And.Contain("\"GTM-AGENCY1\"");
        CountOf(all, "__EQ_ANALYTICS__").Should().Be(1, "one declaration arms the runtime once");
        CountOf(all, "eq:navigate").Should().Be(1, "one listener, or every navigation counts twice");
    }

    /// <summary>
    /// A library's call and the app's name one container (#2366): said the same, it is installed once, or its page views
    /// count twice.
    /// </summary>
    [Fact]
    public void TheSameContainerNamedTwiceWithTheSameSettings_IsInstalledOnce()
    {
        var all = string.Join("\n", Rendered(ConfiguredOptions.Of(options => options
            .UseGtm("GTM-CLIENT1", gtm => gtm.RequireConsent = false)
            .UseGtm("GTM-CLIENT1", gtm => gtm.RequireConsent = false))));

        CountOf(all, "\"GTM-CLIENT1\"").Should().Be(1, "one container snippet for one container");
        CountOf(all, "__EQ_ANALYTICS__").Should().Be(1);
        CountOf(all, "eq:navigate").Should().Be(1);
    }

    /// <summary>
    /// The same container with another setting is refused, naming the container and the setting: the library's call
    /// without a consent gate, and the app's with the default one, would otherwise load the container before the
    /// visitor answered, the first call's setting winning without a word.
    /// </summary>
    [Fact]
    public void TheSameContainerNamedTwiceWithAnotherSetting_IsRefusedNamingTheContainerAndTheSetting()
    {
        var options = new UIOptions();
        options.UseGtm("GTM-CLIENT1", gtm => gtm.RequireConsent = false);

        var act = () => options.UseGtm("GTM-CLIENT1");

        act.Should().Throw<ArgumentException>().WithMessage("*GTM-CLIENT1*RequireConsent*");
    }

    /// <summary>Two containers ride one data layer, whoever named the other one: the code here, and configuration below.
    /// Said when the app starts, since that is when both are known.</summary>
    [Fact]
    public void TwoContainersOnDifferentDataLayersRefuse()
    {
        var said = () => ConfiguredOptions.Of(options => options
            .UseGtm("GTM-CLIENT1").UseGtm("GTM-AGENCY1", gtm => gtm.DataLayerName = "other"));
        var configured = () => ConfiguredOptions.Of(options => options.UseGtm("GTM-CLIENT1").UseGtm("GTM-AGENCY1"),
            ("Eq:Gtm:Containers:GTM-AGENCY1:DataLayerName", "other"));

        said.Should().Throw<OptionsValidationException>().WithMessage("*same name*");
        configured.Should().Throw<OptionsValidationException>().WithMessage("*same name*");
    }

    // ---- What varies per environment is read from configuration (#2367).

    /// <summary>The case the settings exist for: a staging deployment names its GTM environment in its own configuration, and
    /// Program.cs says the container alone, the same in every environment.</summary>
    [Fact]
    public void Configuration_NamesTheEnvironmentOfADeployment()
    {
        var all = string.Join("\n", Rendered(ConfiguredOptions.Of(options => options.UseGtm("GTM-ABC1234"),
            ("Eq:Gtm:EnvironmentAuth", "abc123"), ("Eq:Gtm:EnvironmentPreview", "env-5"),
            ("Eq:Gtm:TrackSpaPageViews", "false"), ("Eq:Gtm:ConsentGrants", "AnalyticsStorage, AdStorage"))));

        all.Should().Contain("gtm_auth=abc123").And.Contain("gtm_preview=env-5").And.NotContain("eq:navigate");
        all.Should().Contain("{ad_storage:'granted',ad_user_data:'denied',ad_personalization:'denied',analytics_storage:'granted'}");
    }

    [Fact]
    public void WhatTheCodeSays_StandsOverConfiguration()
    {
        var all = string.Join("\n", Rendered(ConfiguredOptions.Of(options => options.UseGtm("GTM-ABC1234", gtm => gtm.RequireConsent = false),
            ("Eq:Gtm:RequireConsent", "true"), ("Eq:Gtm:DataLayerName", "eqData"))));

        all.Should().NotContain("eq-consent", "the code said the container waits for nobody");
        all.Should().Contain("{dataLayer:\"eqData\"}", "the code said nothing of the data layer, so configuration's name stands");
    }

    /// <summary>A container of its own section says more of it than the section of every container, and nothing of the other.</summary>
    [Fact]
    public void AContainersOwnSection_IsItsAlone()
    {
        var head = Rendered(ConfiguredOptions.Of(options => options.UseGtm("GTM-CLIENT1").UseGtm("GTM-AGENCY1"),
            ("Eq:Gtm:RequireConsent", "false"),
            ("Eq:Gtm:Containers:GTM-AGENCY1:EnvironmentAuth", "abc123"),
            ("Eq:Gtm:Containers:GTM-AGENCY1:EnvironmentPreview", "env-5")));

        head.Single(tag => tag.Contains("GTM-AGENCY1")).Should().Contain("gtm_auth=abc123").And.NotContain("eq-consent");
        head.Single(tag => tag.Contains("GTM-CLIENT1")).Should().NotContain("gtm_auth").And.NotContain("eq-consent");
    }

    /// <summary>What a container would take without a word and collect nothing by is refused as the app starts, by its key.</summary>
    [Theory]
    [InlineData("Eq:Gtm:EnvironmentAuth", "abc123", "*Eq:Gtm*GTM-ABC1234*EnvironmentPreview*")]
    [InlineData("Eq:Gtm:EnvironmentPreview", "env-5", "*Eq:Gtm*GTM-ABC1234*EnvironmentAuth*")]
    [InlineData("Eq:Gtm:DataLayerName", " ", "*Eq:Gtm:DataLayerName*GTM-ABC1234*")]
    public void ASettingNoContainerCanUse_StopsTheAppNamingIt(string key, string value, string message)
    {
        var start = () => ConfiguredOptions.Services(options => options.UseGtm("GTM-ABC1234"), (key, value))
            .GetRequiredService<IStartupValidator>().Validate();

        start.Should().Throw<OptionsValidationException>().WithMessage(message);
    }

    [Fact]
    public void OneEnvironmentForTwoContainers_IsRefused_SinceItBelongsToOne()
    {
        var both = () => ConfiguredOptions.Of(options => options.UseGtm("GTM-CLIENT1").UseGtm("GTM-AGENCY1"),
            ("Eq:Gtm:EnvironmentAuth", "abc123"), ("Eq:Gtm:EnvironmentPreview", "env-5"));

        both.Should().Throw<OptionsValidationException>().WithMessage("*Eq:Gtm:Containers*");
    }

    private static int CountOf(string text, string needle)
    {
        var count = 0;
        var at = 0;
        while ((at = text.IndexOf(needle, at, StringComparison.Ordinal)) >= 0) { count++; at += needle.Length; }
        return count;
    }

    /// <summary>#1294: a plain UseGtm waits for the visitor's consent, every signal denied until then.</summary>
    [Fact]
    public void ByDefault_TheContainerLoadsOnlyOnAGrantedAnswer()
    {
        var all = string.Join("\n", HeadOf());

        // Google Consent Mode defaults to DENIED before any container exists to read them.
        all.Should().Contain("gtag('consent','default',{ad_storage:'denied'");
        all.Should().Contain("analytics_storage:'denied'");
        // The container is fetched only when the shared cookie says granted, or when the browser
        // announces a grant — the event IConsent's web realization dispatches.
        all.Should().Contain("\"" + ConsentCookie.SecureName + "\"").And.Contain("\"" + ConsentCookie.Name + "\"");
        all.Should().Contain("==='granted')answer('granted')");
        all.Should().Contain("addEventListener('eq:consent'");
        all.Should().Contain("googletagmanager.com/gtm.js?id='+i");
        // And the installer declaration still arms IAnalytics: pushes land in the dataLayer array,
        // which the container replays when it finally loads.
        all.Should().Contain("window.__EQ_ANALYTICS__={dataLayer:\"dataLayer\"}");
    }

    /// <summary>#1294: an app whose visitors are asked nothing says so, and the container loads on every
    /// page as it did before consent was the default.</summary>
    [Fact]
    public void WithoutConsent_TheContainerLoadsUnconditionally()
    {
        var all = string.Join("\n", HeadOf(gtm => gtm.RequireConsent = false));
        all.Should().NotContain("eq-consent");
        all.Should().NotContain("'consent','default'");
    }

    /// <summary>The installer's head script names the cookies the server reads, both of them, from
    /// <see cref="ConsentCookie"/> itself.</summary>
    [Fact]
    public void TheConsentCookie_IsTheOneTheServerReads()
    {
        var all = string.Join("\n", HeadOf());
        all.Should().Contain("\"" + ConsentCookie.Name + "\"").And.Contain("\"" + ConsentCookie.SecureName + "\"");
    }

    /// <summary>#1294: a denial after a grant turns every signal back to denied, and a grant turns on
    /// analytics alone unless the app names more.</summary>
    [Fact]
    public void ADenialTurnsTheSignalsBackOff_AndAGrantTurnsOnAnalyticsAlone()
    {
        var all = string.Join("\n", HeadOf());

        all.Should().Contain("else if(state==='denied')gtag('consent','update',{ad_storage:'denied',ad_user_data:'denied',ad_personalization:'denied',analytics_storage:'denied'})");
        all.Should().Contain("gtag('consent','update',{ad_storage:'denied',ad_user_data:'denied',ad_personalization:'denied',analytics_storage:'granted'})");
    }

    /// <summary>#1294: an app whose consent card asks for advertising names those signals, and a grant
    /// turns them on.</summary>
    [Fact]
    public void AnAppThatNamesTheAdvertisingSignals_GrantsThemOnAGrant()
    {
        var all = string.Join("\n", HeadOf(gtm => gtm.ConsentGrants = GtmConsentSignals.All));

        all.Should().Contain("gtag('consent','update',{ad_storage:'granted',ad_user_data:'granted',ad_personalization:'granted',analytics_storage:'granted'})");
    }

    /// <summary>#1294: a configured name is written by the JSON writer, so a line break or a quote in it
    /// stays inside its string.</summary>
    [Fact]
    public void AConfiguredNameStaysInsideItsString()
    {
        var all = string.Join("\n", HeadOf(gtm => gtm.DataLayerName = "a'b\u2028c</script>"));

        all.Should().NotContain("a'b").And.NotContain("\u2028").And.NotContain("c</script>");
    }
}
