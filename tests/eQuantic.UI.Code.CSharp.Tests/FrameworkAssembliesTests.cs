using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>Where the references of a project that names none come from.</summary>
public sealed class FrameworkAssembliesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("eq-dotnet-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Runtime(string version, params string[] packs)
    {
        foreach (var pack in packs)
        {
            var framework = "net" + string.Join('.', pack.Split('.')[..2]);
            Directory.CreateDirectory(Path.Combine(_root, "packs", "Microsoft.NETCore.App.Ref", pack, "ref", framework));
        }
        return Directory.CreateDirectory(Path.Combine(_root, "shared", "Microsoft.NETCore.App", version)).FullName;
    }

    private static string? VersionOf(string? pack) => pack is null ? null : Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(pack)));

    [Theory]
    [InlineData("10.0.3", "10.0.3", "10.0.1", "10.0.3", "10.0.7")]
    [InlineData("10.0.3", "10.0.10", "10.0.2", "10.0.10", "9.0.9")]
    [InlineData("10.0.0-rc.1", "10.0.0-rc.1", "10.0.0", "10.0.0-rc.1")]
    [InlineData("10.0.5", "10.0.0", "10.0.0-rc.1", "10.0.0")]
    [InlineData("10.0.3", null, "9.0.3", "11.0.0")]
    public void ThePackIsTheRuntimesOwn_OrTheNewestOfItsSurface(string runtime, string? expected, params string[] packs) =>
        VersionOf(FrameworkAssemblies.Pack(Runtime(runtime, packs))).Should().Be(expected);

    [Fact]
    public void WithNoSdk_TheRuntimesOwnAssembliesAreReferenced()
    {
        FrameworkAssemblies.Pack(Runtime("10.0.3")).Should().BeNull();
        FrameworkAssemblies.Pack(Directory.CreateDirectory(Path.Combine(_root, "MyApp")).FullName).Should().BeNull("an app that carries its runtime");

        var runtime = Path.TrimEndingDirectorySeparator(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory());
        FrameworkAssemblies.Trusted(runtime).Select(path => Path.GetFileName(path)).Should()
            .Contain(["System.Private.CoreLib.dll", "System.Runtime.dll", "System.Linq.dll"])
            .And.NotContain(name => name.StartsWith("eQuantic", StringComparison.Ordinal), "an app's own assemblies are not .NET's");
    }

    /// <summary>In an app that carries its .NET one folder has both, and the list its build writes says which is which.</summary>
    [Fact]
    public void TheAssembliesOfTheNetAnAppCarries_AreThoseItsBuildSaysAreOfIt()
    {
        FrameworkAssemblies.Carried(_root).Should().BeEmpty();
        File.WriteAllText(Path.Combine(_root, "App.deps.json"), """
            {
              "targets": {
                ".NETCoreApp,Version=v10.0/osx-arm64": {
                  "App/1.0.0": { "runtime": { "App.dll": {} } },
                  "runtimepack.Microsoft.NETCore.App.Runtime.osx-arm64/10.0.9": {
                    "runtime": { "System.Linq.dll": { "assemblyVersion": "10.0.0.0" }, "System.Private.CoreLib.dll": {} },
                    "native": { "libcoreclr.dylib": {} }
                  },
                  "runtimepack.Microsoft.AspNetCore.App.Runtime.osx-arm64/10.0.9": { "runtime": { "Microsoft.AspNetCore.dll": {} } },
                  "System.Composition/10.0.1": {},
                  "System.Composition.Hosting/10.0.1": { "runtime": { "lib/net10.0/System.Composition.Hosting.dll": {} } }
                }
              }
            }
            """);

        FrameworkAssemblies.Carried(_root).Should().BeEquivalentTo("System.Linq.dll", "System.Private.CoreLib.dll");
    }

    /// <summary>The runtime's own assemblies are not laid out as a reference pack is (their types are in
    /// System.Private.CoreLib), and a project over them completes all the same.</summary>
    [Fact]
    public async Task AProjectOverTheRuntimesOwnAssemblies_Completes()
    {
        var runtime = Path.TrimEndingDirectorySeparator(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory());
        var project = new CSharpProject(new() { References = FrameworkAssemblies.Trusted(runtime) });

        (await project.File("P.cs").TypedAsync("class P { void M(List<string> l) { l.| } }")).Labels().Should().Contain(["Add", "Select<>"]);
    }
}
