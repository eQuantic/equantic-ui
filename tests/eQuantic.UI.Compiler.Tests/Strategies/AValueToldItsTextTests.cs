using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// Where a value is told the text .NET writes for it, on its way to where its static type is forgotten (#2883, #2987, #2992),
/// and where it is not: a call of LINQ takes every list as an interface and only reads its items. What the browser answers with
/// what it is told, beside .NET's answer, is the conformance suite's (<c>AValueHeldAsAnObjectIsItsTextConformanceTests</c>).
/// </summary>
public class AValueToldItsTextTests
{
    [Theory]
    [InlineData("object o = (1, 0.1f);", "let o = $eq.held([1, Math.fround(0.1)], ($v) => $eq.text.tuple($v, ['int32', 'single']));")]
    [InlineData("var t = (1, 2); object o = t;", "let o = $eq.held([...t], ($v) => $eq.text.tuple($v, ['int32', 'int32']));")]
    [InlineData("object o = new[] { 1 };", "let o = $eq.reference([1], 'System.Int32[]');")]
    [InlineData("object o = new List<int>();", "let o = $eq.reference([], 'System.Collections.Generic.List`1[System.Int32]');")]
    [InlineData("object o = new { A = 1 };", "let o = $eq.held($eq.anonymous({ a: 1 }), ($v) => $eq.text.record($v, '', [['A', 'int32']]));")]
    [InlineData("dynamic d = (1, \"a\");", "let d = $eq.held([1, 'a'], ($v) => $eq.text.tuple($v, ['int32']));")]
    [InlineData("IComparable c = (1, 2);", "let c = $eq.held([1, 2], ($v) => $eq.text.tuple($v, ['int32', 'int32']));")]
    public void WhereItsTypeIsForgotten_ItIsToldItsText(string body, string written) =>
        Lines(body).Should().Contain(written);

    [Theory]
    [InlineData("object o = \"a\";", "let o = 'a';")]
    [InlineData("object o = 1;", "let o = 1;")]
    [InlineData("IReadOnlyList<int> xs = new List<int>();", "let xs = [];")]
    [InlineData("var n = new List<int>().Where(x => x > 1).Count();", "let n = $eq.query.count($eq.query.where([], (x) => x > 1));")]
    [InlineData("var s = string.Join(\",\", new List<int>());", "let s = $eq.text.join(',', [], ")]
    [InlineData("var b = (1, 2).Equals((object)(1, 2));", null)]
    public void WhereNothingAsksItsText_NothingIsTold(string body, string? written)
    {
        var js = Lines(body);

        js.Should().NotContain("$eq.held(").And.NotContain("$eq.reference(");
        if (written is not null) js.Should().Contain(written);
    }

    [Fact]
    public void AVariableLent_IsLentAsItIs()
    {
        var js = Lines("static void Swap<T>(ref T a, ref T b) { } static void Make<T>(out T a) { a = default!; } var a = new[] { 1 }; var b = new[] { 2 }; Swap(ref a, ref b); Make(out a);");

        js.Should().NotContain("$eq.held(").And.NotContain("$eq.reference(");
    }

    [Fact]
    public void ACollectionHeldAsAnInterface_WritesOneTextOfItsOwn() =>
        Lines("IReadOnlyList<int> xs = new List<int>(); var s = \"a\" + xs; var t = $\"{xs}\"; var u = xs.ToString();")
            .Should().Contain("let s = 'a' + $eq.text.collection(xs);").And.Contain("let t = `${$eq.text.collection(xs)}`;").And.Contain("let u = $eq.text.collection(");

    private static string Lines(string body) => TestHelper.ConvertCodeBlock($"{{ {body} }}");
}
