using eQuantic.UI.Native.Hosting;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's settings live under <c>Eq:Photon</c> (#2375), and a <c>Photon</c> root left in an app's configuration
/// stops <c>Build()</c> naming the key to write. Before any window opens, because a key that is ignored is
/// not only a lost setting here but an instrument that hangs: <c>--Photon:MaxFrames</c> is how CI asks an app to
/// present its frames and exit, and an app that ignored it would stay open until the script's alarm.
/// </summary>
public class ARetiredConfigurationRootFailsTheBuildTests
{
    [Fact]
    public void APhotonKey_FailsBuild_NamingTheNewOne()
    {
        var builder = PhotonApplication.CreateBuilder(["--Photon:Width", "800"]);

        var build = () => builder.Build();

        build.Should().Throw<InvalidOperationException>().Which.Message
            .Should().Contain("Photon:Width").And.Contain("Eq:Photon:Width");
    }

    [Fact]
    public void EveryKeyThePhotonOptionsBound_IsRefusedUnderTheOldRoot()
    {
        // Derived from the options type, never listed: a member added to PhotonOptions is refused under the old root
        // the day it is added, and a refusal of a key the type never had would be an app's own key refused.
        var members = typeof(PhotonOptions).GetProperties().Where(property => property.SetMethod is { IsPublic: true })
            .Select(property => property.Name).ToList();
        members.Should().Contain(["MaxFrames", "ScreenshotPath", "Mode"]);

        foreach (var member in members)
        {
            var build = () => PhotonApplication.CreateBuilder([$"--Photon:{member}", "1"]).Build();
            build.Should().Throw<InvalidOperationException>(member).Which.Message.Should().Contain($"Eq:Photon:{member}");
        }
    }

    [Fact]
    public void AnAppsOwnPhotonSection_StartsFine_ItIsNotTheSdks()
    {
        // Photon is a product name that is not ours (Exit Games' networking SDK is one): an app's own section of that
        // name, read by its own code, is not a key the SDK ever bound and is neither refused nor moved.
        var app = PhotonApplication.CreateBuilder(["--Photon:AppId", "my-app-id", "--Photon:Region:Name", "eu"]).Build();

        app.Configuration["Photon:AppId"].Should().Be("my-app-id", "the app's own reader still finds its own key");
    }

    [Fact]
    public void TheOldMaxFramesInstrumentKey_IsRefusedAtOnce()
    {
        var build = () => PhotonApplication.CreateBuilder(["--Photon:MaxFrames", "120"]).Build();

        build.Should().Throw<InvalidOperationException>().Which.Message.Should().Contain("Eq:Photon:MaxFrames");
    }

    [Fact]
    public void TheNewRoot_Builds_AndIsRead()
    {
        var app = PhotonApplication.CreateBuilder(["--Eq:Photon:MaxFrames", "120"]).Build();

        app.Options.MaxFrames.Should().Be(120);
    }

    [Fact]
    public void TheSectionName_IsUnderTheOneRoot() => PhotonOptions.SectionName.Should().Be("Eq:Photon");

    /// <summary>An options type with a nested one, a list and a get-only member of a complex type, as a future
    /// <c>PhotonOptions</c> may hold: the binder walks into each of them, so a key under any of them was bound.</summary>
    private sealed class OptionsWithNestedTypes
    {
        public string Title { get; set; } = "";

        public NestedOptions Desktop { get; } = new();

        public List<string> Tags { get; } = [];

        public Dictionary<string, string> Extras { get; } = [];

        public string ComputedAlone => Title;
    }

    private sealed class NestedOptions
    {
        public int Width { get; set; }
    }

    [Theory]
    [InlineData("Title", true)]
    [InlineData("Desktop", true)]
    [InlineData("Tags", true)]
    [InlineData("Extras", true)]
    [InlineData("ComputedAlone", false)]
    [InlineData("AppId", false)]
    public void TheMembersABinderWalksInto_AreBound_EvenWithoutASetter(string key, bool refused)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [$"Photon:{key}"] = "x" }).Build();
        var check = new RetiredConfigurationRootCheck(configuration, typeof(OptionsWithNestedTypes));

        var refuse = () => check.Refuse();

        if (refused) refuse.Should().Throw<InvalidOperationException>().Which.Message.Should().Contain($"Eq:Photon:{key}");
        else refuse.Should().NotThrow();
    }
}
