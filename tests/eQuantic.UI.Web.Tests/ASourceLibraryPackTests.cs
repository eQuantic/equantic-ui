using System.IO.Compression;
using System.Text.Json;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A package of write-once C# packs its sources with a marker, <c>EqSourceLibrary.marker</c>, and an app's build reads
/// it (#2207). What a project's own compiler compiled is what the marker says, and the one question asks it of the
/// project: <c>Directory.Build.targets</c> reuses the SDK's own (<c>EqProjectSources.targets</c>), so the
/// marker and the sources list an app's build writes for a referenced project cannot come apart.
/// <para>
/// These pack a real project with <c>dotnet pack</c>, the marker written by the target every project of the
/// repository packs through, and read what came out: the first against what MSBuild says the C# compiler was
/// handed, the second by eqc's own build, over an app that references the unpacked package as restore lays it out.
/// </para>
/// </summary>
public class ASourceLibraryPackTests
{
    private const string Marker = "EqSourceLibrary.marker";

    /// <summary>A class library that holds a marker of its own, as a project of the SDK that carries its sources does, and
    /// the repository's targets imported as its folder would get them: a file linked from outside it, a file in a folder, a
    /// constant of its own, and generated global usings.</summary>
    private static string Library(string directory)
    {
        var project = Path.Combine(directory, "Vendor.Tax", "Vendor.Tax.csproj");
        Directory.CreateDirectory(Path.Combine(directory, "Vendor.Tax", "Rates"));
        Directory.CreateDirectory(Path.Combine(directory, "shared"));
        File.WriteAllText(project, $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <DefineConstants>$(DefineConstants);QUARTER</DefineConstants>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="../shared/Percent.cs" Link="Shared/Percent.cs" />
              </ItemGroup>
              <Import Project="{Path.Combine(RepoRoot(), "Directory.Build.targets")}" />
            </Project>
            """);
        File.WriteAllText(Path.Combine(directory, "Vendor.Tax", Marker), "");
        File.WriteAllText(Path.Combine(directory, "shared", "Percent.cs"), "namespace Vendor; internal static class Percent { public static int Of(int amount, int rate) => amount * rate / 100; }\n");
        File.WriteAllText(Path.Combine(directory, "Vendor.Tax", "Rates", "Rate.cs"),
            "namespace Vendor; public sealed record Rate(int Divisor);\n");
        File.WriteAllText(Path.Combine(directory, "Vendor.Tax", "Tax.cs"),
            """
            namespace Vendor;

            public static class Tax
            {
                public static Rate Standard => new(5);

                public static int Of(int amount, Rate rate) =>
            #if QUARTER
                    Percent.Of(amount, 25) + amount / rate.Divisor - amount / rate.Divisor;
            #else
                    amount / rate.Divisor;
            #endif
            }
            """);
        return project;
    }

    private static string Pack(string project, string output)
    {
        Dotnet(Path.GetDirectoryName(project), null, "pack", project, "-c", "Release", "-o", output, "-nologo", "-v:q");
        return Directory.GetFiles(output, "*.nupkg").Single();
    }

    [Fact]
    public void ThePackedMarker_IsWhatTheCSharpCompilerWasHanded()
    {
        var directory = Directory.CreateTempSubdirectory("eq-pack-library-").FullName;
        try
        {
            var project = Library(directory);
            var package = Pack(project, Path.Combine(directory, "out"));

            // The oracle is MSBuild's own answer to what the C# compiler was handed, not the target that wrote the marker.
            var (_, answer, _) = Run(Path.GetDirectoryName(project), null, "msbuild", project, "-t:Build", "-p:Configuration=Release",
                "-getItem:Compile", "-getProperty:DefineConstants", "-getProperty:Nullable", "-nologo");
            using var json = JsonDocument.Parse(answer);
            var constants = json.RootElement.GetProperty("Properties").GetProperty("DefineConstants").GetString()!;
            var compiled = json.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray()
                .Select(item => (Full: item.GetProperty("FullPath").GetString()!, Link: item.TryGetProperty("Link", out var link) ? link.GetString() ?? "" : ""))
                .ToList();

            using var zip = ZipFile.OpenRead(package);
            var marker = zip.GetEntry("tools/source/" + Marker)!;
            using var reader = new StreamReader(marker.Open());
            var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);

            lines[0].Should().Be("symbols: " + constants, "the package is compiled with the constants its own compiler used");
            lines[0].Should().Contain("QUARTER").And.Contain("NET10_0_OR_GREATER");
            lines[1].Should().Be("nullable: " + json.RootElement.GetProperty("Properties").GetProperty("Nullable").GetString(),
                "and in the nullable context it was compiled in (#3321)");
            // The folder the project sits in, spelled as MSBuild spells the files it generates under obj: where the checkout
            // is reached through a link (/var on macOS) the project's own spelling and that one name a folder two ways.
            var generated = compiled.First(file => file.Full.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)).Full;
            var directories = new[]
            {
                Path.GetDirectoryName(project)! + Path.DirectorySeparatorChar,
                generated[..(generated.IndexOf(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) + 1)],
            };
            string Relative(string full, string link) => directories.FirstOrDefault(each => full.StartsWith(each, StringComparison.Ordinal)) is { } inside
                ? Path.GetRelativePath(inside, full).Replace('\\', '/')
                : link.Replace('\\', '/');
            var expected = compiled.Select(file => Relative(file.Full, file.Link)).ToList();
            lines.Skip(2).Select(line => line.StartsWith("compiled: ") ? line["compiled: ".Length..] : line)
                .Should().BeEquivalentTo(expected, "the marker lists every Compile item, and no other file");

            // What the build generated is compiled and is no module; what the project holds is its own.
            lines.Where(line => line.StartsWith("compiled: ")).Should().OnlyContain(line => line.StartsWith("compiled: obj/"));
            lines.Should().Contain(["Tax.cs", "Rates/Rate.cs", "Shared/Percent.cs"]);
            lines.Should().Contain(line => line.StartsWith("compiled: obj/Release/net10.0/") && line.EndsWith("GlobalUsings.g.cs"));

            foreach (var file in compiled)
            {
                var relative = Relative(file.Full, file.Link);
                var entry = zip.GetEntry("tools/source/" + relative);
                entry.Should().NotBeNull($"the package carries '{relative}', which the marker names");
                using var packed = new StreamReader(entry!.Open());
                packed.ReadToEnd().Should().Be(File.ReadAllText(file.Full), $"'{relative}' is packed as it was compiled");
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A project with no marker packs none, and the target that writes one stays out of its build.</summary>
    [Fact]
    public void AProjectWithNoMarker_PacksNoMarker()
    {
        var directory = Directory.CreateTempSubdirectory("eq-pack-library-").FullName;
        try
        {
            var project = Library(directory);
            File.Delete(Path.Combine(directory, "Vendor.Tax", Marker));
            var package = Pack(project, Path.Combine(directory, "out"));

            using var zip = ZipFile.OpenRead(package);
            zip.Entries.Select(entry => entry.FullName).Should().NotContain(name => name.StartsWith("tools/source/"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// The consumer's layer over eqc, with the SDK left out: the package packed above is unpacked as restore lays a
    /// package out, an app's reference list names its assembly, its list of projects names the marker, and the assets file
    /// names the package. eqc's build compiles the page, and the package's type is a module the page imports.
    /// </summary>
    [Fact]
    public void ThePackedPackage_IsCompiledByAnAppsBuild()
    {
        var directory = Directory.CreateTempSubdirectory("eq-pack-library-").FullName;
        try
        {
            var package = Pack(Library(directory), Path.Combine(directory, "out"));
            var folder = Path.Combine(directory, "restore", "packages") + Path.DirectorySeparatorChar;
            var root = Path.Combine(folder, "vendor.tax", "1.0.0");
            ZipFile.ExtractToDirectory(package, root);
            var assembly = Path.Combine(root, "lib", "net10.0", "Vendor.Tax.dll");
            var marker = Path.Combine(root, "tools", "source", Marker);

            var app = Path.Combine(directory, "App");
            var obj = Path.Combine(app, "obj");
            Directory.CreateDirectory(Path.Combine(app, "Screens"));
            Directory.CreateDirectory(Path.Combine(obj, "Debug", "net10.0"));
            File.WriteAllText(Path.Combine(app, "App.csproj"), "<Project />\n");
            File.WriteAllText(Path.Combine(obj, "Debug", "net10.0", "App.GlobalUsings.g.cs"),
                "global using System;\nglobal using System.Collections.Generic;\nglobal using System.Linq;\nglobal using static eQuantic.UI.Components.UI;\n");
            File.WriteAllText(Path.Combine(app, "Screens", "Home.cs"),
                """
                using eQuantic.UI.Primitives;
                using Vendor;

                namespace App.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) =>
                        Text(Tax.Of(100, Tax.Standard).ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
                """);

            var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Append(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location)
                .Append(typeof(eQuantic.UI.Components.UI).Assembly.Location)
                .Append(assembly)
                .Distinct(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(obj, "equantic.refs.txt"), references);
            File.WriteAllLines(Path.Combine(obj, "equantic.projects.txt"), [assembly, marker]);
            File.WriteAllText(Path.Combine(obj, "project.assets.json"), JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["version"] = 3,
                ["targets"] = new { net10_0 = new Dictionary<string, object> { ["Vendor.Tax/1.0.0"] = new { type = "package" } } },
                ["libraries"] = new Dictionary<string, object> { ["Vendor.Tax/1.0.0"] = new { type = "package", path = "vendor.tax/1.0.0" } },
                ["packageFolders"] = new Dictionary<string, object> { [folder] = new { } },
                ["project"] = new { restore = new { projectPath = Path.Combine(app, "App.csproj") } },
            }).Replace("net10_0", "net10.0"));

            var output = new StringWriter();
            var errors = new StringWriter();
            var build = new AppBuild(new AppBuildOptions
            {
                SourceDirectory = app,
                OutputDirectory = Path.Combine(app, "wwwroot", "_equantic"),
                ReferencesFile = Path.Combine(obj, "equantic.refs.txt"),
                ProjectsFile = Path.Combine(obj, "equantic.projects.txt"),
                ProjectAssetsFile = Path.Combine(obj, "project.assets.json"),
                AssemblyName = "App",
                SourceMaps = SourceMapMode.None,
            }, output, errors);
            var failed = !build.Load() || build.CompileAndBundle();

            failed.Should().BeFalse(errors.ToString());
            output.ToString().Should().Contain("Compiling 1 referenced project(s) from source: Vendor.Tax");
            var modules = Directory.GetFiles(build.IntermediateDirectory, "*.ts").Select(Path.GetFileNameWithoutExtension).Order().ToList();
            modules.Should().BeEquivalentTo(["Home", "Percent$of", "Rate", "Tax"],
                "the page reaches Tax, which reaches Rate and, under the constant the marker holds, Percent: a file the project links from outside its folder");
            File.ReadAllText(Path.Combine(build.IntermediateDirectory, "Tax.ts")).Should().Contain("export class Tax").And.Contain("static of(");
            File.ReadAllText(Path.Combine(build.IntermediateDirectory, "Home.ts")).Should().Contain("from \"./Tax\"");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
