using FluentAssertions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The editor compiles an app with the C# a build of it hands eqc beside the app's own (#3308): an icon pack's, whose glyph is
/// read where it is used, and that of a package or a project whose types reach the browser. A page that named one showed
/// "No component in this file" for a component that was there.
/// </summary>
public sealed class WhatABuildHandsEqcReachesTheEditorTests
{
    private const string Icon = "new Icon(Acme.Icons.AcmeIcons.Anchor)";
    private const string Crate = "new Text(new Acme.Crates.Crate().Says())";
    private const string Greeting = "new Text(new Common.Greeting().Says())";

    private static DesignSession Opened(BuiltApp app, DesignSession? session = null)
    {
        session ??= Sessions.AnyPath();
        session.Initialize(app.Folder, app.RefsFile, generatedDir: null);
        return session;
    }

    /// <summary>Each is written into the page's module as the app's build writes it, on the web and for a native app, whose build
    /// runs no eqc and says nothing of a project.</summary>
    [Theory]
    [InlineData(true, Icon, "M1 1H23V23H1Z")]
    [InlineData(true, Crate, "class Crate ")]
    [InlineData(true, Greeting, "class Greeting ")]
    [InlineData(false, Icon, "M1 1H23V23H1Z")]
    [InlineData(false, Crate, "class Crate ")]
    public void APage_HoldsWhatItNames(bool web, string node, string held)
    {
        using var app = new BuiltApp(web);
        var session = Opened(app);

        var compiled = session.Compile(app.File, BuiltApp.PageOf(node));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain(held);
        session.Diagnose(app.File, BuiltApp.PageOf(node)).Should().BeEmpty("a pack's type stands in its source and in its assembly, and is one");
    }

    /// <summary>The native frame is drawn from the assemblies the app runs with, and the panel reads the page. An app may
    /// reference one of them <paramref name="alone"/>.</summary>
    [Theory]
    [InlineData(true, Icon, "Icon")]
    [InlineData(true, Crate, "Text")]
    [InlineData(true, Greeting, "Text")]
    [InlineData(false, Icon, "Icon")]
    [InlineData(true, Icon, "Icon", true)]
    [InlineData(true, Greeting, "Text", true)]
    public void APage_IsDrawnAndInspected(bool web, string node, string component, bool alone = false)
    {
        using var app = new BuiltApp(web);
        if (alone) app.NoLongerReferences(app.PackageAssembly, node == Icon ? app.LibraryAssembly : app.PackAssembly);
        var session = Opened(app);
        var text = BuiltApp.PageOf(node);

        var frame = session.RenderNative(app.File, text, 100, 100, "comfortable");

        frame.Success.Should().BeTrue(frame.Reason);
        var drawn = frame.Nodes.Should().ContainSingle(each => each.Name == component).Subject;
        session.Inspect(app.File, text, drawn.Origin)!.Component.Should().Be(component);
    }

    /// <summary>A frame runs the project's assembly, so what its source says since the last build is no part of it: the reason names
    /// what the assembly lacks.</summary>
    [Fact]
    public void WhatAProjectSaysSinceItsBuild_IsNamedByTheFrame()
    {
        using var app = new BuiltApp();
        app.NoLongerReferences(app.PackageAssembly, app.PackAssembly);
        app.Write("app/obj/Debug/net10.0/equantic.ref-sources.txt", "");
        app.Write("lib/Greeting.cs", "namespace Common; public sealed class Greeting { public string Says() => \"\"; public string Later() => \"later\"; }");
        var session = Opened(app);
        var text = BuiltApp.PageOf("new Text(new Common.Greeting().Later())");

        var frame = session.RenderNative(app.File, text, 100, 100, "comfortable");

        session.Compile(app.File, text).Marks.Should().BeEmpty();
        frame.Success.Should().BeFalse();
        frame.Reason.Should().Contain("CS1061").And.Contain("Later");
    }

    /// <summary>A click on what a package's component drew chooses the component the app made, as it does for one of the
    /// framework's. A component of the solution says the file it is written in.</summary>
    [Theory]
    [InlineData("new Acme.Crates.Shelf()", "a shelf", "Crate.cs", false)]
    [InlineData("new Common.Banner()", "a banner", "Greeting.cs", true)]
    public void AComponentOfALibrary_SaysItsFileWhereItIsTheDevelopers(string node, string drawn, string file, bool says)
    {
        using var app = new BuiltApp();
        var session = Opened(app);

        var compiled = session.Compile(app.File, BuiltApp.PageOf(node));

        compiled.Js.Should().Contain(drawn).And.Contain("Home.cs|9:");
        compiled.Js.Contains(file + "|", StringComparison.Ordinal).Should().Be(says);
        session.Compile(app.File, BuiltApp.PageOf(node)).Js.Should().Be(compiled.Js, "the next page says its places too");
    }

    /// <summary>An icon pack beside the app's own source, which a build of it writes no list of: its project is above the assembly
    /// the app references. One in the app's own folder is read once.</summary>
    [Theory]
    [InlineData("icons")]
    [InlineData("app/icons")]
    public void ANativeAppsPackBesideItsSource_IsRead(string at)
    {
        using var app = new BuiltApp(web: false);
        app.TakesItsPackFromAProject(at);

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(Icon));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("M1 1H23V23H1Z");
    }

    /// <summary>Until its source is found, what is missing is said where the page names it.</summary>
    [Fact]
    public void ALibraryWithNoSource_IsNamed()
    {
        using var app = new BuiltApp(web: false);

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(Greeting));

        compiled.Success.Should().BeFalse();
        var mark = compiled.Marks.Should().ContainSingle().Subject;
        mark.Code.Should().Be("EQ2004");
        mark.Message.Should().Contain("Common");
        mark.StartLine.Should().Be(9);
    }

    /// <summary>A list a build left behind names a project the app references no more, and says nothing of the others.</summary>
    [Fact]
    public void AProjectTheAppNoLongerReferences_IsNotRead()
    {
        using var app = new BuiltApp();
        app.NoLongerReferences(app.LibraryAssembly);
        var session = Opened(app);

        session.Compile(app.File, BuiltApp.PageOf(Greeting)).Marks.Should().ContainSingle().Which.Code.Should().Be("CS0246");
        session.Compile(app.File, BuiltApp.PageOf(Crate)).Marks.Should().BeEmpty();
    }

    /// <summary>What a build wrote may be gone or cut short. The app opens, and what it misses is said where it is named.</summary>
    [Theory]
    [InlineData("equantic.projects.txt", "")]
    [InlineData("equantic.projects.txt", "one line")]
    [InlineData("equantic.sources.txt", "no header")]
    [InlineData("equantic.eqc.rsp", "one line")]
    [InlineData("equantic.eqc.rsp", "app\nout\n--projects")]
    [InlineData("../../project.assets.json", "{")]
    public void AListThatIsNone_LeavesTheAppOpen(string list, string text)
    {
        using var app = new BuiltApp();
        app.Write("app/obj/Debug/net10.0/" + list, text);
        var session = Opened(app);

        session.Compile(app.File, BuiltApp.PageOf(Icon)).Marks.Should().BeEmpty();
        session.Compile(app.File, BuiltApp.PageOf(Greeting)).Marks.Should().ContainSingle().Which.Code.Should().Be("EQ2004");
    }

    /// <summary>A server reads what is inside its roots: a list in the app's folder may name a project of another app's, whose
    /// source is not read, whether the build says what the project compiled or leaves its folder to be read. A package's is, as
    /// its assembly is.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AProjectOutsideTheRoots_IsNotRead_AndAPackageIs(bool listed)
    {
        using var app = new BuiltApp();
        if (!listed) app.SaysNoSources();
        var session = Opened(app, Sessions.Within(app.Folder));

        session.Compile(app.File, BuiltApp.PageOf(Greeting)).Marks.Should().ContainSingle().Which.Code.Should().Be("EQ2004");
        session.Compile(app.File, BuiltApp.PageOf(Crate)).Js.Should().Contain("class Crate ");
        session.Compile(app.File, BuiltApp.PageOf(Icon)).Js.Should().Contain("M1 1H23V23H1Z");
    }

    /// <summary>A package keeps its assembly in <c>lib/net10.0</c> and its sources in <c>tools/source</c>, wherever NuGet keeps the package. An assembly inside
    /// the roots names nothing outside them, whatever stands where a package's sources would.</summary>
    [Theory]
    [InlineData("app/libs/Extra.dll", "tools/source")]
    [InlineData("app/lib/net10.0/Extra.dll", "app/tools/source", true)]
    [InlineData("app/lib/Extra.dll", "tools/source")]
    [InlineData("lib/app/Extra.dll", "tools/source", false, "lib/app")]
    public void AnAssemblyInTheRoots_LeadsToNothingOutsideThem(string assembly, string sources, bool read = false, string root = "app")
    {
        using var app = new BuiltApp();
        app.Write($"{sources}/Outside.cs", "namespace Outside; public static class Marks { public static eQuantic.UI.Primitives.IconGlyph One => new(\"one\", \"M1 1H2V2H1Z\"); }");
        app.Write($"{sources}/EqIconPack.marker", "");
        File.Copy(app.PackAssembly, app.Write(assembly, ""), overwrite: true);
        var folder = Path.GetDirectoryName(app.Folder)!;
        File.AppendAllLines(app.RefsFile, ["", Path.GetFullPath(Path.Combine([folder, .. assembly.Split('/')]))]);
        var session = Sessions.With(options =>
        {
            options.Roots.Add(app.Folder);
            options.Roots.Add(Path.GetFullPath(Path.Combine([folder, .. root.Split('/')])));
        });

        Opened(app, session).Compile(app.File, BuiltApp.PageOf("new Icon(Outside.Marks.One)")).Js.Contains("M1 1H2V2H1Z", StringComparison.Ordinal).Should().Be(read);
    }

    /// <summary>Each path a list holds is asked about before the disk is: a server refuses one on another machine by its spelling,
    /// since to look for it, or to make it absolute, already asks that machine.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryPathAListHolds_IsAskedAbout(bool web)
    {
        using var app = new BuiltApp(web);
        var asked = new List<string>();
        bool Ask(string path)
        {
            asked.Add(path);
            return true;
        }

        HandedSources.Compile(app.Folder, Path.GetDirectoryName(app.RefsFile), [app.File], File.ReadAllLines(app.RefsFile),
            TestReferences.Of, Ask, Ask);

        app.Listed.CountBy(path => path).Where(path => asked.Count(one => one == path.Key) < path.Value).Should().BeEmpty();
    }

    /// <summary>The app is known by the name its project gives its assembly, which is the one a library opens its internals to. What
    /// restore says of a native app's is its name too.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheApp_HasTheNameItsProjectGivesIt(bool web)
    {
        using var app = new BuiltApp(web);

        Sessions.AnyPath().Initialize(app.Folder, app.RefsFile, generatedDir: null).AssemblyName.Should().Be("Acme.App");
    }

    /// <summary>A native app's source packages are found from its restore, wherever the app keeps what it builds.</summary>
    [Fact]
    public void ANativeAppsPackage_IsReadWhereverItsBuildWrites()
    {
        using var app = new BuiltApp(web: false);
        var built = app.KeepsWhatItBuildsIn("artifacts/obj/App");
        var session = Sessions.AnyPath();
        session.Initialize(app.Folder, built, generatedDir: null);

        session.Compile(app.File, BuiltApp.PageOf(Crate)).Js.Should().Contain("class Crate ");
    }

    /// <summary>A source another program holds for a moment stops nothing but what it says.</summary>
    [Theory]
    [InlineData(true, Icon, Greeting, "EQ2004")]
    [InlineData(false, Greeting, Icon, "CS0433")]
    public void ASourceThatCannotBeRead_LeavesTheAppOpen(bool library, string read, string missed, string code)
    {
        using var app = new BuiltApp();
        DesignSession session;
        using (new FileStream(library ? app.LibrarySource : app.PackNames, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) session = Opened(app);

        session.Compile(app.File, BuiltApp.PageOf(read)).Marks.Should().BeEmpty();
        session.Compile(app.File, BuiltApp.PageOf(missed)).Marks.Should().ContainSingle().Which.Code.Should().Be(code);
    }

    /// <summary>The app's own type of a name an assembly has too is said, as C# says it. A pack's is read beside its assembly, and
    /// is not the app's to mend.</summary>
    [Theory]
    [InlineData("new Text(new Acme.Crates.Crate().Says())", "CS0436")]
    [InlineData(Icon, null)]
    public void ATypeAnAssemblyHasToo_IsSaidOfTheAppsAlone(string node, string? said)
    {
        using var app = new BuiltApp(web: false);
        app.Write("packages/acme.crates/1.0.0/tools/source/EqSourceLibrary.marker", "");
        app.Write("app/Crate.cs", "namespace Acme.Crates; public sealed class Crate { public string Says() => \"the app's\"; }");

        Opened(app).Diagnose(app.File, BuiltApp.PageOf(node)).Select(mark => mark.Code).Should().Equal(said is null ? [] : [said]);
    }

    /// <summary>A name an icon pack and a project share is the project's: a pack is read, and no module is written of it.</summary>
    [Fact]
    public void ANameAPackHasToo_IsTheProjects()
    {
        using var app = new BuiltApp();

        Opened(app).Compile(app.File, BuiltApp.PageOf(Greeting)).Js.Should().Contain("a greeting").And.NotContain("an icon");
    }

    /// <summary>A session that opens another app keeps nothing of what the last one was handed.</summary>
    [Fact]
    public void AnotherApp_IsHandedItsOwn()
    {
        using var app = new BuiltApp();
        using var other = new BuiltApp(web: false);
        var session = Opened(app);

        Opened(other, session).Compile(other.File, BuiltApp.PageOf(Greeting)).Marks.Should().ContainSingle().Which.Code.Should().Be("EQ2004");
    }
}
