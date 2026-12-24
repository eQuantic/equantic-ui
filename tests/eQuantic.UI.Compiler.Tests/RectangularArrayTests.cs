using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What eqc writes for an array of more than one dimension, and what it refuses (#2651). That it runs as .NET
/// runs it is <c>RectangularArrayConformanceTests</c>'.
/// </summary>
public class RectangularArrayTests
{
    [Theory]
    [InlineData("var g = new int[2, 3]", "$eq.collections.rectangular([2, 3], () => 0)")]
    [InlineData("var g = new string[1, 2, 3]", "$eq.collections.rectangular([1, 2, 3], () => null)")]
    [InlineData("var g = new (int, bool)[1, 2]", "$eq.collections.rectangular([1, 2], () => [0, false])")]
    [InlineData("var g = new int[1, 2][]", "$eq.collections.rectangular([1, 2], () => null)")]
    [InlineData("var g = new[,] { { 1, 2 }, { 3, 4 } }", "$eq.collections.rectangularOf([2, 2], [1, 2, 3, 4])")]
    [InlineData("int[,] g = { { 1 }, { 2 } }", "$eq.collections.rectangularOf([2, 1], [1, 2])")]
    // A size that is written is the dimension's, where the level holds no row that says it.
    [InlineData("var g = new int[0, 2] { }", "$eq.collections.rectangularOf([0, 2], [])")]
    [InlineData("const int Across = 3; var g = new int[2, 0, Across] { { }, { } }", "$eq.collections.rectangularOf([2, 0, 3], [])")]
    [InlineData("var g = new int[,] { }", "$eq.collections.rectangularOf([0, 0], [])")]
    // An array of rectangular arrays is a JavaScript array, one dimension of nulls.
    [InlineData("var g = new int[2][,]", "new Array(2).fill(null)")]
    public void ItsCreation_IsTheRuntimesClass(string code, string written) =>
        TestHelper.ConvertCodeBlock(code + ";").Should().Contain(written);

    /// <summary>
    /// What .NET itself refuses at run time for an array of more than one dimension (a sort, a search), and what the
    /// browser has no form for, fails the build naming it, and never writes a call that answers otherwise.
    /// </summary>
    [Theory]
    [InlineData("Array.Sort((Array)new int[1, 2])", "'Array.Sort'")]
    [InlineData("Array.Reverse(new int[1, 2])", "'Array.Reverse'")]
    [InlineData("var i = Array.IndexOf((Array)new int[1, 2], 1)", "'Array.IndexOf'")]
    [InlineData("Array.Clear(new int[1, 2], 0, 1)", "'Array.Clear'")]
    // A value typed Array says neither its rank nor what its elements start as, however the call names it.
    [InlineData("Array.Clear(Array.CreateInstance(typeof(int), 2))", "'Array.Clear' of 'Array.CreateInstance(typeof(int), 2)'")]
    [InlineData("Array.Clear(Array.CreateInstance(typeof(int), 2), 0, 1)", "'Array.Clear' of 'Array.CreateInstance(typeof(int), 2)'")]
    [InlineData("Array.Clear(length: 1, array: Array.CreateInstance(typeof(int), 2), index: 0)", "'Array.Clear' of 'Array.CreateInstance(typeof(int), 2)'")]
    [InlineData("Array.Clear((Array)Array.CreateInstance(typeof(int), 2).Clone())", "'Array.Clear' of '(Array)Array.CreateInstance(typeof(int), 2).Clone()'")]
    [InlineData("Array.Copy(new int[1, 2], new int[1, 2], 2)", "'System.Array.Copy'")]
    [InlineData("var c = new int[1, 2].Clone()", "'System.Array.Clone'")]
    [InlineData("var n = new int[1, 2].LongLength", "'System.Array.LongLength'")]
    [InlineData("var b = (object)new int[1, 2] is int[,]", "A type test of 'int[,]'")]
    [InlineData("var b = (object)new int[1, 2] is int[]", "A type test of 'int[]'")]
    [InlineData("var b = (object)new int[1, 2] is int[][,]", "A type test of 'int[][,]'")]
    [InlineData("var b = (object)new int[1, 2] as int[,]", "A type test of 'int[,]'")]
    [InlineData("var b = ((object[,])new string[1, 2]) is string[,]", "A type test of 'string[,]' over a value held as 'object[*,*]'")]
    public void WhatHasNoForm_FailsTheBuild_NamingIt(string use, string named)
    {
        var refused = TestHelper.DiagnosticsFor(use).Should().ContainSingle().Which;

        refused.Code.Should().Be("EQ2004");
        refused.Message.Should().StartWith(named).And.Contain("has no JavaScript translation");
    }

    /// <summary>A value held as such an array is one whenever it is not null: the test asks that alone, and never whether it
    /// is a JavaScript array, which the runtime's class is not.</summary>
    [Theory]
    [InlineData("int[,]? g = null; var b = g is int[,];", "g != null")]
    [InlineData("string[,]? g = null; var b = g is object[,];", "g != null")]
    [InlineData("var held = new List<int[,]>(); var b = held.OfType<int[,]>();", " != null")]
    public void ATypeTestOverAValueHeldAsOne_AsksForNull(string code, string expected)
    {
        TestHelper.DiagnosticsForBlock(code).Should().BeEmpty();
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected).And.NotContain("Array.isArray");
    }

    /// <summary>The way out that refusal names: a cast to the array's own type says what the clear needs.</summary>
    [Theory]
    [InlineData("Array.Clear((int[,])items.Cast<object>().First())")]
    [InlineData("Array.Clear((Array)new int[1, 2])")]
    public void AClearThatNamesItsType_Crosses(string use)
    {
        TestHelper.DiagnosticsFor(use).Should().BeEmpty();
        TestHelper.ConvertExpression(use).Should().StartWith("$eq.collections.arrayClear(").And.EndWith(", () => 0)");
    }

    /// <summary>
    /// The type as TypeScript writes it: a rectangular array is the runtime's class, declared as its other
    /// collections are, whatever holds it. Written as C# spells it, <c>int[,]</c> parses as a tuple with a hole and
    /// fails the bundle.
    /// </summary>
    [Theory]
    [InlineData("int[,]", "any")]
    [InlineData("int[,]?", "any")]
    [InlineData("int[,][]", "any")]
    [InlineData("int[][,]", "any[]")]
    [InlineData("int[][,,][]", "any[]")]
    [InlineData("int[,]?[]", "any[]")]
    [InlineData("string[][]", "string[][]")]
    [InlineData("List<int[,]>", "any[]")]
    [InlineData("(int[,] Grid, int Count)", "[any, number]")]
    [InlineData("Func<int[,], int>", "(value: any) => number")]
    public void ItsTypeInTypeScript_IsTheClassesAsTheOthersAre(string type, string written)
    {
        var module = TestHelper.ConvertClass($"public int Read({type} value) => 0;");

        module.Should().Contain($"read(_value: {written})").And.NotContain("[,");
    }
}
