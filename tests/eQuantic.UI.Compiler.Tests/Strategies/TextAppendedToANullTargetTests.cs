using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// The form a <c>+=</c> of text takes (#2665): JavaScript's own where the target holds a text for certain, and a write from the
/// empty text where it may hold none. What each answers is <c>NullTextAppendedConformanceTests</c>' to say.
/// </summary>
public class TextAppendedToANullTargetTests
{
    [Theory]
    [InlineData("var s = \"x\"; s += \"a\";", "s += 'a'")]
    [InlineData("string? s = null; s += \"a\";", "s = (s ?? '') + 'a'")]
    [InlineData("string? s = null; s += 1;", "s = (s ?? '') + 1")]
    [InlineData("var a = new string[2]; var i = 0; a[i] += \"a\";", "a[i] = (a[$eq.collections.arrayIndex(a, i)] ?? '') + 'a'")]
    [InlineData("var n = 1; n += 2;", "n = n + 2 | 0")]
    [InlineData("string? s = \"x\"; System.Action add = () => s += \"a\";", "s += 'a'")]
    [InlineData("var parts = new System.Collections.Generic.List<string>(); var s = \"\"; foreach (var part in parts) s += part;", "s += part")]
    [InlineData("var s = \"\"; foreach (var word in \"a b\".Split(' ')) s += word;", "s += word")]
    [InlineData("var s = \"\"; var words = new string[2]; foreach (var word in words) s += word;", "s += word ?? ''")]
    [InlineData("var s = \"\"; foreach (var part in new System.Collections.Generic.List<string?>()) if (part is not null) s += part;", "s += part;")]
    [InlineData("foreach (var part in new System.Collections.Generic.List<string>()) { System.Func<string> path = () => \"/\" + part; }", "'/' + part")]
    public void TheEmptyTextIsWritten_WhereTheTargetMayHoldNone(string statements, string written) =>
        TestHelper.ConvertCodeBlock($"{{\n#nullable enable\n{statements}\n}}").Should().Contain(written);

    /// <summary>The indexes of an entry behind a guard run once, however many there are.</summary>
    [Fact]
    public void TheIndexesBehindAGuard_AreWrittenOnce() =>
        TestHelper.ConvertCodeBlock("{\n#nullable enable\nstring[,]? grid = null; var i = 0; grid?[i++, 0] += \"a\";\n}")
            .Split("$old + 1").Should().HaveCount(2);

    /// <summary>A loop over a field's array: one written with its elements holds what its type says, and a new array's are
    /// null until something writes them.</summary>
    [Theory]
    [InlineData("static readonly string[] Words = [\"a\", \"b\"];", "s += word;")]
    [InlineData("static readonly string[] Words = { \"a\", \"b\" };", "s += word;")]
    [InlineData("static readonly string[] Words = new string[2];", "s += word ?? '';")]
    [InlineData("static readonly string[] Words = { \"a\" }; static Sample() { Words = new string[2]; }", "s += word ?? '';")]
    [InlineData("static readonly string[] Words = { \"a\" }; static Sample() { System.Console.WriteLine(Words); }", "s += word;")]
    [InlineData("static string[] Words = [\"a\", \"b\"];", "s += word ?? '';")]
    public void ALoopOverAFieldsArray_BelievesTheElementsItWasWrittenWith(string field, string written) =>
        TestHelper.ConvertClass($"#nullable enable\n{field}\nstring Of() {{ var s = \"\"; foreach (var word in Words) s += word; return s; }}")
            .Should().Contain(written);
}
