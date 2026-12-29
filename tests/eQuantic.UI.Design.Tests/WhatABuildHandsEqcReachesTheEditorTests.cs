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
            reference => MetadataReference.CreateFromFile(reference), Ask, Ask);

        app.Listed.CountBy(path => path).Where(path => asked.Count(one => one == path.Key) < path.Value).Should().BeEmpty();
    }

    /// <summary>The app is known by the name its project gives its assembly, which is the one a library opens its internals to.</summary>
    [Fact]
    public void TheApp_HasTheNameItsBuildGaveIt()
    {
        using var app = new BuiltApp();

        Sessions.AnyPath().Initialize(app.Folder, app.RefsFile, generatedDir: null).AssemblyName.Should().Be("Acme.App");
    }

    /// <summary>A library's file open beside the page is read as it was saved, and declares nothing a second time.</summary>
    [Fact]
    public void ALibrarysOpenFile_IsReadAsSaved()
    {
        using var app = new BuiltApp();
        var session = Opened(app);
        session.SyncBuffers([new OpenBuffer(app.LibrarySource, "namespace Common; public sealed class Greeting { }")]);

        var compiled = session.Compile(app.File, BuiltApp.PageOf(Greeting));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("a greeting");
    }

    /// <summary>The script holds each module the page reaches in another file, whatever the module is: a static class of functions
    /// is one a function, a nested type is one of its own, and one may reach the next through any number of files.</summary>
    [Theory]
    [InlineData("new Text(Money.Of(3))", "function Money$of(")]
    [InlineData("new Text(Money.Of(3))", "function Money$sign(")]
    [InlineData("new Text(Shop.Tax.Of(3))", "function Shop$Tax$of(")]
    [InlineData("new Text(new Cart.Item(2).Says())", "class Cart$Item ")]
    [InlineData("new Text(new Item().Says())", "class Item ")]
    [InlineData("new Text(Step0.Of(3))", "function Step11$of(")]
    [InlineData("new Text(new Till().Says())", "class Memo ")]
    public void APage_HoldsWhatItReachesInAnotherFile(string node, string held)
    {
        using var app = new BuiltApp();
        app.Write("app/Money.cs", "public static class Money { public static string Of(int n) => Sign(n) + n; private static string Sign(int n) => n < 0 ? \"-\" : \"+\"; }");
        app.Write("app/Shop.cs", "public static class Shop { public static class Tax { public static string Of(int n) => \"tax\"; } }");
        app.Write("app/Cart.cs", "public sealed class Cart { public sealed record Item(int N) { public string Says() => \"an item\"; } }");
        app.Write("app/Item.cs", "public sealed class Item { public string Says() => \"one of the shop\"; }");
        app.Write("app/Till.cs", "public sealed class Till { public string Says() => new Common.Memo().Says(); }");
        for (var step = 0; step < 12; step++)
            app.Write($"app/Step{step}.cs", $"public static class Step{step} {{ public static string Of(int n) => {(step == 11 ? "\"end\"" : $"Step{step + 1}.Of(n)")}; }}");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(node));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain(held);
    }

    /// <summary>What the build refuses of a type in another file is said, with its file, and no script is answered: the page
    /// stopped at a name nothing defined. A type beside it that the page does not reach stops nothing.</summary>
    [Theory]
    [InlineData("new Text(Notes.Read())", "Notes.cs(1,")]
    [InlineData("new Text(new Notes.Page().Says())", "Notes.cs(2,")]
    [InlineData("new Text(new Beside().Says())", null)]
    [InlineData("new Text(new Drawer().Says())", null)]
    public void WhatABuildRefusesInAnotherFile_IsSaid(string node, string? said)
    {
        using var app = new BuiltApp();
        app.Write("app/Notes.cs", "public static class Notes { public static string Read() => System.IO.File.ReadAllText(\"notes\");\n"
            + "public sealed class Page { public string Says() => System.IO.File.ReadAllText(\"page\"); } }\n"
            + "public sealed class Beside { public string Says() => \"beside\"; }\n"
            + "public sealed class Drawer { public string Says() => \"a drawer\"; public sealed class Key { public string Says() => System.IO.File.ReadAllText(\"key\"); } }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(node));

        compiled.Success.Should().Be(said is null);
        compiled.Js.Contains("class Beside ", StringComparison.Ordinal).Should().Be(said is null);
        compiled.Js.Should().NotContain("Notes");
        if (said is null) compiled.Marks.Should().BeEmpty();
        else compiled.Marks.Should().ContainSingle().Which.Message.Should().StartWith(said);
    }

    /// <summary>A refusal that names no place in the file is drawn at its start.</summary>
    [Fact]
    public void ARefusalWithNoPlace_IsAtTheStart()
    {
        using var app = new BuiltApp();
        app.Write("app/Unions.cs", "namespace System.Runtime.CompilerServices; public interface IUnion { object? Value { get; } } public sealed class UnionAttribute : System.Attribute { }");

        var mark = Opened(app).Compile(app.File, BuiltApp.PageOf("new Text(\"a\")") + "\npublic sealed class Cat { }\npublic union Pet(Cat) { public string Name() => \"Tom\"; }").Marks
            .Should().ContainSingle().Subject;

        mark.Code.Should().Be("EQ2008");
        (mark.StartLine, mark.StartColumn, mark.EndLine, mark.EndColumn).Should().Be((0, 0, 0, 1));
    }

    /// <summary>A name an icon pack and a project share is the project's: a pack is read, and no module is written of it.</summary>
    [Fact]
    public void ANameAPackHasToo_IsTheProjects()
    {
        using var app = new BuiltApp();

        Opened(app).Compile(app.File, BuiltApp.PageOf(Greeting)).Js.Should().Contain("a greeting").And.NotContain("an icon");
    }

    /// <summary>A type of another file that names one of the page's gets the page's as it is typed, never as it was saved, and
    /// one of the page's that names the other first.</summary>
    [Fact]
    public void WhatAnotherFileReachesInThePage_IsAsItIsTyped()
    {
        using var app = new BuiltApp();
        const string Beside = "\npublic sealed class Caption { public string Says() => new Sign().Says(); }\npublic sealed class Label { public string Says() => \"SAID\"; }";
        app.Write("app/Home.cs", BuiltApp.Page + Beside.Replace("SAID", "as saved", StringComparison.Ordinal));
        app.Write("app/Sign.cs", "public sealed class Sign { public string Says() => new Label().Says(); }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf("new Text(new Caption().Says())") + Beside.Replace("SAID", "as typed", StringComparison.Ordinal));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("as typed").And.NotContain("as saved");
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
