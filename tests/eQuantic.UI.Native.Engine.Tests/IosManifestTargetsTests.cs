using System.Xml.Linq;
using eQuantic.UI.Build;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHEN the SDK hands Apple's packaging what an iPhone app declared, read from the targets it ships.
/// Two ways of getting it wrong were both measured, and neither fails a build:
/// <list type="bullet">
/// <item>handed over after Compile into the EARLY list of manifests, the file is written and never
/// merged, and the app ships without its permission sentences (#872);</item>
/// <item>made to run before that early list, the target drags the compiler in front of the rest of
/// the build, and an app's <c>.resx</c> is no longer embedded in its assembly.</item>
/// </list>
/// What ships is proved by <c>scripts/check-ios-launch.sh</c>, on the built app. This holds the
/// shape that produces it, on every host, and runs the SDK's two targets with MSBuild beside stand-ins for
/// Apple's.
/// </summary>
public sealed class IosManifestTargetsTests : IDisposable
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(2);
    private readonly string _dir = Directory.CreateTempSubdirectory("eq-ios-manifest-").FullName;

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* a temp dir */ }
    }

    private static readonly XElement Targets = Load();

    private static XElement Target(string name) =>
        Targets.Elements("Target").Single(target => (string?)target.Attribute("Name") == name);

    [Fact]
    public void TheManifestIsWrittenAfterTheCompiler_AndDoesNotBringItForward()
    {
        var writer = Target("EQuanticCapabilityManifest");

        ((string?)writer.Attribute("AfterTargets")).Should().Be("Compile",
            "the declarations are read off the compiled assembly");
        writer.Attribute("DependsOnTargets").Should().BeNull(
            "a dependency on Compile from a target the packaging runs early compiles before the " +
            "app's resources are prepared");
        Targets.Descendants("CollectAppManifestsDependsOn").Should().BeEmpty(
            "that list is collected before the compiler runs");
    }

    [Fact]
    public void ItIsHandedOverWhereTheFinalManifestIsWritten()
    {
        var contributor = Target("EQuanticContributeCapabilityManifest");

        ((string?)contributor.Attribute("BeforeTargets")).Should().Be("_WriteAppManifest");
        contributor.Descendants("_PostCompilePartialAppManifest")
            .Select(item => (string?)item.Attribute("Include"))
            .Should().Equal("$(_EqCapabilityPlist)", "$(_EqCompiledAppManifest)");
        contributor.Descendants("PartialAppManifest").Should().BeEmpty(
            "the early list was compiled long before this runs");
    }

    /// <summary>
    /// The last manifest merged wins a key two of them hold, whole, and Apple's packaging merges the one it compiled
    /// early, which always holds a name and a version, after every later one. Handed over among those, a name the app
    /// stated was in the SDK's file and not in the app, so the facts are merged last. The lists are not: merged last, one
    /// scheme declared in C# replaced every scheme the app's own Info.plist or a package had (both found by the reviews
    /// of #878). Apple's steps after that one read the compiled manifest under the name it always had.
    /// </summary>
    [Fact]
    public void TheFactsAreMergedLast_AndTheListsBeforeTheManifestAppleCompiled()
    {
        var (lists, facts) = (Path.Combine(_dir, "Capabilities.plist"), Path.Combine(_dir, "Facts.plist"));
        File.WriteAllText(lists, "");
        File.WriteAllText(facts, "");

        Merged(lists, facts).Should().Equal($"merged: actool.plist;{lists};compiled.plist;{facts}", "read next: compiled.plist");
        File.Delete(facts);
        Merged(lists, facts).Should().Equal([$"merged: actool.plist;{lists};compiled.plist", "read next: compiled.plist"],
            "an app that states no fact changes nothing of the order");
        File.Delete(lists);
        File.WriteAllText(facts, "");
        Merged(lists, facts).Should().Equal($"merged: actool.plist;compiled.plist;{facts}", "read next: compiled.plist");
        File.Delete(facts);
        Merged(lists, facts).Should().Equal(["merged: actool.plist;compiled.plist", "read next: compiled.plist"],
            "an app that declares nothing changes nothing");
    }

    /// <summary>
    /// Apple's step runs again only when a manifest it merges is newer than the one it wrote. A fact the app stopped
    /// stating took its file with it, nothing was newer, and the app built before kept the fact until a clean build
    /// (found by the review of #878). The stand-in has the inputs and outputs Apple's step has.
    /// </summary>
    [Fact]
    public void AFactNoLongerStated_LeavesTheAppOnTheNextBuild()
    {
        var facts = Path.Combine(_dir, "Facts.plist");
        var (compiled, built) = (Path.Combine(_dir, "compiled.plist"), Path.Combine(_dir, "Info.plist"));
        File.WriteAllText(compiled, "<plist><dict></dict></plist>");
        string Packaged() => Build("_WriteAppManifest", $"""
            <PropertyGroup>
              <_EqCapabilityPlist>{Path.Combine(_dir, "Capabilities.plist")}</_EqCapabilityPlist>
              <_EqFactsPlist>{facts}</_EqFactsPlist>
              <_TemporaryAppManifest>{compiled}</_TemporaryAppManifest>
            </PropertyGroup>
            <Target Name="_WriteAppManifest" Inputs="@(_PostCompilePartialAppManifest);$(_TemporaryAppManifest)" Outputs="{built}">
              <Message Importance="high" Text="written" />
              <Touch Files="{built}" AlwaysCreate="true" />
            </Target>
            {Target("EQuanticContributeCapabilityManifest")}
            {Target("EQuanticRestoreCompiledManifest")}
            """).Trim();

        PhoneFactManifest.Write(typeof(IosManifestTargetsTests).Assembly.Location, facts).Should().BeTrue();
        Packaged().Should().Be("written");
        Packaged().Should().BeEmpty("nothing changed");
        PhoneFactManifest.Write(typeof(DisplayList).Assembly.Location, facts).Should().BeFalse();
        Packaged().Should().Be("written", "the app no longer states what the last one did");
        Packaged().Should().BeEmpty("and nothing changed since");
    }

    /// <summary>
    /// The manifests in the order the packaging merges them, and the one a later step reads, with stand-ins for
    /// Apple's three steps.
    /// </summary>
    private string[] Merged(string lists, string facts) => Build("_ALaterStep", $"""
        <PropertyGroup>
          <_EqCapabilityPlist>{lists}</_EqCapabilityPlist>
          <_EqFactsPlist>{facts}</_EqFactsPlist>
        </PropertyGroup>
        <Target Name="_CompileAppManifest">
          <PropertyGroup><_TemporaryAppManifest>compiled.plist</_TemporaryAppManifest></PropertyGroup>
          <ItemGroup><_PostCompilePartialAppManifest Include="actool.plist" /></ItemGroup>
        </Target>
        <Target Name="_WriteAppManifest" DependsOnTargets="_CompileAppManifest">
          <Message Importance="high" Text="merged: @(_PostCompilePartialAppManifest);$(_TemporaryAppManifest)" />
        </Target>
        <Target Name="_ALaterStep" DependsOnTargets="_WriteAppManifest">
          <Message Importance="high" Text="read next: $(_TemporaryAppManifest)" />
        </Target>
        {Target("EQuanticContributeCapabilityManifest")}
        {Target("EQuanticRestoreCompiledManifest")}
        """).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>What an ordinary build of <paramref name="target"/> prints, in a project of <paramref name="body"/> for a phone.</summary>
    private string Build(string target, string body)
    {
        var project = Path.Combine(_dir, "phone.proj");
        File.WriteAllText(project, $"<Project><PropertyGroup><_EqPlatform>ios</_EqPlatform></PropertyGroup>{body}</Project>");
        var (exit, output, error) = ChildProcess.Dotnet(
            ["msbuild", project, "-nologo", "-tl:off", "-v:minimal", $"-t:{target}"], Deadline, _dir);
        exit.Should().Be(0, output + error);
        return output;
    }

    private static XElement Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "eQuantic.UI.slnx"))
               && !Directory.Exists(Path.Combine(dir.FullName, "src", "eQuantic.UI.Sdk.Native")))
            dir = dir.Parent;
        return XDocument.Load(Path.Combine(dir!.FullName, "src", "eQuantic.UI.Sdk.Native", "Sdk", "Sdk.targets")).Root!;
    }
}
