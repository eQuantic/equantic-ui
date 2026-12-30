using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// A receiver typed only as a COLLECTION may be a <c>HashSet</c> at run time, and a HashSet lowers to
/// a JS Set: no <c>includes</c>, no <c>length</c>, and <c>Add</c> that answers the set rather than
/// whether the value was new. Each of those returns <c>undefined</c> or a truthy object instead of
/// failing, so the page keeps rendering and the control simply stops responding — which is exactly
/// how the DataTable's checkboxes went quiet. These pin the shape-agnostic lowering.
/// </summary>
public class OpenCollectionShapeTests
{
    [Fact]
    public void Contains_OnACollectionInterface_AsksTheValueWhatItIs()
    {
        var result = TestHelper.ConvertExpression("selection.Contains(\"a\")");
        result.Should().Be("$eq.query.contains(this.selection, 'a')");
    }

    [Fact]
    public void Contains_UnderANullGuard_KeepsTheGuardAroundTheHelper()
    {
        // `this.selection?.contains(...)` is the shape that once shipped: a member no Set and no
        // array has, reached through a guard. The guarded form now tests the receiver it binds once
        // — MORE faithful than the old bare helper, which answered false for a null receiver where
        // C# answers null. An expression on its own has no statement to declare a temporary in, so
        // the receiver is bound by the arrow an initializer takes (#539).
        var result = TestHelper.ConvertExpression("selection?.Contains(\"a\") == true");
        result.Should().Be(
            "(($n0) => $n0 == null ? null : $eq.query.contains($n0, 'a'))(this.selection) === true");
    }

    [Fact]
    public void Contains_OnAList_StaysThePlainArrayMember()
    {
        TestHelper.ConvertExpression("items.Contains(\"a\")").Should().Be("this.items.includes('a')");
    }

    [Fact]
    public void Contains_OnAString_StaysThePlainStringMember()
    {
        TestHelper.ConvertExpression("str.Contains(\"a\")").Should().Be("this.str.includes('a')");
    }

    [Fact]
    public void Count_OnACollectionInterface_AsksTheValueWhatItIs()
    {
        TestHelper.ConvertExpression("selection.Count > 0")
            .Should().Be("$eq.collections.count(this.selection) > 0");
    }

    [Fact]
    public void Count_OnAList_StaysLength()
    {
        TestHelper.ConvertExpression("items.Count > 0").Should().Be("this.items.length > 0");
    }

    [Fact]
    public void Count_OnAHashSet_IsTheSetsOwnSize()
    {
        TestHelper.ConvertExpression("tags.Count > 0").Should().Be("this.tags.size > 0");
    }

    [Fact]
    public void Add_ToASet_ANSWERS_WhetherTheValueWasNew()
    {
        // A JS Set.add returns the SET — always truthy — so `if (!set.Add(x)) set.Remove(x)` became
        // "add, and never remove": a checkbox that ticks once and then ignores you.
        TestHelper.ConvertExpression("tags.Add(\"a\")")
            .Should().Be("$eq.collections.setAdd(this.tags, 'a')");
    }

    [Fact]
    public void Remove_And_Contains_OnAHashSet_KeepTheSetsOwnMembers()
    {
        TestHelper.ConvertExpression("tags.Remove(\"a\")").Should().Be("this.tags.delete('a')");
        // A HashSet the compiler can SEE is a Set: its own member, no question to ask at run time.
        TestHelper.ConvertExpression("tags.Contains(\"a\")").Should().Be("this.tags.has('a')");
    }

    [Fact]
    public void ASequence_IsAsOpenAsACollection()
    {
        TestHelper.ConvertExpression("sequence.Contains(\"a\")")
            .Should().Be("$eq.query.contains(this.sequence, 'a')");
    }

    /// <summary>An array and a list pay nothing for a class of the app's that answers by its own <c>Contains</c> (#3315): a list's
    /// face may be one. C# hands an array to the <c>Contains</c> of a span, and a null one is a span of nothing.</summary>
    [Theory]
    [InlineData("int[] held = [1]; var found = held.Contains(1);", "(held ?? []).includes(1);")]
    [InlineData("List<int> held = [1]; var found = held.Contains(1);", "held.includes(1);")]
    [InlineData("IList<int> held = new List<int>(); var found = held.Contains(1);", "$eq.collections.contains(held, 1);")]
    [InlineData("IReadOnlyList<int> held = new List<int>(); var found = held.Contains(1);", "$eq.query.contains(held, 1);")]
    [InlineData("var found = new[] { 1 }.Contains(1);", "[1].includes(1);")]
    [InlineData("List<int> held = [1]; var found = Enumerable.Contains(held, 1);", "$eq.query.contains(held, 1);")]
    [InlineData("List<string> held = []; object sought = 1; var found = held.Contains(sought);", "$eq.query.contains(held, sought, ")]
    // A sequence of a type others derive from may be a collection of one of those, which .NET walks.
    [InlineData("IEnumerable<object> held = []; var found = held.Contains(1);", ", 'System.Object');")]
    [InlineData("var found = Enumerable.Contains<object>(new List<string>(), \"a\");", "$eq.query.contains([], 'a', 'own');")]
    // One handed on as such a sequence keeps what it is a collection of, and a list, walked either way, pays nothing.
    [InlineData("var held = new SortedSet<string>(); IEnumerable<object> wide = held;", "let wide = $eq.sequenceOf(held, 'System.String');")]
    [InlineData("var held = new List<string>(); IEnumerable<object> wide = held;", "let wide = held;")]
    [InlineData("var held = new SortedSet<string>(); IEnumerable<string> own = held;", "let own = held;")]
    [InlineData("IComparer<object> held = Comparer<object>.Default; IComparer<string> wide = held;", "let wide = held;")]
    // Nothing says at build what a type parameter is.
    [InlineData("static bool Has<T>(IEnumerable<T> all, T one) => all.Contains(one);", "$eq.query.contains(all, one, 'gen', null)")]
    [InlineData("static bool Has<T>(IEnumerable<T> all, T one) where T : struct => all.Contains(one);", "$eq.query.contains(all, one, 'gen')")]
    [InlineData("ISet<int> held = new SortedSet<int>(); var found = held.Contains(1);", "$eq.collections.contains(held, 1);")]
    [InlineData("IReadOnlySet<int> held = new SortedSet<int>(); var found = held.Contains(1);", "$eq.collections.contains(held, 1);")]
    // Each finds a value by its type's own equality (#3322).
    [InlineData("var found = new Queue<decimal>().Contains(1m);", ", true);")]
    [InlineData("var found = new Stack<int[]>().Contains([1]);", ".contains([1]);")]
    [InlineData("var found = new LinkedList<decimal>().Remove(1m);", ", true);")]
    [InlineData("var held = new LinkedList<decimal>(); var found = new[] { 1m }.Count(held.Contains);", "$eq.delegates.of($eq.delegateTarget(held), 'bool Contains(decimal)', (__target) => (value) => __target.contains(value, true))")]
    [InlineData("var found = new SortedSet<decimal>().Contains(1m);", ".contains($eq.num.dec(\"1\"));")]
    public void WhatMayBeACollectionOfTheApps_IsAskedWhatItIs(string code, string expected) =>
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);

    [Fact]
    public void ACollectionExpression_TakesItsShapeFromTheTARGET_NotFromTheBrackets()
    {
        // `HashSet<string> _selected = ["#3841"]` lowered to a plain ARRAY, so the very first
        // `_selected.Add(...)` threw — which is what a checkbox that never responds looks like.
        // A collection expression adds each element to a set made empty, as C# lowers it.
        TestHelper.ConvertStatement("HashSet<string> picked = [\"a\", \"b\"];")
            .Should().Be("let picked = $eq.collections.hashSetOf(['a', 'b']);");
    }

    [Fact]
    public void ASetInterfaceTarget_IsStillASet()
    {
        TestHelper.ConvertStatement("ISet<string> picked = [\"a\"];")
            .Should().Be("let picked = $eq.collections.hashSetOf(['a']);");
    }

    [Fact]
    public void ASetOfRecords_FindsItsElementsByValue()
    {
        // The set takes the element type's equality, as a dictionary's keys do (#531).
        TestHelper.ConvertStatement("ISet<DistinctPoint> picked = [new DistinctPoint(1)];")
            .Should().Be("let picked = $eq.collections.hashSetOf([new DistinctPoint(1)], true);");
    }

    [Fact]
    public void AListTarget_IsStillAPlainArray()
    {
        TestHelper.ConvertStatement("List<string> names = [\"a\"];")
            .Should().Be("let names = ['a'];");
    }
}
