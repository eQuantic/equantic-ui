using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.CodeGen;

/// <summary>
/// End to end through the authoritative harness: the author's parentheses are re-derived by the
/// writer — redundant pairs go, necessary pairs stay, and a pair JavaScript needs that C# did not
/// is put in.
/// </summary>
public class ParenthesesEmissionTests
{
    [Theory]
    // A `string` is left bare in a project with nullable on, and one that may be null reads as nothing, in parentheses of its own.
    [InlineData("var r = ((name)) + \"x\";", "let r = this.name + 'x';")]
    [InlineData("Func<string?, string> r = n => ((n)) + \"x\";", "let r = (n) => (n ?? '') + 'x';")]
    [InlineData("var r = (list1).Count;", "let r = this.list1.length;")]
    [InlineData("var r = (list1.Count) + 1;", "let r = this.list1.length + 1 | 0;")]
    [InlineData("var r = (list1.Count + 1.5) * 2;", "let r = (this.list1.length + 1.5) * 2;")]
    [InlineData("var r = FetchValue((name + \"x\"));", "let r = this.fetchValue(this.name + 'x');")]
    [InlineData("var r = (status == Status.Active ? list1 : list2).Count;",
                "let r = (this.status === 'active' ? this.list1 : this.list2).length;")]
    // ToString lowers through a template strategy (`String(…)`): an UNMIGRATED consumer, so the
    // author's parentheses around a number stay — which is also what keeps `(1).x` parsing.
    [InlineData("var r = (1).ToString();", "let r = String((1));")]
    // A list's text is its type's name, as Object.ToString writes it, its receiver refused through null.
    [InlineData("var r = (list1).ToString();",
                "let r = $eq.receiver(this.list1) == null ? '' : 'System.Collections.Generic.List`1[System.String]';")]
    public void AuthorParentheses_AreRederived(string code, string expected)
    {
        TestHelper.ConvertCodeBlock(code).Trim().Should().Be(expected);
    }
}
