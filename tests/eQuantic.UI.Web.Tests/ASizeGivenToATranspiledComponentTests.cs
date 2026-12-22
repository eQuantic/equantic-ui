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
/// number is written: <c>CodeEditor.Height</c>, <c>Card.Width</c> and <c>Spreadsheet.Width</c> held the bare number.
/// <para>
/// The members are DERIVED, never listed: every public settable or init size of every public class of the component
/// library and the spreadsheet's, read by reflection. One page builds each with the size given as a number, and the
/// build must write the conversion once for each, so a member added tomorrow is held the day it appears.
/// </para>
/// </summary>
public class ASizeGivenToATranspiledComponentTests
{
    [Fact]
    public void EverySizeOfATranspiledComponent_GivenAsANumber_IsConverted()
    {
        var members = SizeMembers().ToList();
        members.Select(member => $"{member.Type.Name}.{member.Property.Name}").Should().Contain(
            ["Card.Width", "CodeDiff.Height", "CodeEditor.Height", "ListView.Height", "TableView.Width", "TreeView.Height",
                "CustomScrollView.Width", "Spreadsheet.Height", "FormulaBar.Width", "NameBox.Width", "StatusBar.Width"],
            "the scan must reach the members #2425 measured, or the count below holds nothing");

        var builds = string.Join("\n", members.Select((member, index) =>
            $"        var built{index} = new {Named(member.Type)}({Arguments(member.Type)}) {{ {member.Property.Name} = 120 }};"));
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
            + $"normalizes nothing: {string.Join(", ", members.Select(member => $"{member.Type.Name}.{member.Property.Name}"))}");
    }

    /// <summary>Every public settable or init size of every public, concrete, non-generic class of the transpiled
    /// libraries.</summary>
    private static IEnumerable<(Type Type, PropertyInfo Property)> SizeMembers() =>
        from assembly in new[] { typeof(eQuantic.UI.Components.Card).Assembly, typeof(eQuantic.UI.Spreadsheets.Spreadsheet).Assembly }
        from type in assembly.GetExportedTypes()
        where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && type.GetConstructors().Length > 0
        from property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        where IsASize(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType)
            && property.SetMethod is { IsPublic: true }
        orderby type.FullName, property.Name
        select (type, property);

    private static bool IsASize(Type type) => type == typeof(SizeValue) || type == typeof(TileLength);

    private static string Named(Type type) => "global::" + type.FullName!.Replace('+', '.');

    /// <summary>The widest public constructor's parameters, each named and given its default.</summary>
    private static string Arguments(Type type) => string.Join(", ", type.GetConstructors()
        .OrderByDescending(constructor => constructor.GetParameters().Length).First()
        .GetParameters().Select(parameter => $"{parameter.Name}: default!"));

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
