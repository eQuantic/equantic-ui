using System.Xml.Linq;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A project with no source file builds through the Google Fonts target (#2519). The target finds the files that mention
/// <c>GoogleFont</c> with an item condition batched over the candidates, and a condition batched over an empty list
/// still runs once, with empty metadata: the read then named no file, and the build stopped on MSB4184, in a property
/// function its reader could not trace to the project. A project with no sources is the first shape a test, a template
/// probe or a project that only references others takes.
/// <para>
/// Each SDK's own target, taken from the <c>Sdk.targets</c> it ships, runs in a real MSBuild, with the program it
/// starts swapped for a writer of the files it was handed. Beside the empty project, one whose sources name a family
/// shows the guard skipping the read of nothing, never the gather, and an empty one with a lock shows it skipping the
/// read and never the target: a guard on the whole target passed the first two and left that lock behind.
/// </para>
/// </summary>
public class AProjectWithoutSourcesGathersNoFontsTests
{
    public static TheoryData<string> Sdks => new() { "eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native" };

    [Theory]
    [MemberData(nameof(Sdks))]
    public void AProjectWithNoSourceFile_Builds_AndFetchesNothing(string sdk)
    {
        using var probe = new FontsProbe(sdk);

        var (exitCode, output, error) = probe.Build();

        exitCode.Should().Be(0, $"a project with no source file builds through {sdk}'s fonts target, which reads no empty path:\n{output}{error}");
        File.Exists(probe.Fetched).Should().BeFalse("no source names a family and no lock waits, so the fetch never starts");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void AProjectWhoseSourcesNameAFamily_HandsTheFetchThoseFilesOnly(string sdk)
    {
        using var probe = new FontsProbe(sdk,
            ("Fonts.cs", "[assembly: eQuantic.UI.GoogleFont(\"Inter\")]"),
            ("Page.cs", "public sealed class Page { }"));

        var (exitCode, output, error) = probe.Build();

        exitCode.Should().Be(0, output + error);
        File.ReadAllLines(probe.Fetched).Should().Equal(["fetch", "Fonts"], $"{sdk} hands the fetch the file that names a family, and only it");
    }

    [Theory]
    [MemberData(nameof(Sdks))]
    public void AProjectWithNoSourceFileAndALock_StillBringsTheLockInStep(string sdk)
    {
        using var probe = new FontsProbe(sdk);
        probe.Lock();

        var (exitCode, output, error) = probe.Build();

        exitCode.Should().Be(0, output + error);
        File.Exists(probe.Fetched).Should().BeTrue($"{sdk} starts the fetch for a lock left beside a project, which brings it in step, sources or none");
        File.ReadAllLines(probe.Fetched).Should().Equal(["fetch"], "a project with no source hands the fetch no file");
    }

    /// <summary>
    /// A project in a folder of its own: the given sources as its <c>Compile</c> items, the SDK's fonts target and the
    /// properties it reads as they ship, and a stand-in tool folder that passes the target's check for eqicon.
    /// </summary>
    private sealed class FontsProbe : IDisposable
    {
        private readonly string _directory = Directory.CreateTempSubdirectory("eq-google-fonts-").FullName;

        public FontsProbe(string sdk, params (string Name, string Text)[] sources)
        {
            var shipped = Shipped(sdk);
            var target = Target(shipped, "EQuanticGoogleFonts");
            target.Elements("RunProgram").Should().ContainSingle("the target starts eqicon once, which the probe swaps for a writer")
                .Which.ReplaceWith(new XElement("WriteLinesToFile",
                    new XAttribute("File", Fetched),
                    // A first line of its own, so a fetch handed no file still leaves its mark.
                    new XAttribute("Lines", "fetch;@(_EqGoogleFontSource->'%(Filename)')"),
                    new XAttribute("Overwrite", "true"),
                    new XAttribute("Condition", "'$(_EqFetchGoogleFonts)' == 'true'")));
            var properties = new XElement(shipped.Root!.Elements("PropertyGroup").Single(group => group.Element("_EqGoogleFontsLock") is not null));

            foreach (var (name, text) in sources)
                File.WriteAllText(Path.Combine(_directory, name), text);
            var tool = Directory.CreateDirectory(Path.Combine(_directory, "tool")).FullName;
            File.WriteAllText(Path.Combine(tool, "eqicon.dll"), "");

            new XDocument(new XElement("Project",
                new XElement("PropertyGroup",
                    new XElement("BaseIntermediateOutputPath", "obj/"),
                    new XElement("IntermediateOutputPath", "obj/"),
                    new XElement("DefineConstants", "PROBE"),
                    new XElement("_EqIconToolDir", tool + Path.DirectorySeparatorChar)),
                properties,
                new XElement("ItemGroup", sources.Select(source => new XElement("Compile", new XAttribute("Include", source.Name)))),
                // The .NET SDK's two targets the fonts target runs around, which a project with no SDK does not have.
                new XElement("Target", new XAttribute("Name", "AddImplicitDefineConstants")),
                new XElement("Target", new XAttribute("Name", "AssignTargetPaths")),
                target)).Save(Path.Combine(_directory, "probe.proj"));
        }

        /// <summary>The file the stand-in for eqicon writes when the fetch starts: <c>fetch</c>, then one source a line.</summary>
        public string Fetched => Path.Combine(_directory, "fetched.txt");

        /// <summary>Leaves a <c>fonts.lock.json</c> beside the project, as a build that fetched a family before does.</summary>
        public void Lock() => File.WriteAllText(Path.Combine(_directory, "fonts.lock.json"), "{}");

        public (int ExitCode, string Output, string Error) Build() =>
            Run(_directory, null, "msbuild", "probe.proj", "-t:AssignTargetPaths", "-nologo", "-v:m");

        public void Dispose() => Directory.Delete(_directory, recursive: true);
    }
}
