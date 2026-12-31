using System.Text.RegularExpressions;
using eQuantic.UI.Tests;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A class of the app's over one of .NET's own (#3099). The browser holds a list as an array and a set as a Set, and has a
/// class of neither, so <c>class Held : List&lt;int&gt;</c> was written over an import of <c>./List</c>, a module nobody
/// writes: eqc said nothing, and the bundler stopped the build naming a generated file. Such a class is refused where client
/// code names it, as one over a package's is, and a base that gives its heir nothing, an event's <c>EventArgs</c>, is no base in
/// the browser.
/// </summary>
public partial class ABaseOfDotNetsTests
{
    private static string Home(string expression, string members = "") =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text({{expression}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        {{members}}
        }

        """;

    private static Solution With(params (string File, string Source)[] files) =>
        new Solution().App("App", references: [], globalUsings: SharedLibrary.Factories, files: files);

    [Theory]
    [InlineData("List<int>", "EQ2004", "'System.Collections.Generic.List<int>'")]
    [InlineData("Dictionary<string, int>", "EQ2004", "'System.Collections.Generic.Dictionary<string, int>'")]
    [InlineData("HashSet<int>", "EQ2004", "'System.Collections.Generic.HashSet<int>'")]
    [InlineData("Queue<int>", "EQ2004", "'System.Collections.Generic.Queue<int>'")]
    [InlineData("SortedDictionary<string, int>", "EQ2004", "'System.Collections.Generic.SortedDictionary<string, int>'")]
    [InlineData("System.Collections.ObjectModel.Collection<int>", "EQ2004", "'System.Collections.ObjectModel.Collection<int>'")]
    [InlineData("System.Collections.ObjectModel.ObservableCollection<int>", "EQ2004", "'System.Collections.ObjectModel.ObservableCollection<int>'")]
    [InlineData("Random", "EQ2004", "'System.Random'")]
    [InlineData("Progress<int>", "EQ2004", "'System.Progress<int>'")]
    // An API only a server has says which one, as every other use of it does.
    [InlineData("MemoryStream", "EQ2112", "'System.IO.MemoryStream' (file-system access)")]
    [InlineData("System.Net.Http.HttpClient", "EQ2103", "'System.Net.Http.HttpClient' (HTTP networking)")]
    public void AClassOverOneOfDotNets_IsRefusedWhereTheBrowsersCodeNamesIt(string of, string code, string named)
    {
        using var solution = With(("Screens/Home.cs", Home("new Held().Kept.ToString()")
            + $"public sealed class Held : {of} {{ public int Kept => 1; }}\n"));
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("Home.cs(8,").And.Contain($"error {code}: ").And.Contain(named).And.Contain("`Held`").And.Contain("[ServerOnly]");
    }

    /// <summary>One that uses what its collection gives it is told of the base too, and with no member of it called there was
    /// nothing else that would (#2985): the class builds nowhere, whatever it does with it.</summary>
    [Theory]
    [InlineData("public class Map : Dictionary<string, int> { public int Put(string s) { this[s] = 1; return Count; } }", "new Map().Put(\"a\")", "Dictionary<string, int>")]
    [InlineData("public class Lines : List<string> { }", "new Lines().Count", "List<string>")]
    public void AClassOverACollection_IsRefusedByItsBase_WhateverItDoesWithIt(string declaration, string used, string collection)
    {
        using var solution = With(("Screens/Home.cs", Home($"({used}).ToString()") + declaration + "\n"));
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().Contain(error => error.Contains("Home.cs(8,") && error.Contains("error EQ2004: ")
            && error.Contains($"'System.Collections.Generic.{collection}'") && error.Contains("[ServerOnly]"), built.Errors);
    }

    /// <summary>What an event carries, as .NET writes one: the twin has the members the app wrote and no base, whichever way the
    /// class writes the base's constructor.</summary>
    [Theory]
    [InlineData("public sealed class RowPicked : EventArgs { public int Row { get; init; } }", "new RowPicked { Row = 3 }")]
    [InlineData("public sealed class RowPicked(int row) : EventArgs { public int Row { get; } = row; }", "new RowPicked(3)")]
    [InlineData("public sealed class RowPicked(int row) : EventArgs() { public int Row { get; } = row; }", "new RowPicked(3)")]
    [InlineData("public sealed class RowPicked : EventArgs { public RowPicked(int row) : base() { Row = row; } public int Row { get; } }", "new RowPicked(3)")]
    public void ABaseThatGivesNothing_IsNoBaseInTheBrowser(string declaration, string made)
    {
        using var solution = With(("Screens/Home.cs", Home($"{made}.Row.ToString()") + declaration + "\n"));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("RowPicked").Should().Contain("class RowPicked {").And.NotContain("EventArgs").And.NotContain("super(");
    }

    /// <summary>So the class is written as it is with no base at all: its text, its full name and never JavaScript's, and what a
    /// record that holds one says of its members, whose long arrived as the text the wire wrote.</summary>
    [Fact]
    public void AClassOverABaseThatGivesNothing_IsWrittenAsOneWithNone()
    {
        var over = Written(" : EventArgs");

        over.Should().Be(Written(""));
        over.Should().Contain("return 'App.Screens.RowPicked';").And.Contain("{ picked: { members: { id: $eq$hydrate$long } } }");

        static string Written(string of)
        {
            using var solution = With(("Screens/Home.cs", Home("new Told(new RowPicked { Id = 3 }).ToString()")
                + $"public sealed record Told(RowPicked Picked);\npublic sealed class RowPicked{of} {{ public long Id {{ get; set; }} }}\n"));
            var built = solution.Build();

            built.Failed.Should().BeFalse(built.Errors);
            return built.Module("RowPicked") + built.Module("Told");
        }
    }

    /// <summary>A class of the server's which the page keeps for its server action: the browser's code annotates with it and loads
    /// nothing of it, so the build has nothing to refuse.</summary>
    [Fact]
    public void AClassOverOneOfDotNetsThatOnlyTheServerUses_Builds()
    {
        const string members =
            """
                private readonly Journal _journal;
                public Home(Journal journal) { _journal = journal; }

                [ServerAction]
                public Task<int> Written() => Task.FromResult((int)_journal.Length);
            """;
        using var solution = With(("Screens/Home.cs", Home("\"x\"", members) + "public sealed class Journal : MemoryStream { public int Kept => 1; }\n"));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().NotContain("new Journal").And.NotContain("instanceof Journal").And.NotContain("MemoryStream");
    }

    /// <summary>
    /// Every class of .NET's a class can derive from, named by a page through an heir of its own: each heir is refused at the line
    /// that names it, or its module imports only what the build writes. So the answer is asked of each class, and one a later
    /// .NET brings is asked too.
    /// </summary>
    [Fact]
    public void EveryClassOfDotNets_IsRefusedAsABase_OrItsHeirsModuleImportsWhatIsWritten()
    {
        var bases = Derivable();
        bases.Should().HaveCountGreaterThan(500, "the enumeration reads the framework this test runs on");

        using var all = Naming(bases);
        var refused = all.Build().ErrorsIn("App").Select(error => ReaderLine().Match(error))
            .Where(line => line.Success).Select(line => int.Parse(line.Groups[1].Value) - FirstReader).ToHashSet();
        var crossing = bases.Where((_, i) => !refused.Contains(i)).ToList();

        crossing.Should().Contain("global::System.EventArgs").And.Contain("global::System.Exception")
            .And.NotContain(["global::System.Random", "global::System.IO.Stream", "global::System.Collections.Generic.List<int>"]);
        using var rest = Naming(crossing);
        var built = rest.Build();
        built.Failed.Should().BeFalse(built.Errors);
        var unwritten = crossing.SelectMany((of, i) => SiblingImport().Matches(built.Module($"H{i}")!)
            .Select(import => import.Groups[1].Value).Where(name => !SiblingHeir().IsMatch(name)).Select(name => $"{of} imports ./{name}"));
        unwritten.Should().BeEmpty("a module nobody writes is found by the bundler alone, which names no line of the C#");
    }

    /// <summary>The line of the first method of <c>Readers</c>, one a line, each naming the heir of its number.</summary>
    private const int FirstReader = 5;

    private static Solution Naming(IReadOnlyList<string> bases) => With(
        ("Screens/Home.cs", Home("new Readers().R0().ToString()")),
        ("Screens/Heirs.cs", "namespace App.Screens;\n\n"
            + string.Concat(bases.Select((of, i) => $"public abstract class H{i} : {of} {{ public static int At() => {i}; }}\n"))),
        ("Screens/Readers.cs", "namespace App.Screens;\n\npublic sealed class Readers\n{\n"
            + string.Concat(bases.Select((_, i) => $"    public int R{i}() => H{i}.At();\n")) + "}\n"));

    /// <summary>Every public class of the framework the test runs on that is not sealed and has a constructor an heir reaches,
    /// closed over <c>int</c> where it is generic, or over what its constraint asks for, and that C# takes as a base so. One .NET
    /// marks experimental is C# no build takes unasked.</summary>
    private static List<string> Derivable()
    {
        var references = Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "System*.dll").Select(TestReferences.Of).ToList();
        var compilation = CSharpCompilation.Create("Read", references: references);
        ITypeSymbol integer = compilation.GetSpecialType(SpecialType.System_Int32), text = compilation.GetSpecialType(SpecialType.System_String);
        var named = references.Select(compilation.GetAssemblyOrModuleSymbol).OfType<IAssemblySymbol>()
            .SelectMany(assembly => TypesOf(assembly.GlobalNamespace)).Where(IsDerivable)
            .Select(type => type.Arity == 0 ? type : type.Construct([.. type.TypeParameters.Select(Argument)]))
            .Select(type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        // C# has the last word: a constraint only the class's own family meets is one no argument here does.
        var refused = compilation.WithOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(string.Concat(named.Select((of, i) => $"public abstract class H{i} : {of};\n"))))
            .GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.Location.GetLineSpan().StartLinePosition.Line).ToHashSet();
        return named.Where((_, i) => !refused.Contains(i)).ToList();

        ITypeSymbol Argument(ITypeParameterSymbol parameter) =>
            parameter.ConstraintTypes.FirstOrDefault(constraint => constraint.TypeKind == TypeKind.Class)
            ?? (parameter.HasReferenceTypeConstraint ? text : integer);
    }

    private static IEnumerable<INamedTypeSymbol> TypesOf(INamespaceSymbol space) =>
        space.GetTypeMembers().Concat(space.GetNamespaceMembers().SelectMany(TypesOf));

    /// <summary>C# itself refuses an array, an enum, a delegate and a struct's base as one a class writes.</summary>
    private static bool IsDerivable(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsSealed: false, IsStatic: false, DeclaredAccessibility: Accessibility.Public }
        && type.SpecialType is not (SpecialType.System_Object or SpecialType.System_Array or SpecialType.System_Enum
            or SpecialType.System_Delegate or SpecialType.System_MulticastDelegate or SpecialType.System_ValueType)
        && !type.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "ExperimentalAttribute")
        && type.InstanceConstructors.Any(constructor => constructor.DeclaredAccessibility
            is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal);

    [GeneratedRegex(@"Readers\.cs\((\d+),")]
    private static partial Regex ReaderLine();

    [GeneratedRegex("""from ["']\./([^"']+)["']""")]
    private static partial Regex SiblingImport();

    [GeneratedRegex(@"^H\d+$")]
    private static partial Regex SiblingHeir();
}
