using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A number converted to a vocabulary size holds, in the browser, the size .NET holds, wherever the value lands (#2425).
/// <c>SizeValue</c>'s and <c>TileLength</c>'s conversions from a number pass the number through, because the
/// vocabulary's hand-written twins normalize it themselves (<c>SizeValue.from</c>). Code eqc writes normalizes nothing:
/// a local, a parameter, a returned value or an array element held the bare number, and reading its <c>Kind</c> or
/// <c>Value</c> read nothing. The conversion is now called wherever the value does not land in a hand-written twin.
/// </summary>
public class ASizeFromANumberConformanceTests
{
    [SkippableTheory]
    // ---- held by code eqc writes: the conversion is called ----
    [InlineData("SizeValue s = 300; return s.Kind;")]
    [InlineData("SizeValue s = 300; return s.Value;")]
    [InlineData("SizeValue? s = 300; return s?.Value;")]
    [InlineData("float Of(SizeValue s) => s.Value; return Of(120);")]
    [InlineData("Func<SizeValue, SizeKind> kind = s => s.Kind; return kind(120);")]
    [InlineData("SizeValue Make() => 64; return Make().Kind;")]
    [InlineData("SizeValue[] sizes = { 10, 20 }; return sizes[1].Value;")]
    [InlineData("var wide = true; SizeValue s = wide ? 300 : SizeValue.Hug; return s.Kind;")]
    [InlineData("var s = (SizeValue)48; return s.Kind;")]
    [InlineData("foreach (SizeValue s in new float[] { 7 }) return s.Kind; return SizeKind.Hug;")]
    [InlineData("TileLength t = 30; return t.IsAuto;")]
    [InlineData("TileLength t = 30; return t.Value;")]
    // ---- a copy made with a new size: eqc writes it as a new twin, which normalizes it ----
    [InlineData("return (new BoxStyle() with { Width = 120 }).Width.Kind;")]
    [InlineData("var style = new BoxStyle { Width = SizeValue.Fill }; return (style with { Height = 40 }).Height.Value;")]
    // ---- handed to a hand-written twin: it passes through, and the twin normalizes it ----
    [InlineData("return new BoxStyle { Width = 120 }.Width.Kind;")]
    [InlineData("return new BoxStyle { Height = 80 }.Height.Value;")]
    [InlineData("return new ImagePattern(\"a.png\", 30).Width.Value;")]
    public void ASizeFromANumberHoldsTheSizeDotNetHolds(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>
    /// A number handed to the construction of a node twin crosses as the number it is, as every <c>Width = 120</c> the
    /// samples emit always has, and the twin normalizes it: an argument of its constructor, and a member its initializer
    /// assigns, a <c>with</c>'s included, which eqc writes as a new twin. A value held by code eqc writes is converted.
    /// </summary>
    [Fact]
    public void ANumberHandedToANodesConstructionCrossesAsItIs_AndOneHeldByCodeEqcWritesIsConverted()
    {
        var built = Transpiler.TranspileStatements(
            "var style = new BoxStyle { Width = 120 }; var copy = style with { Height = 80 }; "
            + "var tile = new ImagePattern(\"a.png\", 30); return 0;",
            ConformanceRunner.VocabularyPrelude);
        built.Should().NotContain("fromFloat", "a node twin's construction normalizes the number itself");

        var held = Transpiler.TranspileStatements("SizeValue s = 120; return s;", ConformanceRunner.VocabularyPrelude);
        held.Should().Contain("SizeValue.fromFloat(120)", "a local is held by code eqc writes, which normalizes nothing");
    }

    /// <summary>
    /// A component of the library eqc transpiles holds what its C# is handed, as the page's own code does: its twin is
    /// eqc's translation of its C#, and normalizes nothing. <c>Card.Width</c> held the bare number.
    /// </summary>
    [SkippableTheory]
    [InlineData("return new Card(new Spacer()) { Width = 120 }.Width.Kind;")]
    [InlineData("return new Card(new Spacer()) { Width = 120 }.Width.Value;")]
    [InlineData("var card = new Card(new Spacer()) { Width = SizeValue.Fill }; return card.Width.Kind;")]
    [InlineData("return UI.CustomScrollView(new List<Sliver>(), height: 300).Height.Kind;")]
    [InlineData("return UI.CustomScrollView(new List<Sliver>(), width: 120, height: 300).Width.Value;")]
    public void ASizeFromANumberHandedToATranspiledComponentHoldsTheSizeDotNetHolds(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements,
            prelude: ConformanceRunner.VocabularyPrelude + " using eQuantic.UI.Components;");
    }
}
