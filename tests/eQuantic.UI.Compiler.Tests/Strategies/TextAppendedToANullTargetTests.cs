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
    [InlineData("var a = new string[2]; var i = 0; a[i] += \"a\";", "a[i] = (a[i] ?? '') + 'a'")]
    [InlineData("var n = 1; n += 2;", "n = n + 2 | 0")]
    public void TheEmptyTextIsWritten_WhereTheTargetMayHoldNone(string statements, string written) =>
        TestHelper.ConvertCodeBlock($"{{\n#nullable enable\n{statements}\n}}").Should().Contain(written);
}
