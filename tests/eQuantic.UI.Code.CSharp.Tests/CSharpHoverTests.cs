using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What the service says of the place under the pointer or the caret.</summary>
public class CSharpHoverTests
{
    private static async Task<(CodeHover? Said, CodeDocument Document)> OverAsync(string marked, CSharpProject? project = null)
    {
        var (document, caret) = Asked.At(marked);
        return (await (project ?? new CSharpProject()).File("Program.cs").HoverAsync(document, caret, default), document);
    }

    [Fact]
    public async Task AName_SaysTheOverloadItCalls_AndItsDocumentation()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", """
            class Circle
            {
                /// <summary>By a number.</summary>
                public void Grow(int by) { }
                /// <summary>By a <c>word</c>, see <see cref="Circle"/>.</summary>
                /// <returns>Whether it grew.</returns>
                public bool Grow(string by) => true;
            }
            """);

        var (said, document) = await OverAsync("class P { void M(Circle c) { c.Gr|ow(\"twice\"); } }", project);

        said!.Signature.Should().Be("bool Circle.Grow(string by) (+ 1 overload)");
        said.Text.Should().Be("By a word, see Circle.\n\nReturns:\n  Whether it grew.");
        document.TextIn(said.Range).Should().Be("Grow");
    }

    [Theory]
    [InlineData("class P { void M(string s) { s|.ToString(); } }", "s", "(parameter) string s")]
    [InlineData("class P { void M(string s) { s.|ToString(); } }", "ToString", "string string.ToString() (+ 1 overload)")]
    [InlineData("class P { void M() { int count = 1; { var text = \"\"; } count|++; } }", "count", "(local variable) int count")]
    public async Task ACaretAtTheEndOfAName_IsOnIt(string code, string named, string signature)
    {
        var (said, document) = await OverAsync(code);

        document.TextIn(said!.Range).Should().Be(named);
        said.Signature.Should().Be(signature);
    }

    [Theory]
    [InlineData("class P { void M() { // na|me\n } }")]
    [InlineData("class P { void M() { }| }")]
    [InlineData("cla|ss P { }")]
    [InlineData("class P { void M() { Miss|ing(); } }")]
    [InlineData("|")]
    public async Task WhereNothingIsNamed_NothingIsSaid(string code) => (await OverAsync(code)).Said.Should().BeNull();
}
