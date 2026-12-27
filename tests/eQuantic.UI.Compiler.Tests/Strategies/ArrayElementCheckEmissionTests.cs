using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// An element of an array of numbers is written with its position checked where the write stands, and the runtime's function
/// called only to refuse it (#3249): a call for each element is what a loop in Firefox spent its time in. What each shape
/// answers is <c>NumberLoopConformanceTests</c>'s.
/// </summary>
public class ArrayElementCheckEmissionTests
{
    [Theory]
    [InlineData("var a = new double[2]; var i = 0; var v = 1.5; a[i] = v;",
        "(a[i >= 0 && i < a?.length ? i : $eq.collections.arrayIndex(a, i)] = v);")]
    [InlineData("var a = new double[2]; a[1] = 2.5;", "(a[1 < a?.length ? 1 : $eq.collections.arrayIndex(a, 1)] = 2.5);")]
    [InlineData("var a = new bool[2]; uint i = 0; a[i] = true;", "(a[i >= 0 && i < a?.length ? i : $eq.collections.arrayIndex(a, i)] = true);")]
    [InlineData("var a = new double[2]; var i = 0; var v = 1.5; a[i] = v * 2;",
        "{ const $0 = a, $1 = i, $2 = v * 2; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }")]
    [InlineData("var a = new double[2]; var i = 0; a[i] += 2;",
        "(a[i] = a[i >= 0 && i < a?.length ? i : $eq.collections.arrayIndex(a, i)] + 2)")]
    public void AnArrayOfNumbers_ChecksWhereTheWriteStands(string code, string expected)
    {
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);
    }

    /// <summary>A long's position is a BigInt, a write whose value is read is an expression, which would need a function around
    /// the check, and an element that is no number keeps the runtime's write.</summary>
    [Theory]
    [InlineData("var a = new double[2]; long i = 0; a[i] = 2;", "$eq.collections.arraySet(a, i, 2)")]
    [InlineData("var a = new double[2]; var v = a[1] = 2;", "$eq.collections.arraySet(a, 1, 2)")]
    [InlineData("var a = new string[2]; a[1] = \"b\";", "$eq.collections.arraySet(a, 1, 'b')")]
    public void AnyOtherWrite_IsTheRuntimesOwn(string code, string expected)
    {
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);
    }
}
