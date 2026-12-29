using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A button decides nothing by its variant (#2568, D6): the kind it is, a fill or none, an outline or none, what a hover
/// paints, is the recipe its slot states for the variant, and <c>Button.cs</c> names no member of <see cref="Variant"/>
/// but the default of its constructor's parameter. Read as the compiler binds it, from the file: a reference to a member of
/// the enum is a decision by the variant, whichever way it is spelled (a comparison, a pattern, a switch's arm).
/// <para>
/// A/B (<c>docs/PROVING.md</c>): the file as it stood before the recipes (a <c>Variant is Outline or Ghost or Link</c>
/// for the fill, a <c>switch</c> on the variant for the hover) fails this reader, which is held by a snippet of that shape
/// in <see cref="TheInstrument_FindsASwitchOnTheVariant_WhereThereIsOne"/>, and the file as it is passes it.
/// </para>
/// <para>
/// It decides nothing by its size either (#2570): what a size looks like is the look its ladder states, and the one member
/// of <see cref="SizeVariant"/> the file names is the component's own default, handed to the theme's. The file as it stood
/// before asked whether the size was XLarge to choose a shape, which fails that reading.
/// </para>
/// </summary>
public class VariantSwitchTests
{
    /// <summary>The members of <typeparamref name="TEnum"/> the source refers to, outside a parameter's default, as the compiler
    /// binds them.</summary>
    private static List<string> Decisions<TEnum>(string source)
        where TEnum : struct, Enum
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options);
        var compilation = CSharpCompilation.Create("Reading", [tree],
            [TestReferences.Of(typeof(object).Assembly.Location), TestReferences.Of(typeof(TEnum).Assembly.Location),
             TestReferences.Of(typeof(System.Runtime.GCSettings).Assembly.Location)]);
        var model = compilation.GetSemanticModel(tree);
        return tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
            .Where(access => model.GetSymbolInfo(access).Symbol is IFieldSymbol { IsConst: true } field
                             && field.ContainingType.Name == typeof(TEnum).Name)
            .Where(access => access.FirstAncestorOrSelf<ParameterSyntax>() is null)
            .Select(access => access.ToString())
            .ToList();
    }

    private static string ButtonSource()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !File.Exists(Path.Combine(here.FullName, "Directory.Build.props"))) here = here.Parent;
        return File.ReadAllText(Path.Combine(here!.FullName, "src", "eQuantic.UI.Components", "Button.cs"));
    }

    [Fact]
    public void Button_NamesNoVariant_ButItsConstructorsDefault()
    {
        Decisions<Variant>(ButtonSource()).Should().BeEmpty(
            "a button's kind is the recipe its slot states for its variant; a decision made here by the variant is one a theme cannot state");
        ButtonSource().Should().Contain("Variant variant = Variant.Primary", "the default is the one member the constructor names");
    }

    [Fact]
    public void Button_NamesNoSize_ButItsOwnDefault()
    {
        Decisions<SizeVariant>(ButtonSource()).Should().Equal(["SizeVariant.Medium"],
            "what a size looks like is data the theme states; the one size named is the component's default, which the theme's beats");
    }

    [Fact]
    public void TheInstrument_FindsASwitchOnTheVariant_WhereThereIsOne()
    {
        const string before = """
            using eQuantic.UI.Primitives;
            class B
            {
                Variant Variant { get; init; }
                void Build()
                {
                    var filled = !(Variant is Variant.Outline or Variant.Ghost or Variant.Link);
                    var hover = Variant switch { Variant.Link => 0, Variant.Outline or Variant.Ghost => 1, _ => 2 };
                    if (Variant == Variant.Link) hover = 3;
                }
            }
            """;

        Decisions<Variant>(before).Should().BeEquivalentTo(["Variant.Outline", "Variant.Ghost", "Variant.Link", "Variant.Link", "Variant.Outline",
            "Variant.Ghost", "Variant.Link"], "each member of the enum the file names, spelled as it is");
    }
}
