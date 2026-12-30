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

    /// <summary>One it has no longer is said where the page names it, in what is drawn and in what runs on the server, as the next build says it: the
    /// assembly its last build wrote has it still. It was lost while the app was open, or before.</summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void AMemberThatIsGone_IsRefusedWhereItIsNamed(bool open, bool drawn)
    {
        using var app = new BuiltApp();
        const string Without = "namespace Common; public sealed class Greeting { }";
        if (!open) File.WriteAllText(app.LibrarySource, Without);
        var session = Opened(app);
        if (open) session.SyncBuffers([new OpenBuffer(app.LibrarySource, Without)]);
        var page = drawn ? BuiltApp.PageOf(Greeting) : OnTheServer("return new Common.Greeting().Says();");

        foreach (var mark in new[] { session.Diagnose(app.File, page).Should().ContainSingle().Subject, session.Compile(app.File, page).Marks.Should().ContainSingle().Subject })
        {
            mark.Code.Should().Be("CS1061");
            mark.StartLine.Should().Be(drawn ? 9 : 6);
        }
    }

    /// <summary>What a source generator of the library writes is in no file, a type of its own and the half of one: the page may name it, and
    /// what the page does wrong with it is said as C# says it, however far from the name the mistake is.</summary>
    [Theory]
    [InlineData("return Common.Generated.Of();", null)]
    [InlineData("return Common.Names.Half();", null)]
    [InlineData("Common.Names names = 5; return names.ToString()!;", null)]
    [InlineData("return Common.Generated.Nothing();", "CS0117")]
    [InlineData("return Common.Generated.Take(\"text\");", "CS1503")]
    [InlineData("var made = Common.Generated.Make(); return made.Nothing();", "CS1061")]
    [InlineData("return (await Common.Generated.Load()).Nothing();", "CS1061")]
    [InlineData("return Common.Generated.Make().Items[0].Nothing();", "CS1061")]
    [InlineData("return Common.Generated.Make()!.Nothing();", "CS1061")]
    [InlineData("foreach (var each in Common.Generated.Make().Items) return each.Nothing(); return \"\";", "CS1061")]
    [InlineData("int n = Common.Generated.Of(); return \"\";", "CS0029")]
    [InlineData("return Common.Generated.Make();", "CS0029")]
    [InlineData("return Common.Generated.Of() + Undefined;", "CS0103")]
    public void WhatALibrarysGeneratorWrites_IsNoError(string statements, string? said)
    {
        using var app = new BuiltApp(beside: Halves, generated: Written);
        var session = Opened(app);

        session.Diagnose(app.File, OnTheServer(statements)).Where(mark => mark.IsError).Select(mark => mark.Code).Should().Equal(said is null ? [] : [said]);
        session.Compile(app.File, OnTheServer(statements)).Marks.Select(mark => mark.Code).Should().Equal(said is null ? [] : [said]);
    }

    /// <summary>A file of the library itself may name what its generator writes too, of a type of its own as of the half another file has, and is told
    /// of what nothing has.</summary>
    [Theory]
    [InlineData("Names.Half()", null)]
    [InlineData("Generated.Of()", null)]
    [InlineData("Names.Plain()", null)]
    [InlineData("Names.Nothing()", "CS0117")]
    [InlineData("Names.Plain(3)", "CS1501")]
    [InlineData("Undefined", "CS0103")]
    public void WhatALibrarysGeneratorWrites_IsNoErrorInTheLibrary(string value, string? said)
    {
        using var app = new BuiltApp(beside: Halves, generated: Written);
        var session = Opened(app);
        var file = Path.Combine(Path.GetDirectoryName(app.LibrarySource)!, "Sheet.cs");
        var sheet = $"namespace Common; public sealed class Sheet : eQuantic.UI.Primitives.StatelessComponent {{ [eQuantic.UI.Primitives.ServerOnly] private static string Kept() => {value}; "
            + "public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => new eQuantic.UI.Primitives.Text(\"a sheet\"); }";
        session.SyncBuffers([new OpenBuffer(file, sheet)]);

        session.Diagnose(file, sheet).Select(mark => mark.Code).Should().Equal(said is null ? [] : [said]);
        session.Compile(file, sheet).Marks.Select(mark => mark.Code).Should().Equal(said is null ? [] : [said]);
        session.Diagnose(Path.Combine(Path.GetDirectoryName(file)!, "Names.cs"), Halves["Names.cs"]).Should().BeEmpty();
    }

    /// <summary>A component of a library is drawn on its own, among the library's files where it names what they keep to themselves, and where a
    /// source generator writes something of the library too.</summary>
    [Theory]
    [InlineData("Kept.Of()", false)]
    [InlineData("Kept.Of()", true)]
    [InlineData("Names.Half()", true)]
    [InlineData("Generated.Of()", true)]
    [InlineData("Uses.Of()", true)]
    public void AComponentOfALibrary_IsDrawn(string value, bool generates)
    {
        var beside = new Dictionary<string, string>(generates ? Halves : new Dictionary<string, string>()) { ["Kept.cs"] = "namespace Common; internal static class Kept { public static string Of() => \"kept\"; }" };
        if (generates) beside["Uses.cs"] = "namespace Common; public static class Uses { public static string Of() => Names.Half() + Kept.Of(); }";
        using var app = new BuiltApp(beside: beside, generated: generates ? Written : null);
        var session = Opened(app);
        var text = File.ReadAllText(app.LibrarySource).Replace("\"a banner\"", value, StringComparison.Ordinal);

        var frame = session.RenderNative(app.LibrarySource, text, 100, 100, "comfortable");

        frame.Success.Should().BeTrue(frame.Reason);
        frame.Nodes.Should().ContainSingle(node => node.Name == "Text").Which.Origin.Should().StartWith(app.LibrarySource + "|");
    }

    /// <summary>One that is not drawn is told why as C# says it of the file shown.</summary>
    [Fact]
    public void AComponentOfALibraryThatDoesNotCompile_SaysItsOwnMistake()
    {
        using var app = new BuiltApp(beside: Halves, generated: Written);

        Opened(app).RenderNative(app.LibrarySource, File.ReadAllText(app.LibrarySource).Replace("\"a banner\"", "Names.Nothing()", StringComparison.Ordinal), 100, 100, "comfortable")
            .Reason.Should().Contain("CS0117").And.Contain("Nothing");
    }

    private static readonly Dictionary<string, string> Halves = new()
    {
        ["Names.cs"] = "namespace Common; public partial class Names { public static string Plain() => \"plain\"; public static partial string Half(); }",
    };

    private const string Written = """
        namespace Common
        {
            public partial class Names { public static partial string Half() => "half"; public static implicit operator Names(int n) => new(); }
            public sealed class Made { public Made[] Items => [this]; }
            public static class Generated
            {
                public static string Of() => "generated";
                public static string Take(int n) => "taken";
                public static Made Make() => new();
                public static System.Threading.Tasks.Task<Made> Load() => System.Threading.Tasks.Task.FromResult(new Made());
            }
        }
        """;

    private static string OnTheServer(string statements) => BuiltApp.PageOf("new Text(\"a\")").Replace("    public override",
        $"    [ServerAction] public async System.Threading.Tasks.Task<string> Load() {{ await System.Threading.Tasks.Task.Yield(); {statements} }}\n    public override", StringComparison.Ordinal);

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
