extern alias PhotonGenerators;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Xml.Linq;
using eQuantic.UI.Generators;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every project the app references gets its components' factories, wherever it comes in the list (#1803).
/// <para>
/// A real site's app referenced six projects, and only the first one's components got factories: the SDK
/// handed the generator their names joined with <c>;</c> in a compiler-visible property, and an analyzer
/// config ends a value at <c>;</c> or <c>#</c>, reading the rest as a comment. The generator read one name.
/// The unit tests handed the generator the list through a fake options provider, which cuts nothing, and the
/// shared library sample's project with components comes first, so nothing failed.
/// </para>
/// <para>
/// These build real projects with the SDK's own target, taken from the <c>Sdk.targets</c> that ships, and
/// with everything its <c>Sdk.props</c> makes compiler-visible, with the generator as the analyzer the
/// compiler runs: what reaches the generator is what MSBuild and the compiler hand it. And they build it as each SDK
/// does, the web one and the native one, with that SDK's own wiring and assembly: a Photon app had no factory for a
/// component of its own, nor for a library's (#2744).
/// </para>
/// </summary>
public class ReferencedProjectFactoriesBuildTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(4);

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    private const string Web = "eQuantic.UI.Sdk";
    private const string Photon = "eQuantic.UI.Sdk.Native";

    /// <summary>The assembly <paramref name="sdk"/> hands an app's compiler as the analyzer that writes its surface.</summary>
    private static string GeneratorOf(string sdk) => sdk == Web
        ? typeof(AppFactorySurfaceGenerator).Assembly.Location
        : typeof(PhotonGenerators::eQuantic.UI.Generators.AppFactorySurfaceGenerator).Assembly.Location;

    /// <summary>What the SDK hands the factory surface's generator: its target, and the props' compiler-visible properties.</summary>
    private static IEnumerable<XElement> ShippedFactoryWiring(string sdkProject)
    {
        var sdk = Path.Combine(RepoRoot(), "src", sdkProject, "Sdk");
        var visible = XDocument.Load(Path.Combine(sdk, "Sdk.props")).Descendants("CompilerVisibleProperty")
            .Select(property => new XElement(property))
            .ToList();
        if (visible.Count > 0) yield return new XElement("ItemGroup", visible);
        var target = XDocument.Load(Path.Combine(sdk, "Sdk.targets")).Root!.Elements("Target")
            .Single(t => (string?)t.Attribute("Name") == "_EqFactoryReferences");
        yield return new XElement(target);
    }

    private static XElement Reference(Type type) =>
        new("Reference", new XAttribute("Include", type.Assembly.GetName().Name!),
            new XElement("HintPath", type.Assembly.Location));

    private static void Library(string dir, string name, string? assemblyName, string source)
    {
        Directory.CreateDirectory(Path.Combine(dir, name));
        File.WriteAllText(Path.Combine(dir, name, "Code.cs"), source);
        new XDocument(new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement("PropertyGroup",
                new XElement("TargetFramework", "net10.0"),
                new XElement("Nullable", "enable"),
                assemblyName is null ? null : new XElement("AssemblyName", assemblyName)),
            new XElement("ItemGroup", Reference(typeof(eQuantic.UI.Primitives.VisualNode)))))
            .Save(Path.Combine(dir, name, name + ".csproj"));
    }

    /// <summary>
    /// A library with no components (<c>Domain</c>), one with a component (<c>Lib</c>), and an app that references
    /// both and composes the component by its factory, beside one of its own and the form of its own model. Both orders
    /// a list could take, by name and by declaration, put <c>Domain</c> first.
    /// </summary>
    private static string Solution(string sdk, string? libAssemblyName = null, bool factories = true)
    {
        var dir = Path.Combine(Path.GetTempPath(), "eq-factories-" + Guid.NewGuid().ToString("n")[..12]);
        Library(dir, "Domain", null, """
            namespace Domain;

            public sealed record Order(string Id);
            """);
        Library(dir, "Lib", libAssemblyName, """
            using eQuantic.UI.Primitives;

            namespace Lib.Sections;

            public sealed class Seal(float size = 32) : StatelessComponent
            {
                public float Size { get; } = size;
                public override VisualNode Build(ComponentContext context) => new Text("seal " + Size);
            }
            """);
        Directory.CreateDirectory(Path.Combine(dir, "App"));
        File.WriteAllText(Path.Combine(dir, "App", "Shell.cs"), $$"""
            using eQuantic.UI.Primitives;

            namespace App.Sections;

            public sealed class Shell : StatelessComponent
            {
                private readonly FormController _contact = ContactForm.Create();

                public override VisualNode Build(ComponentContext context)
                {
                    var column = new Column();
                    column.Add({{(factories ? "" : "new Lib.Sections.")}}Seal(24));
                    column.Add({{(factories ? "" : "new App.Parts.")}}Tag(_contact.Fields[0].Name));
                    return column;
                }
            }

            [FormModel]
            public partial record Contact
            {
                [System.ComponentModel.DataAnnotations.Required]
                public string Name { get; init; } = "";
            }
            """);
        File.WriteAllText(Path.Combine(dir, "App", "Tag.cs"), """
            using eQuantic.UI.Primitives;

            namespace App.Parts;

            public sealed class Tag(string text) : StatelessComponent
            {
                public string Text { get; } = text;
                public override VisualNode Build(ComponentContext context) => new Text(Text);
            }
            """);
        new XDocument(new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement("PropertyGroup",
                new XElement("TargetFramework", "net10.0"),
                new XElement("Nullable", "enable"),
                factories ? null : new XElement("EqGenerateFactorySurface", "false"),
                new XElement("EmitCompilerGeneratedFiles", "true")),
            new XElement("ItemGroup",
                new XElement("ProjectReference", new XAttribute("Include", "../Domain/Domain.csproj")),
                new XElement("ProjectReference", new XAttribute("Include", "../Lib/Lib.csproj")),
                Reference(typeof(eQuantic.UI.Primitives.VisualNode)),
                new XElement("Analyzer", new XAttribute("Include", GeneratorOf(sdk)))),
            ShippedFactoryWiring(sdk)))
            .Save(Path.Combine(dir, "App", "App.csproj"));
        return dir;
    }

    /// <summary>What a generator of <paramref name="sdk"/>'s assembly wrote for the app, or the path it would have written it to.</summary>
    private static string Written(string dir, string sdk, string generator, string file) => Path.Combine(dir, "App", "obj", "Debug", "net10.0",
        "generated", Path.GetFileNameWithoutExtension(GeneratorOf(sdk)), "eQuantic.UI.Generators." + generator, file);

    private static string Surface(string dir, string sdk) =>
        File.ReadAllText(Written(dir, sdk, nameof(AppFactorySurfaceGenerator), "AppUI.g.cs"));

    private static void Build(string dir)
    {
        var (built, output, error) = ChildProcess.Dotnet(
            ["build", Path.Combine(dir, "App", "App.csproj"), "-nologo"], Deadline, RepoRoot());
        built.Should().Be(0, "the page composes a component of the second project by its factory\n" + output + error);
    }

    private static void Delete(string dir)
    {
        try { Directory.Delete(dir, recursive: true); } catch (IOException) { /* a temp dir */ }
    }

    [Theory]
    [InlineData(Web)]
    [InlineData(Photon)]
    public void AProjectThatIsNotTheFirstReferenced_GetsItsComponentsFactories(string sdk)
    {
        var dir = Solution(sdk);
        try
        {
            Build(dir);
            Surface(dir, sdk).Should().Contain(
                "public static global::Lib.Sections.Seal Seal(float size = 32f, string? key = null) => new global::Lib.Sections.Seal(size) { Key = key };")
                .And.Contain("public static global::App.Parts.Tag Tag(string text, string? key = null)", "the app's own component is composed the same way");
        }
        finally
        {
            Delete(dir);
        }
    }

    /// <summary>
    /// A character an analyzer config value cannot hold, in an assembly's name, cuts nothing either: the names
    /// reach the generator as the lines of a file the compiler is handed, never through a value.
    /// </summary>
    [Theory]
    [InlineData(Web)]
    [InlineData(Photon)]
    public void AnAssemblyNamedWithACharacterAnAnalyzerConfigCuts_GetsItsComponentsFactories(string sdk)
    {
        var dir = Solution(sdk, libAssemblyName: "Brand#Lib");
        try
        {
            Build(dir);
            Surface(dir, sdk).Should().Contain("public static global::Lib.Sections.Seal Seal(float size = 32f, string? key = null)");
        }
        finally
        {
            Delete(dir);
        }
    }

    /// <summary>
    /// An app that composes with <c>new</c> says so in its project, and loses the factories alone: the assembly the SDK
    /// hands its compiler writes more than the surface, the form of its own model here (#2744).
    /// </summary>
    [Theory]
    [InlineData(Web)]
    [InlineData(Photon)]
    public void AnAppThatTurnsTheFactoriesOff_KeepsWhatTheSameAssemblyWritesBesides(string sdk)
    {
        var dir = Solution(sdk, factories: false);
        try
        {
            Build(dir);
            File.Exists(Written(dir, sdk, nameof(AppFactorySurfaceGenerator), "AppUI.g.cs")).Should().BeFalse();
            File.Exists(Written(dir, sdk, nameof(FormModelGenerator), "ContactForm.g.cs")).Should().BeTrue();
        }
        finally
        {
            Delete(dir);
        }
    }

    /// <summary>
    /// The compilation an editor and <c>dotnet watch</c> load comes from a design-time build of <c>Compile</c>
    /// alone: the list is among its additional files there too, or an editor marks the factory's call red
    /// in a page that builds.
    /// </summary>
    [Theory]
    [InlineData(Web)]
    [InlineData(Photon)]
    public void ADesignTimeBuild_HandsTheCompilerTheList(string sdk)
    {
        var dir = Solution(sdk);
        try
        {
            var project = Path.Combine(dir, "App", "App.csproj");
            var (restored, restoreOutput, restoreError) = ChildProcess.Dotnet(["restore", project, "-nologo"], Deadline, RepoRoot());
            restored.Should().Be(0, restoreOutput + restoreError);
            var (built, output, error) = ChildProcess.Dotnet(
                ["msbuild", project, "-nologo", "-t:Compile", "-p:DesignTimeBuild=true", "-p:SkipCompilerExecution=true",
                 "-p:ProvideCommandLineArgs=true", "-getItem:AdditionalFiles"], Deadline, RepoRoot());
            built.Should().Be(0, output + error);
            using var items = JsonDocument.Parse(output);
            var list = items.RootElement.GetProperty("Items").GetProperty("AdditionalFiles").EnumerateArray()
                .Select(item => item.GetProperty("FullPath").GetString()!)
                .Single(path => Path.GetFileName(path) == "equantic.factory-projects.txt");
            File.ReadAllLines(list).Should().BeEquivalentTo(["Domain", "Lib"]);
        }
        finally
        {
            Delete(dir);
        }
    }
}
