using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The statics an interface declares are a module, as a static class's are (#2655), whatever reaches them (a page, a
/// class, a record, a static class's function) and whether the interface is the app's or a referenced project's. The
/// interface erases, and <c>IShape.Of(2)</c> was a call of a name nothing defined, under a build with no error.
/// </summary>
public sealed class AnInterfacesStaticIsAModuleTests
{
    private const string Faces =
        """
        namespace NS;

        public interface IShape
        {
            const int Max = 7;
            static int Seen = 3;
            static string Title { get; set; } = "shape";
            static string Of(int n) => "shape" + n;
            string Name { get; }
        }

        public interface ISquare : IShape { }

        public interface IBox<T>
        {
            static int Seen = 1;
            static string Of(int n) => "box" + n;
        }

        public sealed class Rack
        {
            public interface ISlot { static string Of(int n) => "slot" + n; }
        }
        """;

    /// <summary>One module of each kind that names the interface, <c>READ</c> standing for the read.</summary>
    private static readonly (string Module, string File, string Source)[] Readers =
    [
        ("Home", "Screens/Home.cs",
            """
            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text(READ + new Holder().Read() + new Note(1).Read() + Reader.Read(),
                        TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
            }
            """),
        ("Holder", "Screens/Holder.cs", "public sealed class Holder\n{\n    public string Read() => \"\" + READ;\n}\n"),
        ("Note", "Screens/Note.cs", "public sealed record Note(int N)\n{\n    public string Read() => N + \"\" + READ;\n}\n"),
        ("Reader$read", "Screens/Reader.cs", "public static class Reader\n{\n    public static string Read() => \"\" + READ;\n}\n"),
    ];

    private static Solution Of(bool inALibrary, string usings, string read)
    {
        var space = inALibrary ? "Common" : "App.Model";
        var readers = Readers.Select(reader => (reader.File,
            $"using eQuantic.UI.Primitives;\nusing {space};\n{usings.Replace("NS", space)}\n\nnamespace App.Screens;\n\n"
            + reader.Source.Replace("READ", read.Replace("NS", space))));
        var faces = Faces.Replace("NS", space);
        var solution = new Solution();
        return inALibrary
            ? solution
                .Library("Common", files: [("Faces.cs", faces)])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [.. readers])
            : solution.App("App", globalUsings: SharedLibrary.Factories, files: [("Model/Faces.cs", faces), .. readers]);
    }

    public static TheoryData<string, string, string, string, bool> Reached()
    {
        var data = new TheoryData<string, string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add("", "IShape.Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("", "IShape.Seen", "IShape", "IShape.seen", inALibrary);
            data.Add("", "NS.IShape.Title", "IShape", "IShape.title", inALibrary);
            data.Add("using Face = NS.IShape;", "Face.Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("using static NS.IShape;", "Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("using static NS.IShape;", "Max", "IShape", "IShape.max", inALibrary);
            data.Add("", "ISquare.Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("", "IBox<int>.Of(2)", "IBox", "$eq.statics(IBox, 'int').of(2)", inALibrary);
            data.Add("", "Rack.ISlot.Of(2)", "Rack$ISlot", "Rack$ISlot.of(2)", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Reached))]
    public void AModuleThatReachesAnInterfacesStatic_ImportsTheInterface(
        string usings, string read, string module, string written, bool inALibrary)
    {
        using var solution = Of(inALibrary, usings, read);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain(module, "the module they import is written");
        foreach (var (reader, _, _) in Readers)
        {
            built.Module(reader).Should().Contain(written, $"{read} in {reader}");
            built.SiblingImportsOf(reader).Should().Contain(module, $"{read} in {reader}");
        }
    }

    /// <summary>The module holds the statics alone: what only an instance member names is no part of it, so a type of
    /// the host's there is no refusal, and two overloads there are no clash.</summary>
    [Fact]
    public void TheModule_HoldsTheStaticsAlone()
    {
        using var solution = Page("""
            public interface IStore
            {
                static string Of(int n) => "store" + n;
                System.IO.FileStream Open(string path);
                System.IO.FileStream Open(int slot);
                string Kind() => "kind";
                static abstract int Zero { get; }
                static virtual int One => 1;
            }
            """, "IStore.Of(1)");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("IStore").Should().Contain("static of(").And.NotContain("open").And.NotContain("kind")
            .And.NotContain("zero").And.NotContain("one");
    }

    [Theory]
    [InlineData("public interface IStore { static string Of(int n) => \"n\"; static string Of(string s) => \"s\"; }", "IStore.Of(1)", "EQ1007")]
    [InlineData("public interface IStore { [ServerOnly] static string Of(int n) => \"n\"; static int Seen = 1; }", "IStore.Of(1)", "EQ2010")]
    [InlineData("public interface IStore<T> { static string Of(int n) => \"n\"; }\npublic static class Any { public static string Go<T>(T v) => IStore<T>.Of(1); }", "Any.Go(1)", "EQ2018")]
    public void AStaticTheBrowserCannotHold_IsRefused(string model, string read, string code)
    {
        using var solution = Page(model, read);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain(code);
    }

    /// <summary>An interface no page reaches is server code, as a class is: nothing it does is refused.</summary>
    [Fact]
    public void AnInterfaceNoPageReaches_IsNoModule()
    {
        using var solution = Page("public interface IStore { static string Of(string path) => System.IO.File.ReadAllText(path); }", "\"a\"");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().NotContain("IStore");
    }

    private static Solution Page(string model, string read) =>
        new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Store.cs", $"using eQuantic.UI.Primitives;\n\nnamespace App.Model;\n\n{model}\n"),
            ("Screens/Home.cs", $$"""
                using App.Model;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) =>
                        Text({{read}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
                """),
        ]);
}
