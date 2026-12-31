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
    [InlineData("object o = (1, 0.1f);", "let o = $eq.held((($t) => $eq.boxedAt([$t[0], $eq.box($t[1], 'System.Single')], 1))([1, Math.fround(0.1)]), ($v) => $eq.text.tuple($v, ['int32', 'single']));")]
    [InlineData("var t = (1, 2); object o = t;", "let o = $eq.held([...t], ($v) => $eq.text.tuple($v, ['int32', 'int32']));")]
    [InlineData("object o = new[] { 1 };", "let o = $eq.reference([1], 'System.Int32[]');")]
    [InlineData("object o = new List<int>();", "let o = $eq.reference([], 'System.Collections.Generic.List`1[System.Int32]');")]
    [InlineData("object o = new { A = 1 };", "let o = $eq.held($eq.anonymous({ a: 1 }), ($v) => $eq.text.record($v, '', [['A', 'int32']]));")]
    [InlineData("dynamic d = (1, \"a\");", "let d = $eq.held([1, 'a'], ($v) => $eq.text.tuple($v, ['int32']));")]
    [InlineData("IComparable c = (1, 2);", "let c = $eq.held([1, 2], ($v) => $eq.text.tuple($v, ['int32', 'int32']));")]
    [InlineData("IEnumerable<int> xs = new List<int>().Where(x => x > 1); object o = (xs, 1);", "($v) => $eq.text.tuple($v, [$eq.text.collection, 'int32']));")]
    [InlineData("object o = () => 1;", "let o = $eq.held(() => 1, 'System.Func`1[System.Int32]');")]
    [InlineData("List<int>? xs = null; object f = 1; object o = xs ?? f;", "xs != null ? $eq.reference(xs, 'System.Collections.Generic.List`1[System.Int32]') : f")]
    [InlineData("(List<int> A, int B) t = (new(), 1); (IReadOnlyList<int> A, int B) u = t;", "$eq.held(t[0], 'System.Collections.Generic.List`1[System.Int32]')")]
    [InlineData("(IReadOnlyList<int> A, int B) t = ([], 1);", "let t = [$eq.held([], 'System.Int32[]'), 1];")]
    [InlineData("(ICollection<int> A, int B) t = ([1], 1);", "let t = [$eq.held([1], 'System.Collections.Generic.List`1[System.Int32]'), 1];")]
    public void WhereItsTypeIsForgotten_ItIsToldItsText(string body, string written) =>
        Lines(body).Should().Contain(written);

    [Theory]
    [InlineData("object o = \"a\";", "let o = 'a';")]
    [InlineData("object o = 1;", "let o = 1;")]
    [InlineData("IReadOnlyList<int> xs = new List<int>();", "let xs = [];")]
    [InlineData("var n = new List<int>().Where(x => x > 1).Count();", "let n = $eq.query.count($eq.query.where([], (x) => x > 1));")]
    [InlineData("var s = string.Join(\",\", new List<int>());", "let s = $eq.text.join(',', [], ")]
    [InlineData("var b = (1, 2).Equals((object)(1, 2));", null)]
    [InlineData("List<int>? xs = null; IReadOnlyList<int> f = new int[1]; var ys = xs ?? f;", "let ys = xs ?? f;")]
    [InlineData("object o = System.Threading.Tasks.Task.CompletedTask;", null)]
    [InlineData("Action a = () => { }; a();", "let a = () => {};")]
    [InlineData("var s = string.Concat(new List<int>(), \"a\");", null)]
    [InlineData("static string Show<T>(in T value) => \"\" + value; static string Outer<T>(in T value) => Show(in value);", "return show(value);")]
    [InlineData("IReadOnlyList<int> xs = [1, 2];", "let xs = [1, 2];")]
    [InlineData("(List<int> A, int[] B) t = ([1], [2]);", "let t = [[1], [2]];")]
    [InlineData("static string Of<T>(T one) { (IReadOnlyList<T> A, int B) t = ([one], 1); return \"\" + t.B; }", "let t = [[one], 1];")]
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

    /// <summary>In the invariant culture too, where the formatter read a list nobody told as the tuple it looks like.</summary>
    [Theory]
    [InlineData("var s = FormattableString.Invariant($\"{xs}\");")]
    [InlineData("var s = string.Create(System.Globalization.CultureInfo.InvariantCulture, $\"{xs}\");")]
    public void ACollectionHeldAsAnInterface_WritesItInAnInvariantHoleToo(string body) =>
        Lines("IReadOnlyList<int> xs = new List<int>(); " + body).Should().Contain("$eq.text.collection(").And.NotContain("$eq.text.format(");

    private static string Lines(string body) => TestHelper.ConvertCodeBlock($"{{ {body} }}");
}
