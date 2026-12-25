using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A module that reaches a static member through a generic type's name imports the type's module (#2650), whatever the
/// module holds (a page, a class, a record, a static class's function) and whether the type is the app's or a
/// referenced project's. A class wrote <c>Cache.hold(5)</c> and imported nothing, and the page that used it threw
/// <c>ReferenceError: Cache is not defined</c> under a build with no error. A page imported it already, through the
/// scan of the symbols its declaration names, and its row holds that import.
/// </summary>
public sealed class AGenericTypesStaticImportsItsTypeTests
{
    /// <summary>Generic types of the namespace <c>NS</c>, one of each kind.</summary>
    private const string Types =
        """
        namespace NS;

        public class Cache<T>
        {
            public const int Max = 7;
            public static int Hits = 3;
            public static string Name { get; set; } = "cache";
            public static int Hold(int n) => n + 1;

            public class Entry { public static string Tag(int n) => "e" + n; }
        }

        public static class Table<T>
        {
            public static int Rows = 1;
            public static int Add(int n) { Rows += n; return Rows; }
        }

        public sealed record Pack<T>(T Value)
        {
            public static string Kind => "pack";
        }

        public struct Cell<T>
        {
            public T Value;
            public static string Kind => "cell";
        }
        """;

    /// <summary>One module of each kind that names the type, and nothing else that does: the module, and the file
    /// that declares it, <c>READ</c> standing for the read.</summary>
    private static readonly (string Module, string File, string Source)[] Readers =
    [
        ("Home", "Screens/Home.cs",
            """
            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text((READ).ToString() + new Holder().Read() + new Note(1).Read() + new Spot().Read() + Reader.Read(),
                        TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
            }
            """),
        ("Panel", "Screens/Panel.cs",
            """
            public sealed class Panel : StatefulComponent
            {
                private int _count;
                public override VisualNode Build(ComponentContext context) =>
                    Text(_count + (READ).ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
            }
            """),
        ("Holder", "Screens/Holder.cs", "public sealed class Holder\n{\n    public int N = 1;\n    public string Read() => (READ).ToString() + N;\n}\n"),
        ("Note", "Screens/Note.cs", "public sealed record Note(int N)\n{\n    public string Read() => (READ).ToString() + N;\n}\n"),
        ("Spot", "Screens/Spot.cs", "public struct Spot\n{\n    public int N;\n    public string Read() => (READ).ToString() + N;\n}\n"),
        ("Reader$read", "Screens/Reader.cs", "public static class Reader\n{\n    public static string Read() => (READ).ToString();\n}\n"),
    ];

    private static Solution Of(bool inALibrary, string usings, string read)
    {
        var space = inALibrary ? "Common" : "App.Model";
        var readers = Readers.Select(reader => (reader.File,
            $"using eQuantic.UI.Primitives;\nusing {space};\n{usings.Replace("NS", space)}\n\nnamespace App.Screens;\n\n"
            + reader.Source.Replace("READ", read.Replace("NS", space))));
        var types = Types.Replace("NS", space);
        var solution = new Solution();
        return inALibrary
            ? solution
                .Library("Common", files: [("Cache.cs", types)])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [.. readers])
            : solution.App("App", globalUsings: SharedLibrary.Factories, files: [("Model/Cache.cs", types), .. readers]);
    }

    public static TheoryData<string, string, string, string, bool> Reached()
    {
        var data = new TheoryData<string, string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add("a method", "", "Cache<string>.Hold(5)", "Cache", inALibrary);
            data.Add("a field", "", "Cache<string>.Hits", "Cache", inALibrary);
            data.Add("a property", "", "Cache<string>.Name", "Cache", inALibrary);
            data.Add("a name with its namespace", "", "NS.Cache<string>.Hold(5)", "Cache", inALibrary);
            data.Add("an alias", "using Kept = NS.Cache<string>;", "Kept.Hold(5)", "Cache", inALibrary);
            data.Add("an alias of the type's own name", "using Table = NS.Table<string>;", "Table.Add(5)", "Table", inALibrary);
            data.Add("a type nested in a generic one", "", "Cache<string>.Entry.Tag(5)", "Cache$Entry", inALibrary);
            data.Add("a static generic class", "", "Table<string>.Add(5)", "Table", inALibrary);
            data.Add("a static generic class's field", "", "Table<string>.Rows", "Table", inALibrary);
            data.Add("a record", "", "Pack<int>.Kind", "Pack", inALibrary);
            data.Add("a struct", "", "Cell<int>.Kind", "Cell", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Reached))]
    public void AModuleThatReachesAStaticOfAGenericType_ImportsTheType(
        string what, string usings, string read, string type, bool inALibrary)
    {
        using var solution = Of(inALibrary, usings, read);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain(type, $"{what}: the module they import is written");
        foreach (var (module, _, _) in Readers)
            ShouldImport(built.Module(module)!, type, $"{what}, in {module}");
    }

    /// <summary>A file compiled alone binds no type of another file, so the shape of the name is all there is to read,
    /// as it is for a plain class.</summary>
    [Fact]
    public void AFileCompiledAlone_ImportsTheTypeItsNameSays()
    {
        var dir = Directory.CreateTempSubdirectory("eq-generic-static").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "Cache.cs"),
                "public class Cache<T>\n{\n    public static int Hold(int n) => n + 1;\n}\n");
            var probe = Path.Combine(dir, "Probe.cs");
            File.WriteAllText(probe, "public class Probe : StatelessComponent\n{\n    public int Build() => Cache<string>.Hold(5);\n}\n");
            var resolver = new ComponentDependencyResolver();
            resolver.ScanSourceDirectories([dir]);
            var compiler = new ComponentCompiler { SymbolsAreAuthoritative = false };
            compiler.SetDependencyResolver(resolver);

            var written = compiler.CompileFile(probe).Single(result => result.ComponentName == "Probe");

            written.Success.Should().BeTrue(string.Join("; ", written.Errors.Select(error => error.Message)));
            ShouldImport(written.TypeScript, "Cache", "a generic type of another file");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static void ShouldImport(string module, string type, string what)
    {
        var name = Regex.Escape(type);
        Regex.IsMatch(module, $@"(?<![\w$.'""/]){name}(?![\w$'""])").Should().BeTrue($"{what} is written by its twin's name:\n{module}");
        Regex.IsMatch(module, $@"import \{{[^}}]*(?<![\w$]){name}(?![\w$])[^}}]*\}} from ""\./{name}""")
            .Should().BeTrue($"{what} is imported, or the module throws that {type} is not defined:\n{module}");
    }
}
