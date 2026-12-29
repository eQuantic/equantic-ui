using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Diagnostics;

/// <summary>
/// A sorted collection asks its elements' or its keys' <c>CompareTo</c>, and one marked <c>[ServerOnly]</c> is in no twin. The collection
/// built, and threw in the browser that the type is not comparable, which it is: it is refused where it is made, with the EQ2010 a call
/// bound to the member itself meets.
/// </summary>
public class ServerOnlyOrderTests
{
    private const string Types = """
        using System;
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;

        public sealed class Vaulted : IComparable<Vaulted>
        {
            public int N { get; set; }
            [ServerOnly] public int CompareTo(Vaulted? other) => 0;
        }

        public sealed class Told : IComparable<Told>
        {
            [ServerOnly] int IComparable<Told>.CompareTo(Told? other) => 0;
        }

        public sealed class Free : IComparable<Free>
        {
            public int CompareTo(Free? other) => 0;
        }

        """;

    private static List<string> ErrorsOf(string call, string type = "object") => ProjectProbe
        .Compile($"{Types}\npublic static class Probe\n{{\n    public static {type} Run() {{ return {call}; }}\n}}\n")
        .Should().ContainSingle(result => result.ComponentName == "Probe$run").Which.Errors
        .Select(error => $"{error.Code} {error.Message}").ToList();

    [Theory]
    [InlineData("new SortedSet<Vaulted>()", "Vaulted")]
    [InlineData("new SortedSet<Vaulted>(new List<Vaulted>())", "Vaulted")]
    [InlineData("new SortedSet<Vaulted>(Comparer<Vaulted>.Default)", "Vaulted")]
    [InlineData("new SortedSet<Told>()", "Told")]
    [InlineData("new SortedSet<(int, Vaulted)>()", "Vaulted")]
    [InlineData("new SortedDictionary<Vaulted, int>()", "Vaulted")]
    [InlineData("new SortedDictionary<Vaulted, int> { [new Vaulted()] = 1 }", "Vaulted")]
    [InlineData("new SortedList<Vaulted, int>()", "Vaulted")]
    public void ASortedCollectionThatAsksIt_IsRefusedWhereItIsMade(string call, string type) =>
        ErrorsOf(call).Should().ContainSingle("one collection, one refusal").Which.Should().StartWith("EQ2010 ").And.Contain($"{type}.").And.Contain("HOST ONLY");

    [Theory]
    [InlineData("SortedSet<Vaulted>")]
    [InlineData("SortedDictionary<Vaulted, int>")]
    public void ACollectionExpressionThatAsksIt_IsRefusedToo(string type) =>
        ErrorsOf("[]", type).Should().ContainSingle().Which.Should().StartWith("EQ2010 ").And.Contain("Vaulted.");

    /// <summary>One that asks no such member, its values' alone among them, is not refused.</summary>
    [Theory]
    [InlineData("new SortedSet<Free>()")]
    [InlineData("new SortedDictionary<int, Vaulted>()")]
    [InlineData("new List<Vaulted>()")]
    public void ACollectionThatAsksNone_IsNot(string call) => ErrorsOf(call).Should().BeEmpty();
}
