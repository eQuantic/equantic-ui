using System.Text.Json;
using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every class and struct an app can see in the SDK's own assemblies is one a page may name, and the runtime has it, or
/// one the build refuses where a page names it (#2552). A page that names a type the runtime does not have loads nothing:
/// the module wrote the name and imported it from nowhere, and the page the server had drawn stopped in the browser. The
/// compiler took the whole family for the runtime's by its assemblies' names, so a new package, or a new host-only type of
/// the vocabulary, was born with that defect and nothing said so.
/// <para>
/// The assemblies are read as an app references them (<see cref="ContractAssemblies"/>), each type is named by a page's
/// code, a construction, a test, or a static class's own members, and what the compiler answers is compared with what the
/// runtime's set exports (<c>runtime.modules.json</c>, which the bundler wrote). A package that carries its sources is
/// compiled with the page that uses it, and is no concern of the runtime's.
/// </para>
/// </summary>
public class EveryTypeOfTheFamilyHasATwinOrIsRefusedTests
{
    /// <summary>What a page may name and the runtime exports nothing of, each with what the build writes instead.</summary>
    private static readonly Dictionary<string, string> WrittenAsSomethingElse = new(StringComparer.Ordinal)
    {
        ["eQuantic.UI.Web.HtmlNode"] = "a node is the object the reconciler reads, `{ tag, attributes, children }`, and HtmlNode.Text is one of its text",
        ["eQuantic.UI.Web.RenderContext"] = "the runtime declares its shape, and a construction is an object that answers no service",
        ["eQuantic.UI.Web.Styling.ClassBuilderExtensions"] = "its functions are `$eq.css`'s own",
        ["eQuantic.UI.Primitives.FrameTick"] = "a tick is its data",
    };

    [Fact]
    public void AClassAPageNames_IsTheRuntimesOrIsRefused()
    {
        var exported = Exported();
        var probes = ContractAssemblies.Read()
            .Where(assembly => assembly.Name.StartsWith("eQuantic.UI", StringComparison.Ordinal) && !CarriesItsSources(assembly.Name))
            .SelectMany(ContractAssemblies.TypesAnAppSees)
            .Where(type => type.DeclaredAccessibility == Accessibility.Public && type.TypeKind is TypeKind.Class or TypeKind.Struct)
            .Where(type => !IsAnException(type))
            .Select(type => (Type: type, Name: Named(type), Statement: Statement(type)))
            .Where(probe => probe.Statement is not null)
            .ToList();
        probes.Should().HaveCountGreaterThan(400, "the family has hundreds of them, and a guard that read few would say little");

        var refused = Refused(probes.Select(probe => probe.Statement!).ToList());

        var neither = probes
            .Where((_, at) => !refused.Contains(at))
            .Where(probe => !exported.Contains(TwinOf(probe.Type)) && !exported.Any(name => name.StartsWith(TwinOf(probe.Type) + "$", StringComparison.Ordinal)))
            .Select(probe => probe.Name)
            .Where(name => !WrittenAsSomethingElse.ContainsKey(name))
            .Order(StringComparer.Ordinal);
        string.Join(Environment.NewLine, neither).Should().BeEmpty(
            "a page that names one of these builds, and the browser has no such name: give it a twin and say so "
            + "([RuntimeProvided]), or mark a type only a host uses [ServerOnly]");

        var unused = WrittenAsSomethingElse.Keys
            .Where(name => probes.All(probe => probe.Name != name)
                || refused.Contains(probes.FindIndex(probe => probe.Name == name))
                || exported.Contains(name[(name.LastIndexOf('.') + 1)..]));
        string.Join(Environment.NewLine, unused).Should().BeEmpty("an exception that is refused, exported or gone is no exception");
    }

    /// <summary>The names the runtime's set exports, from the manifest the bundler wrote.</summary>
    private static HashSet<string> Exported()
    {
        var path = Path.Combine(SdkProbe.RepoRoot(), "src", "eQuantic.UI.Server", "wwwroot", "runtime", "runtime.modules.json");
        File.Exists(path).Should().BeTrue("the Server's build writes the runtime's set, and this suite builds the Server");
        using var manifest = JsonDocument.Parse(File.ReadAllText(path));
        return manifest.RootElement.GetProperty("core").EnumerateArray().Select(name => name.GetString()!)
            .Concat(manifest.RootElement.GetProperty("entries").EnumerateObject().Select(entry => entry.Name))
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Whether the project of <paramref name="assembly"/> packs its sources for eqc: a source library, or an
    /// icon pack, whose glyphs are written where a page names them.</summary>
    private static bool CarriesItsSources(string assembly)
    {
        // Font Awesome's folders separate the set with a dot, `eQuantic.UI.FontAwesome6.Solid`, and its assemblies do not.
        var directory = Directory.GetDirectories(Path.Combine(SdkProbe.RepoRoot(), "src"))
            .FirstOrDefault(each => Path.GetFileName(each).Replace(".", "") == assembly.Replace(".", ""));
        directory.Should().NotBeNull($"{assembly} is a project of this repository");
        return File.Exists(Path.Combine(directory!, "EqSourceLibrary.marker")) || File.Exists(Path.Combine(directory!, "EqIconPack.marker"));
    }

    /// <summary>
    /// The statement of a page that names <paramref name="type"/>: its construction, a call of a static class's first
    /// function or a read of its first member, and a test of a type no code of a page can construct. Null for a static
    /// class with nothing but constants, which are their values.
    /// </summary>
    private static string? Statement(INamedTypeSymbol type)
    {
        var name = Named(type, typeArguments: true);
        if (type.IsStatic)
        {
            var member = type.GetMembers().Where(member => member.DeclaredAccessibility == Accessibility.Public).FirstOrDefault(member =>
                member is IMethodSymbol { MethodKind: MethodKind.Ordinary, IsGenericMethod: false }
                    or IPropertySymbol or IFieldSymbol { HasConstantValue: false })
                ?? type.GetMembers().OfType<IMethodSymbol>().FirstOrDefault(method =>
                    method is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public });
            return member switch
            {
                IMethodSymbol method => $"{name}.{method.Name}{Arguments(method.TypeParameters)}({Passed(method)});",
                { } value => $"_ = {name}.{value.Name};",
                _ => null,
            };
        }
        var constructor = type.IsAbstract || Requires(type) ? null : type.InstanceConstructors
            .Where(each => each.DeclaredAccessibility == Accessibility.Public && !(type.IsRecord && IsACopy(each, type)))
            .OrderBy(each => each.Parameters.Length).FirstOrDefault();
        return constructor is null ? $"_ = o is {name};" : $"_ = new {name}({Passed(constructor)});";
    }

    /// <summary>The lines of a page's code the compiler refused, of <paramref name="statements"/>, one to a line.</summary>
    private static HashSet<int> Refused(IReadOnlyList<string> statements)
    {
        const string Opening = "public class Probe\n{\n    public void Method(object o)\n    {\n";
        var tree = CSharpSyntaxTree.ParseText(Opening + string.Join("\n", statements) + "\n    }\n}\n");
        var compilation = ContractAssemblies.Referenced([tree]);
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => $"{statements[Line(diagnostic.Location)]}: {diagnostic.GetMessage()}")
            .Should().BeEmpty("a probe names its type in C# that compiles");

        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var refused = new HashSet<int>();
        var body = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single().Body!;
        for (var at = 0; at < body.Statements.Count; at++)
        {
            converter.ClearDiagnostics();
            converter.Convert(body.Statements[at]);
            if (converter.Diagnostics.Any(diagnostic => diagnostic.Severity == ConversionSeverity.Error)) refused.Add(at);
        }
        body.Statements.Should().HaveCount(statements.Count, "each probe is one statement, so a refusal says whose it is");
        return refused;

        int Line(Location location) => location.GetLineSpan().StartLinePosition.Line - Opening.Count(c => c == '\n');
    }

    /// <summary>A default for each parameter that has none, cast where an overload would leave it to a guess.</summary>
    private static string Passed(IMethodSymbol method) =>
        string.Join(", ", method.Parameters.Where(parameter => !parameter.IsOptional && !parameter.IsParams)
            .Select(parameter => parameter.RefKind == RefKind.Out ? "out _" : $"default({Written(parameter.Type)})!"));

    private static string Written(ITypeSymbol type) =>
        type.WithNullableAnnotation(NullableAnnotation.None) switch
        {
            ITypeParameterSymbol parameter => Stands(parameter),
            IDynamicTypeSymbol => "object",
            INamedTypeSymbol { IsGenericType: true, IsTupleType: false } generic =>
                Named(generic) + $"<{string.Join(", ", generic.TypeArguments.Select(Written))}>",
            IArrayTypeSymbol array => Written(array.ElementType) + "[]",
            var other => other.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
        };

    private static string Arguments(IReadOnlyCollection<ITypeParameterSymbol> parameters) =>
        parameters.Count == 0 ? "" : $"<{string.Join(", ", parameters.Select(Stands))}>";

    /// <summary>The type written for a type parameter: what it is constrained to, a number for a struct, a string for
    /// anything.</summary>
    private static string Stands(ITypeParameterSymbol parameter) =>
        parameter.HasValueTypeConstraint || parameter.HasUnmanagedTypeConstraint ? "int"
        : parameter.ConstraintTypes.FirstOrDefault() is { } constraint and not ITypeParameterSymbol ? Written(constraint)
        : "string";

    /// <summary>A type's name with its namespace and the types around it.</summary>
    private static string Named(INamedTypeSymbol type, bool typeArguments = false)
    {
        var own = type.Name + (typeArguments ? Arguments(type.TypeParameters) : "");
        return type.ContainingType is { } owner ? $"{Named(owner, typeArguments)}.{own}" : $"{type.ContainingNamespace.ToDisplayString()}.{own}";
    }

    /// <summary>The name a twin has: its own, after the types it is nested in.</summary>
    private static string TwinOf(INamedTypeSymbol type) => type.ContainingType is { } owner ? $"{TwinOf(owner)}${type.Name}" : type.Name;

    private static bool Requires(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (at.GetMembers().Any(member => member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true })) return true;
        return false;
    }

    private static bool IsACopy(IMethodSymbol constructor, INamedTypeSymbol type) =>
        constructor.Parameters.Length == 1 && SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, type);

    /// <summary>An exception crosses as an error that carries the names it is caught by, whatever type it is.</summary>
    private static bool IsAnException(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (at.ToDisplayString() == "System.Exception") return true;
        return false;
    }
}
