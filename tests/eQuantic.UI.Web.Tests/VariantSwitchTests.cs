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
/// <para>
/// The icon button and the chip are held the same way (#2997): neither reads a colour of the theme, the icon button names
/// no kind but its default, and the chip names a kind only where the kind is behaviour (which one is pressed, which leads
/// with a check, which has a remove glyph).
/// </para>
/// <para>
/// So are the checkbox, the radio group, the switch and the slider (#2998), and what they share: none reads a colour of
/// the theme.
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

    private static string ButtonSource() => Source("Button.cs");

    private static string Source(string component)
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !File.Exists(Path.Combine(here.FullName, "Directory.Build.props"))) here = here.Parent;
        return File.ReadAllText(Path.Combine(here!.FullName, "src", "eQuantic.UI.Components", component));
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
    public void IconButton_DecidesNothingByItsKind()
    {
        Decisions<IconButtonKind>(Source("IconButton.cs")).Should().BeEmpty(
            "what a kind looks like is the recipe its slot states; the default is the constructor's parameter");
        Decisions<Variant>(Source("IconButton.cs")).Should().OnlyContain(named => named == "Variant.Primary",
            "an icon button has no variant: it names the one its theme's roles resolve in");
        ThemeColourReads(Source("IconButton.cs")).Should().BeEmpty("an icon button writes no colour of the theme");
    }

    [Fact]
    public void Chip_NamesAKindOnlyWhereItIsBehaviour()
    {
        Decisions<ChipKind>(Source("Chip.cs")).Should().BeEquivalentTo(["ChipKind.Filter", "ChipKind.Input", "ChipKind.Tag"],
            "a filter chip toggles (pressed, checked while selected, said as such), an input chip has a remove glyph, and a tag is no control");
        Decisions<Variant>(Source("Chip.cs")).Should().BeEmpty(
            "a chip decides nothing by its variant; its default is the constructor's parameter");
        ThemeColourReads(Source("Chip.cs")).Should().BeEmpty("a chip writes no colour of the theme");
    }

    [Theory]
    [InlineData("Checkbox.cs")]
    [InlineData("RadioGroup.cs")]
    [InlineData("Switch.cs")]
    [InlineData("Slider.cs")]
    [InlineData("SelectionParts.cs")]
    public void ASelectionControl_WritesNoColourOfTheTheme(string component)
    {
        ThemeColourReads(Source(component)).Should().BeEmpty($"each part of {component} takes its look from the slot");
        Decisions<Variant>(Source(component)).Should().OnlyContain(named => named == "Variant.Primary",
            "it names the variant its parts' roles resolve in, or its own default, and decides nothing by one");
    }

    /// <summary>The colours of the theme the source reads, as the compiler binds them: a member of
    /// <see cref="IAppTheme"/> that answers a colour, or a variant's colours.</summary>
    private static List<string> ThemeColourReads(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options);
        var compilation = CSharpCompilation.Create("Reading", [tree],
            [TestReferences.Of(typeof(object).Assembly.Location), TestReferences.Of(typeof(IAppTheme).Assembly.Location),
             TestReferences.Of(typeof(System.Runtime.GCSettings).Assembly.Location)]);
        var model = compilation.GetSemanticModel(tree);
        return tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
            .Where(access => (model.GetSymbolInfo(access).Symbol ?? model.GetSymbolInfo(access).CandidateSymbols.FirstOrDefault())
                                 is { ContainingType.Name: nameof(IAppTheme) } member
                             && member is IPropertySymbol { Type.Name: nameof(ColorToken) } or IMethodSymbol { Name: nameof(IAppTheme.Colors) })
            .Select(access => access.ToString())
            .ToList();
    }

    [Fact]
    public void TheInstrument_FindsAThemeColour_WhereThereIsOne()
    {
        const string before = """
            using eQuantic.UI.Primitives;
            class C
            {
                void Build(IAppTheme theme)
                {
                    var fill = theme.Colors(Variant.Primary).Subtle;
                    var muted = theme.TextMuted;
                }
            }
            """;

        ThemeColourReads(before).Should().BeEquivalentTo(["theme.Colors", "theme.TextMuted"]);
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
