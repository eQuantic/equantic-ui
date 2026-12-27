using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Coverage;

/// <summary>
/// A type test of any public type of .NET's is one the browser answers, or one the build refuses with the line of the C#
/// (#3163). What no rule took was asked for null alone, so any value was a <c>Uri</c>, a <c>Guid</c> or an <c>Action</c>, and the
/// first of those arms in a <c>switch</c> took every value with the build saying nothing.
/// </summary>
public class EveryTypeTestIsAnsweredOrRefusedTests
{
    [Fact]
    public void ATypeOfDotNets_IsAskedForMoreThanNull()
    {
        var probes = Platform().SelectMany(TypesOf).Where(CanBeHeldAsAnObject).Select(type => (Name: DefinedName(type), Written: Written(type)))
            .DistinctBy(probe => probe.Name).OrderBy(probe => probe.Name, StringComparer.Ordinal).ToList();
        probes.Should().HaveCountGreaterThan(1500, "the shared framework has thousands of them, and a guard that read few would say little");

        var answers = Answers(probes.Select(probe => probe.Written).ToList());

        var unasked = probes.Where((probe, at) => answers[at] is { Refused: false } answer && answer.Js.Contains("= o != null") && probe.Name != "System.Object");
        string.Join(Environment.NewLine, unasked.Select(probe => probe.Name)).Should().BeEmpty(
            "each of these holds for any value in the browser: answer it by what the value is, or refuse it (EQ2004)");

        var said = probes.Where((_, at) => answers[at].Js.Contains(Eq.TypesIs)).Select(probe => probe.Name);
        said.Should().BeEquivalentTo(TypesTheirValuesSay.All, "each name the compiler asks for is a type of .NET's");
    }

    /// <summary>The runtime's classes say the names the compiler asks for. The ones it asks by class, a date and a decimal, say
    /// theirs to the helpers that take any value.</summary>
    [Fact]
    public void ANameTheCompilerAsksFor_IsOneTheRuntimeSays()
    {
        var said = Directory.GetFiles(Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "utils"), "*.ts")
            .Where(path => !path.EndsWith(".spec.ts", StringComparison.Ordinal))
            .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"get \[TYPE\]\(\): string \{\s*return ([^;]+);").Select(match => match.Groups[1].Value))
            .SelectMany(answer => Regex.Matches(answer, @"'(System\.[^']+)'").Select(match => match.Groups[1].Value))
            .ToList();

        said.Except(["System.DateTime", "System.DateTimeOffset", "System.DateOnly", "System.TimeOnly", "System.TimeSpan", "System.Decimal"])
            .Should().BeEquivalentTo(TypesTheirValuesSay.All);
    }

    private static IReadOnlyList<(string Js, bool Refused)> Answers(IReadOnlyList<string> types)
    {
        const string Opening = "#pragma warning disable\npublic class Probe\n{\n    public void Method(object o)\n    {\n";
        var tree = CSharpSyntaxTree.ParseText(Opening + string.Join("\n", types.Select((type, at) => $"        var is{at} = o is {type};")) + "\n    }\n}\n");
        var compilation = CSharpCompilation.Create("Probes", [tree], References(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var body = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single().Body!;
        body.Statements.Should().HaveCount(types.Count, "each probe is one statement, so an answer says whose it is");
        return body.Statements.Select(statement =>
        {
            converter.ClearDiagnostics();
            var js = converter.Convert(statement);
            return (js, converter.Diagnostics.Any(diagnostic => diagnostic.Severity == ConversionSeverity.Error));
        }).ToList();
    }

    /// <summary>The type's full name in .NET, which the runtime's classes say.</summary>
    private static string DefinedName(INamedTypeSymbol type) => type.ContainingType is { } outer
        ? DefinedName(outer) + "+" + type.MetadataName
        : type.ContainingNamespace.ToDisplayString() + "." + type.MetadataName;

    /// <summary>The type as C# writes it, closed over an argument its kind of constraint takes.</summary>
    private static string Written(INamedTypeSymbol type)
    {
        var outer = type.ContainingType is { } container ? Written(container) + "." : $"global::{type.ContainingNamespace.ToDisplayString()}.";
        return outer + type.Name + (type.TypeParameters.Length == 0 ? "" : $"<{string.Join(", ", type.TypeParameters.Select(Argument))}>");

        static string Argument(ITypeParameterSymbol parameter) => parameter.HasValueTypeConstraint ? "int" : "string";
    }

    /// <summary>Whether a value of the type can stand in an <c>object</c>: a static class has no value, and one of a ref struct
    /// never leaves the stack.</summary>
    private static bool CanBeHeldAsAnObject(INamedTypeSymbol type) =>
        type is { IsStatic: false, IsRefLikeType: false, SpecialType: not SpecialType.System_Void };

    private static IEnumerable<IAssemblySymbol> Platform()
    {
        var compilation = CSharpCompilation.Create("Read", [], References());
        return compilation.References.Select(compilation.GetAssemblyOrModuleSymbol).OfType<IAssemblySymbol>();
    }

    private static IEnumerable<MetadataReference> References() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.", StringComparison.Ordinal) || name == "netstandard.dll" || name == "mscorlib.dll"))
            .Select(TestReferences.Of);

    private static IEnumerable<INamedTypeSymbol> TypesOf(IAssemblySymbol assembly) => TypesOf(assembly.GlobalNamespace);

    private static IEnumerable<INamedTypeSymbol> TypesOf(INamespaceOrTypeSymbol within) =>
        within.GetTypeMembers().Where(type => type.DeclaredAccessibility == Accessibility.Public).SelectMany(type => TypesOf((INamespaceOrTypeSymbol)type).Prepend(type))
            .Concat(within is INamespaceSymbol space ? space.GetNamespaceMembers().SelectMany(TypesOf) : []);

    private static string RepoRoot()
    {
        for (var at = new DirectoryInfo(AppContext.BaseDirectory); at is not null; at = at.Parent)
            if (File.Exists(Path.Combine(at.FullName, "global.json"))) return at.FullName;
        throw new InvalidOperationException("The suite runs from inside the repository.");
    }
}
