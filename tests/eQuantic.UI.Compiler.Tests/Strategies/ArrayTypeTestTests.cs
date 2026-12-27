using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// A type test of an array (#2626). Every array is one JavaScript array in the browser, which does not say what its
/// elements are, so the test is written where the type the value is held as says it, and is a build error anywhere
/// else: <c>o switch { string[] => …, int[] => … }</c> over an <c>object</c> took the first arm for every array.
/// </summary>
public class ArrayTypeTestTests
{
    [Theory]
    [InlineData("object o = new[] { 1 }; var r = o is string[];")]
    [InlineData("object o = new[] { 1 }; var r = o as string[];")]
    [InlineData("object o = new[] { 1 }; var r = o switch { string[] => 1, _ => 2 };")]
    [InlineData("object o = new[] { 1 }; var r = o is string[] { Length: 1 } a ? a.Length : 0;")]
    [InlineData("object o = new byte[] { 1 }; var r = o is byte[];")]
    [InlineData("IEnumerable<object> o = new[] { \"a\" }; var r = o is string[];")]
    [InlineData("var r = new object[] { new[] { 1 } }.OfType<string[]>();")]
    [InlineData("var r = new List<object[]>().OfType<string[]>();")]
    public void OverAValueWhoseTypeSaysNoElement_IsABuildError(string code) =>
        TestHelper.DiagnosticsForBlock(code).Should().Contain(d => d.Code == "EQ2004" && d.Message.Contains("does not say what its elements are"));

    [Theory]
    [InlineData("IEnumerable<int> o = new[] { 1 }; var r = o is int[];", "Array.isArray(o)")]
    [InlineData("IReadOnlyList<string> o = new[] { \"a\" }; var r = o as string[];", "Array.isArray(")]
    [InlineData("IEnumerable<string> o = new[] { \"a\" }; var r = o is object[];", "Array.isArray(o)")]
    [InlineData("IEnumerable<byte> o = new byte[] { 1 }; var r = o is byte[];", "(Array.isArray(o) || o instanceof Uint8Array)")]
    public void OverASequenceOfItsElements_AsksForAnArray(string code, string expected)
    {
        TestHelper.DiagnosticsForBlock(code).Should().BeEmpty();
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);
    }
}
