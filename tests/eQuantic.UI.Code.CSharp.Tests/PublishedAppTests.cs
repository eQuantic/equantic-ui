using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>
/// The service in an app that was published trimmed and in a single file, which has no .NET installed beside it and none of its own
/// left whole. Roslyn finds its services by reflection, so what a trimmer takes away is not a build that fails: it is a
/// list that does not open. The app is published here as a developer publishes theirs, run, and read.
/// </summary>
public sealed class PublishedAppTests : IDisposable
{
    private const string Asks = """
        using eQuantic.UI.Code;
        using eQuantic.UI.Code.CSharp;

        var file = new CSharpProject().File("Program.cs");
        foreach (var (marked, label) in new[] { ("class P { void M(string s) { s.| } }", "Length"), ("class P { Lis| }", "List<>"), ("class P\n{\n    override ToS|\n}", "ToString()") })
        {
            var at = marked.IndexOf('|');
            var document = CodeDocument.FromText(marked.Remove(at, 1));
            var list = await file.CompleteAsync(document, document.PositionOf(at), new CodeCompletionContext(CodeCompletionTrigger.Invoked, CodeLanguages.CSharp), default);
            var item = await file.ResolveAsync(list.Items.Single(each => each.Label == label), default);
            Console.WriteLine($"{item.Detail} | {item.Documentation} | {item.Snippet?.Body.Contains("base.ToString()")}");
        }
        """;

    private readonly string _root = Directory.CreateTempSubdirectory("eq-published-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string Repository([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    [Fact]
    public void AnAppPublishedTrimmedInASingleFile_CompletesWithTheFrameworksDocumentation()
    {
        var package = Path.Combine(Repository(), "src", "eQuantic.UI.Code.CSharp");
        var roslyn = XDocument.Load(Path.Combine(package, "eQuantic.UI.Code.CSharp.csproj")).Descendants("PackageReference").Single();
        var own = new[] { "eQuantic.UI.Primitives", "eQuantic.UI.Code", "eQuantic.UI.Code.CSharp" };
        File.WriteAllText(Path.Combine(_root, "Program.cs"), Asks);
        File.WriteAllText(Path.Combine(_root, "App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <InvariantGlobalization>true</InvariantGlobalization>
                <PublishTrimmed>true</PublishTrimmed>
                <PublishSingleFile>true</PublishSingleFile>
              </PropertyGroup>
              <ItemGroup>
                {roslyn}
                {string.Concat(own.Select(name => $"""<Reference Include="{Path.Combine(AppContext.BaseDirectory, name + ".dll")}" />"""))}
              </ItemGroup>
              <Import Project="{Path.Combine(package, "buildTransitive", "eQuantic.UI.Code.CSharp.targets")}" />
            </Project>
            """);

        var output = Path.Combine(_root, "published");
        var (exitCode, said, error) = ChildProcess.Dotnet(
            ["publish", Path.Combine(_root, "App.csproj"), "-c", "Release", "-r", RuntimeInformation.RuntimeIdentifier, "-o", output, "-nologo", "-v:q"],
            TimeSpan.FromMinutes(10), Repository());
        exitCode.Should().Be(0, said + error);
        Directory.GetFiles(output, "*.dll").Should().BeEmpty("the app is one file");

        var app = Path.Combine(output, OperatingSystem.IsWindows() ? "App.exe" : "App");
        // No .NET to be found but its own.
        var ran = ChildProcess.Run(app, [], TimeSpan.FromMinutes(1), output, new Dictionary<string, string?> { ["DOTNET_ROOT"] = output });
        ran.Error.Should().BeEmpty();
        ran.Output.ReplaceLineEndings("\n").TrimEnd().Split('\n').Should().Equal(
            "int string.Length { get; } | Gets the number of characters in the current string object. | ",
            "class System.Collections.Generic.List<T> | Represents a strongly typed list of objects that can be accessed by index. Provides methods to search, sort, and manipulate lists. | ",
            "string? object.ToString() | Returns a string that represents the current object. | True");
    }

    [Fact]
    public void TheFolderBesideAPublishedApp_IsWhereItsReferencesAre()
    {
        FrameworkAssemblies.Published(_root).Should().BeNull();
        var folder = Directory.CreateDirectory(Path.Combine(_root, "csharp-references")).FullName;
        FrameworkAssemblies.Published(_root).Should().BeNull("an empty folder is no framework");
        File.WriteAllText(Path.Combine(folder, "System.Runtime.dll"), "");
        FrameworkAssemblies.Published(_root).Should().Be(folder);
    }
}
