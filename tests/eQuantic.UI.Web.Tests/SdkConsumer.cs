using System.Runtime.CompilerServices;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An app that uses one of the two SDKs the way a package delivers it: a throwaway copy of the SDK's
/// folder as <c>Sdk/</c> beside the package's nuspec at <see cref="PackageVersion"/>, and a project that
/// imports it around a body the case writes. Asked of MSBuild, never of the XML.
/// <para>
/// Beside the source tree there is no nuspec and the packages are projects; here there is a nuspec, so
/// the SDK reads its own version from it and decides it is no source tree, which is what a consumer's
/// build sees.
/// </para>
/// </summary>
internal sealed class SdkConsumer : IDisposable
{
    public const string PackageVersion = "9.9.9-preview.1";

    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(3);

    private readonly string _root;

    /// <summary>The project's path.</summary>
    public string Project { get; }

    /// <param name="sdk">The SDK's project: <c>eQuantic.UI.Sdk</c> or <c>eQuantic.UI.Sdk.Native</c>.</param>
    /// <param name="properties">Written into the project's property group, after Sdk.props.</param>
    /// <param name="items">Written into an item group of its own, after Sdk.props.</param>
    /// <param name="nuspec">Whether the package has its nuspec: without one the SDK has no version of its own.</param>
    /// <param name="beside">Files written beside the project (a nuget.config, a Directory.Packages.props).</param>
    public SdkConsumer(string sdk, string properties = "", string items = "", IEnumerable<(string File, string Text)>? beside = null, bool nuspec = true)
    {
        _root = Path.Combine(Path.GetTempPath(), "eq-sdk-consumer-" + Guid.NewGuid().ToString("n")[..12]);
        var package = Path.Combine(_root, "package");
        Directory.CreateDirectory(Path.Combine(package, "Sdk"));
        foreach (var file in Directory.GetFiles(Path.Combine(RepoRoot(), "src", sdk, "Sdk")))
            File.Copy(file, Path.Combine(package, "Sdk", Path.GetFileName(file)));
        if (nuspec)
            File.WriteAllText(Path.Combine(package, sdk.ToLowerInvariant() + ".nuspec"),
                $"""<?xml version="1.0"?><package><metadata><id>{sdk}</id><version>{PackageVersion}</version></metadata></package>""");

        var app = Path.Combine(_root, "app");
        Directory.CreateDirectory(app);
        Project = Path.Combine(app, "App.csproj");
        File.WriteAllText(Project, $"""
            <Project>
                <Import Project="{Path.Combine(package, "Sdk", "Sdk.props")}" />
                <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <ApplicationId>tech.equantic.eval</ApplicationId>
                    <ApplicationTitle>Eval</ApplicationTitle>
                    {properties}
                </PropertyGroup>
                <ItemGroup>
                    {items}
                </ItemGroup>
                <Import Project="{Path.Combine(package, "Sdk", "Sdk.targets")}" />
            </Project>
            """);
        foreach (var (file, text) in beside ?? [])
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(app, file))!);
            File.WriteAllText(Path.Combine(app, file), text);
        }
    }

    /// <summary><c>dotnet msbuild</c> over the project, from the repository, so the child takes the SDK
    /// its <c>global.json</c> pins.</summary>
    public (int ExitCode, string Output) Msbuild(IReadOnlyDictionary<string, string>? environment = null, params string[] arguments)
    {
        var (exitCode, output, error) = ChildProcess.Dotnet(
            ["msbuild", Project, "-nologo", .. arguments], Deadline, RepoRoot(), environment);
        return (exitCode, output + error);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch (IOException) { /* a temp dir */ }
    }

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
}
