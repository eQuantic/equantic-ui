using System.Xml.Linq;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A package of write-once C# is handed to eqc as a project the app references is (#2207): the SDK finds its marker,
/// <c>EqSourceLibrary.marker</c>, at the root of the package's <c>tools/source</c>, as it finds an icon pack's, and
/// lists the package with the assembly MSBuild resolved for it and the marker in place of the project file it has none
/// of. Beside the source tree, one of the SDK's own projects whose directory holds the marker is kept in the list,
/// where every other project under the SDK's root is the runtime's.
/// <para>
/// The case runs the target that reads what the build resolved and the one that writes what eqc is handed, both
/// taken from the <c>Sdk.targets</c> that ships, in a real MSBuild, and reads the list back as eqc does.
/// </para>
/// </summary>
public class ASourceLibraryIsHandedToEqcTests
{
    private const string Marker = "EqSourceLibrary.marker";

    /// <summary>The probe: the inputs the shipped targets read, the targets they depend on standing in empty, and the
    /// two targets as <c>Sdk.targets</c> ships them.</summary>
    private static string Project(bool devMode, string sdkRoot, IEnumerable<XElement> references, string? nullable = null) => new XDocument(new XElement("Project",
        new XElement("PropertyGroup",
            new XElement("EqEnableCompilation", "true"),
            new XElement("IntermediateOutputPath", "obj/"),
            new XElement("EqOutputPath", "wwwroot/_equantic/"),
            new XElement("ProjectAssetsFile", "$(MSBuildProjectDirectory)/obj/project.assets.json"),
            // The component library's strings, where its package puts them: the target stops where they are not.
            new XElement("PkgeQuantic_UI_Components", "$(MSBuildProjectDirectory)/components"),
            // And the runtime's set, which the target hands eqc the manifest of (#2196).
            new XElement("PkgeQuantic_UI_Server", "$(MSBuildProjectDirectory)/server"),
            nullable is null ? null : new XElement("Nullable", nullable),
            devMode ? new XElement("_EqSourceTree", "true") : null,
            devMode ? new XElement("_DevRootDir", sdkRoot) : null),
        new XElement("ItemGroup", references),
        new XElement("Target", new XAttribute("Name", "ResolveReferences")),
        new XElement("Target", new XAttribute("Name", "FindReferenceAssembliesForReferences")),
        new XElement("Target", new XAttribute("Name", "AddImplicitDefineConstants")),
        new XElement("Target", new XAttribute("Name", "GenerateGlobalUsings")),
        new XElement("Target", new XAttribute("Name", "ResolveBunPath")),
        new XElement(Target(Shipped("eQuantic.UI.Sdk"), "_EqCompilerInputs")),
        new XElement(Target(Shipped("eQuantic.UI.Sdk"), "_EqCompilerArguments")))).ToString();

    private static XElement Resolved(string assembly, string? project = null) =>
        new("ReferencePathWithRefAssemblies", new XAttribute("Include", assembly),
            project is null ? null : new XElement("MSBuildSourceProjectFile", project));

    private static void Touch(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }

    [Fact]
    public void APackageWithAMarker_IsListedWithItsMarkerInPlaceOfAProjectFile()
    {
        var directory = Directory.CreateTempSubdirectory("eq-source-library-").FullName;
        try
        {
            var packages = Path.Combine(directory, "packages");
            var vendor = Path.Combine(packages, "vendor", "1.0.0");
            var reference = Path.Combine(packages, "refonly", "2.0.0");
            var plain = Path.Combine(packages, "plain", "1.0.0");
            Touch(Path.Combine(vendor, "tools", "source", Marker));
            Touch(Path.Combine(reference, "tools", "source", Marker));
            // A package with no marker, and a framework's reference assembly: neither is a source library.
            Touch(Path.Combine(plain, "lib", "net10.0", "Plain.dll"));
            Directory.CreateDirectory(Path.Combine(directory, "components", "tools", "strings"));
            Directory.CreateDirectory(Path.Combine(directory, "server", "tools", "runtime"));
            File.WriteAllText(Path.Combine(directory, "server", "tools", "runtime", "runtime.modules.json"), "{}");

            var probe = Path.Combine(directory, "probe.proj");
            File.WriteAllText(probe, Project(devMode: false, sdkRoot: "", [
                Resolved(Path.Combine(vendor, "lib", "net10.0", "Vendor.dll")),
                // The assembly MSBuild resolves is a reference assembly where the package ships one.
                Resolved(Path.Combine(reference, "ref", "net10.0", "RefOnly.dll")),
                Resolved(Path.Combine(plain, "lib", "net10.0", "Plain.dll")),
                Resolved(Path.Combine(directory, "dotnet", "packs", "ref", "net10.0", "System.Runtime.dll")),
            ]));
            Dotnet(null, null, "msbuild", probe, "-t:_EqCompilerArguments", "-nologo", "-v:m");

            File.ReadAllLines(Path.Combine(directory, "obj", "equantic.projects.txt")).Should().Equal(
                [
                    Path.Combine(vendor, "lib", "net10.0", "Vendor.dll"), Path.Combine(vendor, "tools", "source", Marker),
                    Path.Combine(reference, "ref", "net10.0", "RefOnly.dll"), Path.Combine(reference, "tools", "source", Marker),
                ],
                "a package that carries its sources is two lines, its assembly and its marker, as a project is");
            File.ReadAllLines(Path.Combine(directory, "obj", "equantic.eqc.rsp")).Should().Contain("--projects").And.Contain("--project-assets",
                "the restore graph names the package too, and eqc stops on projects handed with none");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>The app's own <c>Nullable</c> is a line of the sources eqc is handed, as its <c>DefineConstants</c> is, and an empty one
    /// where its project sets none (#3321): eqc reads that as C# does, annotations off, and refuses a list with no such line.</summary>
    [Theory]
    [InlineData(null, "nullable:")]
    [InlineData("disable", "nullable: disable")]
    [InlineData("enable", "nullable: enable")]
    public void TheAppsNullable_IsHandedBesideItsSymbols(string? nullable, string line)
    {
        var directory = Directory.CreateTempSubdirectory("eq-app-nullable-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(directory, "components", "tools", "strings"));
            Directory.CreateDirectory(Path.Combine(directory, "server", "tools", "runtime"));
            File.WriteAllText(Path.Combine(directory, "server", "tools", "runtime", "runtime.modules.json"), "{}");
            var probe = Path.Combine(directory, "probe.proj");
            File.WriteAllText(probe, Project(devMode: false, sdkRoot: "", [], nullable));
            Dotnet(null, null, "msbuild", probe, "-t:_EqCompilerArguments", "-nologo", "-v:m");

            var lines = File.ReadAllLines(Path.Combine(directory, "obj", "equantic.sources.txt"));
            lines.Should().HaveCount(3, "it compiles no file");
            lines[0].Should().StartWith("app: ");
            lines[1].Should().StartWith("symbols: ");
            // MSBuild drops the space an item ends with.
            lines[2].TrimEnd().Should().Be(line);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Beside the source tree an app references the SDK's own projects in place of packages and the runtime provides
    /// them, so each is left out of the list; one that holds the marker is the package's source tree, and stays. A
    /// project of the app's own is kept as it always was, and an icon pack left out whatever else it holds.
    /// </summary>
    [Fact]
    public void BesideTheSourceTree_AProjectOfTheSdkWithTheMarkerIsKept_AndTheRestOfTheSdkIsNot()
    {
        var directory = Directory.CreateTempSubdirectory("eq-source-library-").FullName;
        try
        {
            var sdk = Path.Combine(directory, "sdk") + Path.DirectorySeparatorChar;
            string Csproj(string root, string name) => Path.Combine(root, name, name + ".csproj");
            var formulas = Csproj(sdk, "eQuantic.UI.Sheet.Formulas");
            var sheet = Csproj(sdk, "eQuantic.UI.Sheet");
            var lucide = Csproj(sdk, "eQuantic.UI.Lucide");
            var common = Csproj(Path.Combine(directory, "libraries"), "Common");
            Touch(Path.Combine(sdk, "eQuantic.UI.Sheet.Formulas", Marker));
            Touch(Path.Combine(sdk, "eQuantic.UI.Lucide", "EqIconPack.marker"));
            Directory.CreateDirectory(Path.Combine(directory, "components", "tools", "strings"));
            Directory.CreateDirectory(Path.Combine(directory, "server", "tools", "runtime"));
            File.WriteAllText(Path.Combine(directory, "server", "tools", "runtime", "runtime.modules.json"), "{}");

            string Dll(string project) => Path.Combine(Path.GetDirectoryName(project)!, "bin", Path.GetFileNameWithoutExtension(project) + ".dll");
            var probe = Path.Combine(directory, "probe.proj");
            File.WriteAllText(probe, Project(devMode: true, sdkRoot: sdk, [
                Resolved(Dll(formulas), formulas), Resolved(Dll(sheet), sheet), Resolved(Dll(lucide), lucide), Resolved(Dll(common), common),
            ]));
            Dotnet(null, null, "msbuild", probe, "-t:_EqCompilerArguments", "-nologo", "-v:m");

            File.ReadAllLines(Path.Combine(directory, "obj", "equantic.projects.txt")).Should().Equal(
                [Dll(formulas), formulas, Dll(common), common],
                "the formula package's project is compiled with the app, the engine's and the icon pack's are not, and the app's own is");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
