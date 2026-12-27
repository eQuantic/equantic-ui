using System;
using System.Collections.Generic;
using System.Linq;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type test of the visual vocabulary's types that are no node asks the value for its class (#3163). A brush held as a
/// <c>Brush</c> was a <c>DrawingPattern</c> whenever it was there, whichever of them it was.
/// </summary>
public class AVocabularyTypeTestConformanceTests
{
    /// <summary>Values of the vocabulary, a number that crosses as one of them, and values that are none.</summary>
    private const string Every = """
        ColorToken ink = new(new Color(1, 2, 3, 255));
        Brush flat = ink;
        SizeValue wide = 12f;
        Space step = 8f;
        object?[] all =
        [
            flat, new LinearGradient(GradientDirection.ToRight, [ink, ink]), new RadialGradient(new Point(0.5f, 0.5f), RadialExtent.FarthestCorner, [ink, ink]), new GridPattern(8, ink),
            new LayeredBrush([flat, new GridPattern(8, ink)]), wide, step, EdgeInsets.All(4), new BoxStyle(), ink, "x", 12f, null, new List<int> { 1 },
        ];
        Func<Func<object?, bool>, string> each = ask => string.Join("", all.Select(value => ask(value) ? "1" : "0"));

        """;

    [SkippableTheory]
    [InlineData("Brush")]
    [InlineData("SolidBrush")]
    [InlineData("Gradient")]
    [InlineData("LinearGradient")]
    [InlineData("RadialGradient")]
    [InlineData("Pattern")]
    [InlineData("GridPattern")]
    [InlineData("DrawingPattern")]
    [InlineData("LayeredBrush")]
    [InlineData("SizeValue")]
    [InlineData("Space")]
    [InlineData("EdgeInsets")]
    [InlineData("BoxStyle")]
    [InlineData("ColorToken")]
    public void OnlyAValueOfTheType_IsOne(string type) =>
        Same($"{Every}return each(o => o is {type}) + \"|\" + each(o => o is not {type}) + \"|\" + all.OfType<{type}>().Count();");

    [SkippableTheory]
    [InlineData("Brush brush = new GridPattern(8, ink); return (brush is DrawingPattern) + \"|\" + (brush is Pattern) + \"|\" + ((brush as GridPattern)?.Cell ?? -1);")]
    [InlineData("Brush brush = ink; return brush switch { Gradient => \"gradient\", Pattern => \"pattern\", SolidBrush => \"solid\", _ => \"other\" };")]
    [InlineData("Brush brush = new LinearGradient(GradientDirection.ToRight, [ink, ink]); return brush is Gradient { Stops.Count: 2 } ? \"two\" : \"no\";")]
    [InlineData("Brush? brush = null; return (brush is Brush) + \"|\" + (brush is SolidBrush);")]
    [InlineData("SizeValue wide = 12f; SizeValue? none = null; return (wide is SizeValue) + \"|\" + (none is SizeValue);")]
    [InlineData("Color? some = new Color(1, 2, 3, 255); Color? none = null; return (some is Color) + \"|\" + (none is Color);")]
    public void OneHeldAsItsBase_SaysWhichItIs(string program) => Same($"ColorToken ink = new(new Color(1, 2, 3, 255));\n{program}");

    /// <summary>A type whose value crosses as its data alone, a colour or a curve, has no class in the browser to ask, so the build
    /// refuses the test: any value was one of them.</summary>
    [Fact]
    public void OneThatIsItsDataAlone_IsRefused()
    {
        var data = typeof(VisualNode).Assembly.GetExportedTypes().Where(type => type.IsDefined(typeof(TwinIsDataAttribute), false)).ToList();
        data.Should().Contain([typeof(Color), typeof(Curve)]);

        foreach (var type in data)
            ConformanceRunner.AssertStatementsRefusedByTheBuild($"object value = 1; return value is {type.FullName};", "EQ2004",
                ConformanceRunner.VocabularyPrelude);
    }

    /// <summary>What a test of the vocabulary's names has to be: a class of the browser's, standing over the class of the one it
    /// extends. One that is an object there would throw where the page asks, and one over another base would say no.</summary>
    [SkippableFact]
    public void EveryClassATestNames_IsAClassOfTheBrowsers_OverTheOneItExtends()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var exports = ConformanceRunner.RuntimeExports.Value.ToHashSet(StringComparer.Ordinal);
        var named = typeof(VisualNode).Assembly.GetExportedTypes().Where(IsAskedByItsClass).ToList();
        named.Should().Contain([typeof(DrawingPattern), typeof(SizeValue), typeof(BoxStyle)]);

        named.Where(type => !exports.Contains(type.Name)).Select(type => type.Name).Should().BeEmpty("a page that tests for one imports it");
        ConformanceRunner.RuntimeExportKinds(named.Select(type => type.Name)).Where(kind => kind.Value != "function").Select(kind => kind.Key)
            .Should().BeEmpty("instanceof asks a class");
        ConformanceRunner.RuntimeExportsThatStandOverNo(named.Where(type => type.BaseType is { } above && above.Assembly == type.Assembly
                && !typeof(VisualNode).IsAssignableFrom(type) && !above.IsGenericType)
            .ToDictionary(type => type.Name, type => type.BaseType!.Name)).Should().BeEmpty("a value of a class is one of its base's too");
    }

    /// <summary>The compiler's rule, asked of the types themselves: a class or a struct of the vocabulary the browser has, whose twin
    /// is neither its data nor a shape.</summary>
    private static bool IsAskedByItsClass(Type type) =>
        type is { IsInterface: false, IsEnum: false, IsNested: false, IsGenericTypeDefinition: false, Namespace: { } space }
        && !(type.IsAbstract && type.IsSealed)
        && (space == "eQuantic.UI.Primitives" || space.StartsWith("eQuantic.UI.Primitives.", StringComparison.Ordinal))
        && !typeof(Attribute).IsAssignableFrom(type) && !typeof(Delegate).IsAssignableFrom(type) && !typeof(Exception).IsAssignableFrom(type)
        && !type.IsDefined(typeof(ServerOnlyAttribute), false) && !type.IsDefined(typeof(TwinIsDataAttribute), false);

    private static void Same(string program)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(program);
    }
}
