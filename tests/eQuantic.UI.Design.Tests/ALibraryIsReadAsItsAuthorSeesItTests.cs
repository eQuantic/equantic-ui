using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A library of the solution is read as its author sees it, like the app beside it: as it is typed, or as it was saved last (#3308).
/// What its build alone knows, the members a source generator writes, is taken from its assembly.
/// </summary>
public sealed class ALibraryIsReadAsItsAuthorSeesItTests
{
    private const string Greeting = "new Text(new Common.Greeting().Says())";

    private static DesignSession Opened(BuiltApp app)
    {
        var session = Sessions.AnyPath();
        session.Initialize(app.Folder, app.RefsFile, generatedDir: null);
        return session;
    }

    private static string Library(string said, string beside = "") =>
        $"namespace Common; public sealed class Greeting {{ public string Says() => \"{said}\"; {beside} }}";

    /// <summary>What is typed in a library's file is on the page before it is saved, wherever the library's folder is, the app's own
    /// folder too, and is gone once the file is closed without being saved.</summary>
    [Theory]
    [InlineData("lib")]
    [InlineData("app/lib")]
    public void WhatIsTyped_IsOnThePage(string library)
    {
        using var app = new BuiltApp(library: library);
        var session = Opened(app);
        session.Compile(app.File, BuiltApp.PageOf(Greeting)).Js.Should().Contain("a greeting");

        session.SyncBuffers([new OpenBuffer(app.LibrarySource, Library("as typed"))]);
        var typed = session.Compile(app.File, BuiltApp.PageOf(Greeting));
        typed.Marks.Should().BeEmpty();
        typed.Js.Should().Contain("as typed").And.NotContain("a greeting");

        session.SyncBuffers([]);
        session.Compile(app.File, BuiltApp.PageOf(Greeting)).Js.Should().Contain("a greeting").And.NotContain("as typed");
    }

    /// <summary>A member the library has had since its last build is one the page may name.</summary>
    [Fact]
    public void AMemberSinceTheLastBuild_IsNamed()
    {
        using var app = new BuiltApp();
        var session = Opened(app);
        var page = BuiltApp.PageOf("new Text(new Common.Greeting().Later())");
        session.Diagnose(app.File, page).Should().ContainSingle().Which.Code.Should().Be("CS1061");

        File.WriteAllText(app.LibrarySource, Library("a greeting", "public string Later() => \"later\";"));
        File.SetLastWriteTimeUtc(app.LibrarySource, DateTime.UtcNow.AddSeconds(2));
        session.SyncBuffers([]);

        session.Diagnose(app.File, page).Should().BeEmpty();
        var compiled = session.Compile(app.File, page);
        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("later");
    }

    /// <summary>One it has no longer is refused where the page names it, as the next build refuses it.</summary>
    [Fact]
    public void AMemberThatIsGone_IsRefusedWhereItIsNamed()
    {
        using var app = new BuiltApp();
        var session = Opened(app);
        session.SyncBuffers([new OpenBuffer(app.LibrarySource, "namespace Common; public sealed class Greeting { }")]);

        var mark = session.Compile(app.File, BuiltApp.PageOf(Greeting)).Marks.Should().ContainSingle().Subject;

        mark.StartLine.Should().Be(9);
    }

    /// <summary>A member a source generator of the library writes is in no file: the server's code of the page may name it, and a page that
    /// names one nothing has is refused.</summary>
    [Fact]
    public void WhatALibrarysGeneratorWrites_IsNoError()
    {
        using var app = new BuiltApp(generated: "namespace Common { public static class Generated { public static string Of() => \"generated\"; } }");
        var session = Opened(app);
        string Page(string member) => BuiltApp.PageOf("new Text(\"a\")").Replace("    public override",
            $"    [ServerAction] public System.Threading.Tasks.Task<string> Load() => System.Threading.Tasks.Task.FromResult(Common.Generated.{member}());\n    public override", StringComparison.Ordinal);

        session.Diagnose(app.File, Page("Of")).Should().BeEmpty();
        session.Compile(app.File, Page("Of")).Marks.Should().BeEmpty();
        session.Diagnose(app.File, Page("Nothing")).Should().ContainSingle();
        session.Compile(app.File, Page("Nothing")).Marks.Should().ContainSingle();
    }

    /// <summary>A file open beside the app that is of neither the app nor a library of its changes nothing of the app.</summary>
    [Fact]
    public void AFileOfAnotherProject_ChangesNothing()
    {
        using var app = new BuiltApp();
        var session = Opened(app);

        session.SyncBuffers([new OpenBuffer(app.Write("other/Home.cs", ""), "public sealed class Home { }"), new OpenBuffer(app.PackSource, "namespace Acme.Icons;")]);

        session.Compile(app.File, BuiltApp.PageOf("new Icon(Acme.Icons.AcmeIcons.Anchor)")).Marks.Should().BeEmpty();
    }
}
