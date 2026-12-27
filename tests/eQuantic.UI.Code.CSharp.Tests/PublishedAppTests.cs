using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>
/// The service in an app that leaves the .NET of the machine: published trimmed, in a single file, or carrying its own. Roslyn finds
/// its services by reflection, so what a trimmer takes away is not a build that fails: it is a list that does not open, and an app that
/// carries its .NET has it in one folder with what is its own. The app is made here as a developer makes theirs, run, and read.
/// </summary>
public sealed class PublishedAppTests : IDisposable
{
    private const string Asks = """
        using eQuantic.UI.Code;
        using eQuantic.UI.Code.CSharp;

        Console.WriteLine("not .NET's: " + string.Join(' ', CSharpProjectSettings.FrameworkReferences.Select(path => Path.GetFileNameWithoutExtension(path)!)
            .Where(name => name == "App" || name.StartsWith("eQuantic") || name.StartsWith("Microsoft.CodeAnalysis") || name.StartsWith("System.Composition"))));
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

    private static readonly string[] Documented =
    [
        "not .NET's: ",
        "int string.Length { get; } | Gets the number of characters in the current string object. | ",
        "class System.Collections.Generic.List<T> | Represents a strongly typed list of objects that can be accessed by index. Provides methods to search, sort, and manipulate lists. | ",
        "string? object.ToString() | Returns a string that represents the current object. | True",
    ];

    private readonly string _root = Directory.CreateTempSubdirectory("eq-published-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string Repository([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    /// <summary>The app, made by <paramref name="command"/> with <paramref name="properties"/> in its project.</summary>
    /// <returns>The folder it was written to.</returns>
    private string Made(string command, string properties)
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
                {properties}
              </PropertyGroup>
              <ItemGroup>
                {roslyn}
                {string.Concat(own.Select(name => $"""<Reference Include="{Path.Combine(AppContext.BaseDirectory, name + ".dll")}" />"""))}
              </ItemGroup>
              <Import Project="{Path.Combine(package, "buildTransitive", "eQuantic.UI.Code.CSharp.targets")}" />
            </Project>
            """);

        var output = Path.Combine(_root, "made");
        var (exitCode, said, error) = ChildProcess.Dotnet(
            [command, Path.Combine(_root, "App.csproj"), "-c", "Release", "-r", RuntimeInformation.RuntimeIdentifier, "-o", output, "-nologo", "-v:q"],
            TimeSpan.FromMinutes(10), Repository());
        exitCode.Should().Be(0, said + error);
        return output;
    }

    /// <summary>What the app says, with no .NET to be found but its own.</summary>
    private string[] Said(string output)
    {
        var app = Path.Combine(output, OperatingSystem.IsWindows() ? "App.exe" : "App");
        var ran = ChildProcess.Run(app, [], TimeSpan.FromMinutes(1), output,
            new Dictionary<string, string?> { ["DOTNET_ROOT"] = output, ["DOTNET_BUNDLE_EXTRACT_BASE_DIR"] = Path.Combine(_root, "extracted") });
        ran.Error.Should().BeEmpty();
        return ran.Output.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
    }

    /// <summary>In a single file, and in one that extracts itself, whose folder of assemblies is not the one it was published to.</summary>
    [Theory]
    [InlineData("<PublishTrimmed>true</PublishTrimmed>")]
    [InlineData("<SelfContained>true</SelfContained><IncludeAllContentForSelfExtract>true</IncludeAllContentForSelfExtract>")]
    public void AnAppPublishedInASingleFile_CompletesWithTheFrameworksDocumentation(string properties)
    {
        var output = Made("publish", "<PublishSingleFile>true</PublishSingleFile>" + properties);

        Directory.GetFiles(output, "*.dll").Should().BeEmpty("the app is one file");
        Said(output).Should().Equal(Documented);
    }

    /// <summary>From its build, and from one that never saw the package's targets, whose project has the .NET the app carries and
    /// nothing of the app's.</summary>
    [Fact]
    public void AnAppThatCarriesItsNet_CompletesFromItsBuild()
    {
        var output = Made("build", "<SelfContained>true</SelfContained>");
        File.Exists(Path.Combine(output, "System.Private.CoreLib.dll")).Should().BeTrue("the app carries its .NET");
        Said(output).Should().Equal(Documented);

        Directory.Delete(Path.Combine(output, "csharp-references"), recursive: true);
        Said(output).Should().Equal(Documented[0], "int string.Length { get; } |  | ", "class System.Collections.Generic.List<T> |  | ", "string? object.ToString() |  | True");
    }

    [Fact]
    public void TheFolderBesideAPublishedApp_IsWhereItsReferencesAre()
    {
        FrameworkAssemblies.Published(null).Should().BeNull();
        FrameworkAssemblies.Published(_root).Should().BeNull();
        var folder = Directory.CreateDirectory(Path.Combine(_root, "csharp-references")).FullName;
        FrameworkAssemblies.Published(_root).Should().BeNull("an empty folder is no framework");
        File.WriteAllText(Path.Combine(folder, "System.Runtime.dll"), "");
        FrameworkAssemblies.Published(_root).Should().Be(folder);
    }
}
