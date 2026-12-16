using eQuantic.UI.Native.Hosting;
using FluentAssertions;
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
        var builder = PhotonApplication.CreateBuilder(["--Photon:Desktop:Width", "800"]);

        var build = () => builder.Build();

        build.Should().Throw<InvalidOperationException>().Which.Message
            .Should().Contain("Photon:Desktop").And.Contain("Eq:Photon:Desktop");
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
}
