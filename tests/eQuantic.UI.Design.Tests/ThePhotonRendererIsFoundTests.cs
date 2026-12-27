using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// Where the engine finds the renderer it starts (#2587): the host's option, then the layout the package leaves in a
/// consuming app's output, then the one the stdio host has. <c>scripts/check-design-engine-package.sh</c> proves the
/// package leaves that layout; this holds which place wins.
/// </summary>
public sealed class ThePhotonRendererIsFoundTests : IDisposable
{
    private readonly string _engine = Directory.CreateTempSubdirectory("eq-renderer-engine-").FullName;
    private readonly string _app = Directory.CreateTempSubdirectory("eq-renderer-app-").FullName;

    public void Dispose()
    {
        Directory.Delete(_engine, recursive: true);
        Directory.Delete(_app, recursive: true);
    }

    private string Assembly => Path.Combine(_engine, "eQuantic.UI.Design.dll");

    private static string Put(params string[] parts)
    {
        var path = Path.Combine(parts);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
        return path;
    }

    [Fact]
    public void TheHostsOption_Wins()
    {
        Put(_engine, "eqphoton", "eqphoton.dll");

        PhotonRendererLocation.Find("/elsewhere/eqphoton.dll", Assembly, _app).Should().Be("/elsewhere/eqphoton.dll");
    }

    [Fact]
    public void ThePackagesFolder_WinsOverTheOneBesideTheEngine()
    {
        var beside = Put(_engine, "eqphoton.dll");
        PhotonRendererLocation.Find(null, Assembly, _app).Should().Be(beside);

        var packaged = Put(_engine, "eqphoton", "eqphoton.dll");
        PhotonRendererLocation.Find(null, Assembly, _app).Should().Be(packaged);
    }

    [Fact]
    public void TheAppsDirectory_IsReadOnlyWhenTheEngineIsBundled()
    {
        var apps = Put(_app, "eqphoton", "eqphoton.dll");

        PhotonRendererLocation.Find(null, Assembly, _app).Should().NotBe(apps, "a server's directory is not the engine's");
        PhotonRendererLocation.Find(null, "", _app).Should().Be(apps, "a bundled assembly has no location of its own");
    }

    [Fact]
    public void ARendererThatIsNotThere_IsARefusalNamingWhereItWasLookedFor()
    {
        using var probe = new ProbeProject();
        var missing = Path.Combine(_app, "eqphoton.dll");
        var session = new DesignSession(Microsoft.Extensions.Options.Options.Create(
            new DesignEngineOptions { AllowAnyPath = true, PhotonRenderer = missing }));
        session.Initialize(probe.Directory, probe.RefsFile, generatedDir: null);

        var frame = session.RenderNative(probe.Page, ProbeProject.Source, 100, 100, density: null);

        frame.Success.Should().BeFalse();
        frame.Reason.Should().Contain(missing);
    }
}
