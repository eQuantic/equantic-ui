using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A selector of <c>Sum</c> declares what it declares, each call its own (#2959). The selector's body is written inside
/// the reduce, whose callback had nowhere to declare a variable, so a selector with an <c>out var</c> or a pattern's name
/// assigned one nobody declared and threw in the browser.
/// </summary>
public class SumSelectorConformanceTests
{
    [SkippableTheory]
    [InlineData("new[] { \"1\", \"x\", \"3\" }.Sum(s => int.TryParse(s, out var n) ? n : 100)")]
    [InlineData("new object[] { 1, \"x\", 3 }.Sum(o => o is int n ? n : 100)")]
    [InlineData("new[] { \"1\", \"x\" }.Sum(s => decimal.TryParse(s, out var n) ? n : 100.5m)")]
    [InlineData("new[] { \"1\", \"x\" }.Sum(s => long.TryParse(s, out var n) ? n : 4000000000L)")]
    [InlineData("new[] { \"1\", \"x\" }.Sum(s => double.TryParse(s, out var n) ? n : 0.25)")]
    [InlineData("new[] { \"1\", \"x\" }.Sum(s => s.Length is var n && n > 0 ? n * 0.1f : 0f)")]
    [InlineData("new[] { \"1\", \"x\", \"3\" }.Sum(s => int.TryParse(s, out var n) ? (int?)n : null)")]
    [InlineData("new[] { \"1\", \"xy\" }.Sum(s => s is { Length: var n } ? n : 0)")]
    [InlineData("new[] { \"1\", \"xy\" }.Sum((s) => s is { Length: var n } ? n : 0)")]
    [InlineData("new[] { new[] { \"1\", \"2\" }, new[] { \"x\" } }.Sum(row => row.Sum(s => int.TryParse(s, out var n) ? n : 10) is var n ? n * 2 : 0)")]
    [InlineData("new[] { \"1\", \"2\" }.Where(s => s != \"2\").Sum(s => int.TryParse(s, out var n) ? n : 100)")]
    [InlineData("new int[0].Sum(i => i is var n ? n : 1)")]
    public void ASelectorThatDeclaresAVariable_AddsWhatItAnswers(string expression) =>
        ConformanceRunner.AssertSameAsDotNet(expression);

    /// <summary>What the body reads once and uses twice has its slot in the selector's own call, so one that sums again
    /// inside itself reads its own.</summary>
    [SkippableTheory]
    [InlineData("var log = 0; int Next() => ++log; return new[] { 1, 2 }.Sum(i => Next() switch { 1 => 10, 2 => 20, var n => n }) + \":\" + log;")]
    [InlineData("var held = new List<Func<int>>(); var total = new[] { \"1\", \"2\" }.Sum(s => { int.TryParse(s, out var n); held.Add(() => n); return n; }); return total + \":\" + held[0]() + held[1]();")]
    [InlineData("int Depth(int n) => n == 0 ? 1 : new[] { n, n }.Sum(i => Depth(i - 1) is var d && d > 0 ? d + i : 0); return Depth(3);")]
    public void WhatASelectorHolds_IsItsOwnCalls(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
}
