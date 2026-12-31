using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every size a component of the transpiled libraries takes holds the size .NET holds when a page gives it as a number
/// (#2425). Their twins are eqc's translation of their C#, which normalizes nothing, so the conversion is called where the
/// number is written: a <c>CodeEditor</c>'s height, a <c>Card</c>'s width and a <c>Spreadsheet</c>'s held the bare number.
/// <para>
/// The members are DERIVED, never listed: every size of every public class of the component library and the
/// spreadsheet's that a page gives, read by reflection, as an argument of the widest constructor or as a public settable
/// or init property. One page builds each with the size given as a number, and the build must write the conversion once
/// for each, so a member added tomorrow is held the day it appears, and one that moves from the one to the other stays held
/// (#2145).
/// </para>
/// </summary>
public class ASizeGivenToATranspiledComponentTests
{
    [Fact]
    public void EverySizeOfATranspiledComponent_GivenAsANumber_IsConverted()
    {
        var members = SizeMembers().ToList();
        members.Select(member => member.Name).Should().Contain(
            ["Card(width)", "CodeDiff.Height", "CodeEditor.Height", "ListView(height)", "TableView(width)", "TreeView(height)",
                "CustomScrollView(width)", "Spreadsheet(height)", "FormulaBar.Width", "NameBox.Width", "StatusBar(width)"],
            "the scan must reach the members #2425 measured, or the count below holds nothing");

        var builds = string.Join("\n", members.Select((member, index) => $"        var built{index} = {member.Built};"));
        var source = $$"""
            using eQuantic.UI.Primitives;

            public sealed class Sizes : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
            {{builds}}
                    return new Spacer();
                }
            }
            """;

        var ts = Compiled(source);

        Regex.Matches(ts, @"\b(SizeValue|TileLength)\.fromFloat\(120\)").Count.Should().Be(members.Count,
            "each size a transpiled component takes is converted where the page gives it as a number, since its twin "
            + $"normalizes nothing: {string.Join(", ", members.Select(member => member.Name))}");
    }

    /// <summary>Every size a page gives a public, concrete, non-generic class of the transpiled libraries: its name, a
    /// constructor's parameter as <c>Type(parameter)</c> and a property as <c>Type.Property</c>, and the C# that builds the
    /// class with that size given as a number.</summary>
    private static IEnumerable<(string Name, string Built)> SizeMembers() =>
        from assembly in new[] { typeof(eQuantic.UI.Components.Card).Assembly, typeof(eQuantic.UI.Spreadsheets.Spreadsheet).Assembly }
        from type in assembly.GetExportedTypes()
        where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && type.GetConstructors().Length > 0
        orderby type.FullName
        from member in Arguments(type).Concat(Properties(type))
        select member;

    /// <summary>The sizes the widest public constructor takes.</summary>
    private static IEnumerable<(string Name, string Built)> Arguments(Type type) =>
        from parameter in Parameters(type)
        where IsASize(parameter.ParameterType)
        select ($"{type.Name}({parameter.Name})", $"new {Named(type)}({Given(type, parameter)})");

    /// <summary>The sizes a page sets in an initializer: the public settable or init properties the type declares.</summary>
    private static IEnumerable<(string Name, string Built)> Properties(Type type) =>
        from property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        where IsASize(property.PropertyType) && property.SetMethod is { IsPublic: true }
        orderby property.Name
        select ($"{type.Name}.{property.Name}", $"new {Named(type)}({Given(type)}) {{ {property.Name} = 120 }}");

    private static bool IsASize(Type type) =>
        (Nullable.GetUnderlyingType(type) ?? type) is var size && (size == typeof(SizeValue) || size == typeof(TileLength));

    private static string Named(Type type) => "global::" + type.FullName!.Replace('+', '.');

    private static ParameterInfo[] Parameters(Type type) => type.GetConstructors()
        .OrderByDescending(constructor => constructor.GetParameters().Length).First().GetParameters();

    /// <summary>The widest public constructor's arguments, each named and given its default, but <paramref name="sized"/>,
    /// which is given the number.</summary>
    private static string Given(Type type, ParameterInfo? sized = null) => string.Join(", ", Parameters(type)
        .Select(parameter => $"{parameter.Name}: {(parameter.Position == sized?.Position ? "120" : "default!")}"));

    /// <summary>The TypeScript the build writes for <paramref name="source"/>, with the libraries referenced.</summary>
    private static string Compiled(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: "Sizes.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.GetFiles(AppContext.BaseDirectory, "eQuantic.UI.*.dll"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(file => (MetadataReference)TestReferences.Of(file));
        var compilation = CSharpCompilation.Create("Sizes", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString()).Should().BeEmpty("the page is C# that compiles");
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        return compiler.CompileSource(source, "Sizes.cs").Single().TypeScript;
    }
}
