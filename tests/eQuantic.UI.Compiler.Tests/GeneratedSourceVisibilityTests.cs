using eQuantic.UI.Compiler.Services;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// SOURCE-GENERATOR output is part of the program csc compiles, so anything an app writes AGAINST
/// it has to be part of what eqc sees too. eqc reads files, not the csc compilation, so a generated
/// factory surface reaches it only through <c>EmitCompilerGeneratedFiles</c> and these lookups.
/// <para>
/// Skipping them is not a missing feature, it is a SILENT one: the call binds to nothing, the
/// fallback emits <c>this.panel(…)</c>, the build succeeds, and the page throws in the browser.
/// One unresolved name also poisons its whole expression, so calls that used to work — the SDK's
/// own factories, in the same tree — degrade with it.
/// </para>
/// </summary>
public class GeneratedSourceVisibilityTests : IDisposable
{
    private readonly string _project = Path.Combine(
        Path.GetTempPath(), "eqc-generated-" + Guid.NewGuid().ToString("N"));

    private string WriteGenerated(string fileName, string content)
    {
        var dir = Path.Combine(_project, "obj", "Debug", "net10.0", "generated", "SomeGen", "SomeGen.Emitter");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(_project)) Directory.Delete(_project, recursive: true);
    }

    [Fact]
    public void GeneratedSources_AreFound_UnderObj()
    {
        var expected = WriteGenerated("AppUI.g.cs", "public static class AppUI { }");

        var found = ProjectCompilationHelper.GetCompilerGeneratedFiles(_project).ToList();

        Assert.Contains(expected, found);
    }

    [Fact]
    public void TheImplicitUsingsFile_IsNotTakenTwice()
    {
        // It is collected by GetGeneratedGlobalUsingsFiles already; taking it here as well would
        // declare the same global usings in two trees, which Roslyn reports as a duplicate.
        WriteGenerated("Demo.GlobalUsings.g.cs", "global using System;");

        var found = ProjectCompilationHelper.GetCompilerGeneratedFiles(_project).ToList();

        Assert.DoesNotContain(found, f => f.EndsWith(".GlobalUsings.g.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void AProjectWithNoObjDirectory_AnswersEmpty()
    {
        Directory.CreateDirectory(_project);

        Assert.Empty(ProjectCompilationHelper.GetCompilerGeneratedFiles(_project));
    }

    [Fact]
    public void TheConfigurationBeingBuilt_IsTheOnlyOneRead()
    {
        // A project built Debug AND Release has a generated tree under each. Sweeping obj takes
        // every generated type TWICE, which resolves to neither — and the C# build stays perfectly
        // happy throughout, so the only symptom is a page whose factories all degrade at once.
        var debug = Path.Combine(_project, "obj", "Debug", "net10.0", "generated", "Gen", "Gen.E");
        var release = Path.Combine(_project, "obj", "Release", "net10.0", "generated", "Gen", "Gen.E");
        Directory.CreateDirectory(debug);
        Directory.CreateDirectory(release);
        File.WriteAllText(Path.Combine(debug, "AppUI.g.cs"), "public static class AppUI { }");
        File.WriteAllText(Path.Combine(release, "AppUI.g.cs"), "public static class AppUI { }");

        var scoped = ProjectCompilationHelper.GetCompilerGeneratedFiles(
            _project, Path.Combine(_project, "obj", "Release", "net10.0", "generated")).ToList();

        Assert.Single(scoped);
        Assert.StartsWith(release, scoped[0]);
    }

    [Fact]
    public void WithoutAScope_TheSweepFindsWhatThePhotonSdkWritesForAndroid()
    {
        // On Android the SDK writes in a folder of its own, since obj/…/generated is the Java bindings' (#2762). The
        // visual editor reads an app by this sweep, and both folders are part of what the app compiles.
        var android = Path.Combine(_project, "obj", "Debug", "net10.0-android");
        var accessors = Path.Combine(android, "equantic", "generated", "eQuantic.UI.Resources");
        var bindings = Path.Combine(android, "generated", "src");
        Directory.CreateDirectory(accessors);
        Directory.CreateDirectory(bindings);
        File.WriteAllText(Path.Combine(accessors, "Demo.Resources.Strings.Designer.cs"), "internal class Strings { }");
        File.WriteAllText(Path.Combine(bindings, "Greeter.cs"), "public class Greeter { }");

        var found = ProjectCompilationHelper.GetCompilerGeneratedFiles(_project, generatedDirectory: null).Select(Path.GetFileName);

        Assert.Equal(["Demo.Resources.Strings.Designer.cs", "Greeter.cs"], found.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void WithoutAScope_TheSweepStillFindsThem()
    {
        // Direct CLI use passes no scope; the sweep is the fallback, not the contract.
        WriteGenerated("AppUI.g.cs", "public static class AppUI { }");

        Assert.NotEmpty(ProjectCompilationHelper.GetCompilerGeneratedFiles(_project, generatedDirectory: null));
    }

    [Fact]
    public void TheDependencyResolver_KnowsGeneratedTypes()
    {
        // This map is what decides whether a referenced name is imported as `./AppUI`. Without the
        // generated file in it, the emitted page names a binding nothing imports and the bundle
        // leaves it undefined — the module transpiles, and the browser still says "not defined".
        WriteGenerated("AppUI.g.cs", """
            namespace Demo;

            public static class AppUI
            {
                public static string Panel(string title) => title;
            }
            """);

        var resolver = new ComponentDependencyResolver();
        resolver.ScanSourceDirectories([_project]);

        Assert.Contains("AppUI", resolver.GetAllStaticHelpers());
    }

    private string WriteGeneratedIn(string configuration, string fileName, string content)
    {
        var dir = Path.Combine(_project, "obj", configuration, "net10.0", "generated", "SomeGen", "SomeGen.Emitter");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>
    /// A project built in both configurations has obj/Debug/…/generated AND obj/Release/…/generated,
    /// and the unscoped fallback swept both — so csc's ONE generated type reached Roslyn twice and
    /// resolved to neither, which the parameter doc had warned about while the code did it anyway.
    /// Reported by the site: CI builds Release over a tree with a Debug obj, so it hit every run.
    /// </summary>
    [Fact]
    public void OneGeneratedFile_UnderTwoConfigurations_IsCollectedOnce()
    {
        WriteGeneratedIn("Debug", "AppUI.g.cs", "public static class AppUI { }");
        WriteGeneratedIn("Release", "AppUI.g.cs", "public static class AppUI { }");

        var found = ProjectCompilationHelper.GetCompilerGeneratedFiles(_project).ToList();

        Assert.Single(found, file => file.EndsWith("AppUI.g.cs", StringComparison.Ordinal));
    }

    /// <summary>Newest wins, so a Release copy left over from yesterday cannot shadow the Debug
    /// build happening now. Same-name-different-content is the case that made it matter.</summary>
    [Fact]
    public void WhenTwoConfigurationsDisagree_TheNewerFileIsTheOneCollected()
    {
        var stale = WriteGeneratedIn("Release", "AppUI.g.cs", "public static class AppUI { /* yesterday */ }");
        File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddDays(-1));
        var fresh = WriteGeneratedIn("Debug", "AppUI.g.cs", "public static class AppUI { /* today */ }");

        var found = ProjectCompilationHelper.GetCompilerGeneratedFiles(_project).ToList();

        Assert.Contains(fresh, found);
        Assert.DoesNotContain(stale, found);
    }

    /// <summary>Deduping is by the path INSIDE the generated root, not by filename: two generators
    /// may each write a Registry.g.cs and both are real.</summary>
    [Fact]
    public void TwoGeneratorsWritingOneFilename_AreBothKept()
    {
        var a = Path.Combine(_project, "obj", "Debug", "net10.0", "generated", "GenA", "GenA.Emitter");
        var b = Path.Combine(_project, "obj", "Debug", "net10.0", "generated", "GenB", "GenB.Emitter");
        Directory.CreateDirectory(a);
        Directory.CreateDirectory(b);
        File.WriteAllText(Path.Combine(a, "Registry.g.cs"), "class RegistryA { }");
        File.WriteAllText(Path.Combine(b, "Registry.g.cs"), "class RegistryB { }");

        var found = ProjectCompilationHelper.GetCompilerGeneratedFiles(_project).ToList();

        Assert.Equal(2, found.Count(file => file.EndsWith("Registry.g.cs", StringComparison.Ordinal)));
    }

    /// <summary>
    /// THE MODULE LIST, which is the other half and was answered by a different reader. The
    /// semantic model was scoped correctly all along — <c>GetProjectSourceFiles</c> excludes
    /// <c>obj/</c> and <c>--generated</c> names one configuration — while the list of files to
    /// TRANSPILE was a raw recursive <c>GetFiles</c> filtered by the SHAPE of each path: skip
    /// <c>obj/</c> and <c>bin/</c>, unless the path contains <c>/generated/</c>.
    ///
    /// <para>
    /// That exemption existed to let the <c>--generated</c> files through and let every
    /// configuration's through instead. A Release build transpiled <c>obj/Debug</c>'s factory
    /// surface as well, which the site hit twice: EQ2006 against a component it had deleted, and
    /// EQ1006 saying <c>AppUI</c> is declared in more than one place while a Debug dev server and a
    /// Release build shared the project (#244).
    /// </para>
    ///
    /// <para>
    /// The DOUBLE SLASH is not decoration: the .NET SDK's own default for the generated directory is
    /// <c>$(IntermediateOutputPath)/generated</c>, so the SDK really does pass the path this way and
    /// the same file arrived once through <c>--generated</c> and once from the walk.
    /// </para>
    /// </summary>
    [Fact]
    public void TheModuleList_HoldsOnlyTheConfigurationBeingBuilt()
    {
        var own = Path.Combine(_project, "Components");
        Directory.CreateDirectory(own);
        File.WriteAllText(Path.Combine(own, "StatTile.cs"), "public class StatTile { }");
        WriteGeneratedIn("Debug", "AppUI.g.cs", "public static class AppUI { public static int Stale() => 1; }");
        var release = WriteGeneratedIn("Release", "AppUI.g.cs", "public static class AppUI { }");

        var units = ProjectCompilationHelper.GetCompilationUnits(
            [_project],
            Path.Combine(_project, "obj", "Release", "net10.0") + Path.DirectorySeparatorChar + "/generated")
            .ToList();

        var factories = units.Where(u => u.File.EndsWith("AppUI.g.cs", StringComparison.Ordinal)).ToList();
        Assert.Single(factories);
        Assert.Equal(Path.GetFullPath(release), factories[0].File);
        Assert.True(factories[0].IsGenerated, "it is generated because --generated named it");

        Assert.Single(units, u => u.File.EndsWith("StatTile.cs", StringComparison.Ordinal));
        Assert.False(units.Single(u => u.File.EndsWith("StatTile.cs", StringComparison.Ordinal)).IsGenerated);
    }

    /// <summary>
    /// The project's own walk never enters <c>obj/</c> or <c>bin/</c> at all, so a stray
    /// <c>.cs</c> under either is not a module — with or without the word "generated" in its path.
    /// The old filter decided this by path shape; provenance decides it now.
    /// </summary>
    [Fact]
    public void NothingUnderObjOrBin_IsAModuleUnlessGeneratedNamedIt()
    {
        foreach (var junk in new[] { Path.Combine(_project, "obj", "Scratch.cs"),
                                     Path.Combine(_project, "bin", "Debug", "Copied.cs"),
                                     Path.Combine(_project, "obj", "Debug", "generated", "Old.g.cs") })
        {
            Directory.CreateDirectory(Path.GetDirectoryName(junk)!);
            File.WriteAllText(junk, "public class Junk { }");
        }

        var units = ProjectCompilationHelper.GetCompilationUnits([_project], generatedDirectory: null).ToList();

        Assert.DoesNotContain(units, u => u.File.EndsWith("Scratch.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(units, u => u.File.EndsWith("Copied.cs", StringComparison.Ordinal));
        // Old.g.cs IS under a generated directory, so the unscoped fallback takes it — as generated,
        // which is the whole point: it is there because the sweep named it, not because of its path.
        // PRESENCE FIRST, then the flag: `Assert.All` passes over an empty sequence, so checking
        // only the flag would stay green on the day the fallback stopped returning the file at all —
        // and the two `DoesNotContain` above would then be the whole test, which would read as if
        // nothing under obj/ ever becomes a module. Found in review, and it is the vacuous pass this
        // repository keeps meeting.
        var generated = units.Where(u => u.File.EndsWith("Old.g.cs", StringComparison.Ordinal)).ToList();
        Assert.Single(generated);
        Assert.True(generated[0].IsGenerated, "it is there because the sweep named it, not because "
            + "its path contains the word");
    }

    /// <summary>
    /// A second transpiled root (the SDK passes the standard components beside the project) keeps
    /// its own directory, because the entry-point rule reads it: only the FIRST root's top-level and
    /// Pages files are entry points.
    /// </summary>
    [Fact]
    public void EachUnitRemembersWhichRootItCameFrom()
    {
        var shared = Path.Combine(Path.GetTempPath(), "eqc-shared-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(shared);
        Directory.CreateDirectory(_project);
        File.WriteAllText(Path.Combine(_project, "Home.cs"), "public class Home { }");
        File.WriteAllText(Path.Combine(shared, "Card.cs"), "public class Card { }");
        try
        {
            var units = ProjectCompilationHelper.GetCompilationUnits([_project, shared], null).ToList();

            Assert.Equal(_project, units.Single(u => u.File.EndsWith("Home.cs", StringComparison.Ordinal)).Directory);
            Assert.Equal(shared, units.Single(u => u.File.EndsWith("Card.cs", StringComparison.Ordinal)).Directory);
        }
        finally
        {
            Directory.Delete(shared, recursive: true);
        }
    }

}
