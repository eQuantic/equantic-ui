using System.Text.Json;
using System.Text.Json.Serialization;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a component test leaves with the instance that made it, because no page's data carries it (#2726): the answer is
/// held to the server's own writer, which leaves out of the page each value it cannot write. A node is the one it writes
/// in part, and nothing the browser could draw.
/// </summary>
public class UncarriedTests
{
    private sealed record Choice(string Label, Action? Run);

    private sealed record Kept(string Label)
    {
        private readonly Action _log = () => { };

        [JsonIgnore]
        public Action? OnPick { get; init; }

        public event Action? Changed;

        public void Say()
        {
            _log();
            Changed?.Invoke();
        }
    }

    private sealed class Computed(Action run)
    {
        public Action Run => run;
    }

    private sealed class Chain
    {
        public Chain? Next { get; set; }
    }

    private sealed record Endless(int At)
    {
        public Endless Next => new(At + 1);
    }

    private sealed class Throwing
    {
        public string Text => throw new InvalidOperationException("not read");
    }

    private static readonly Action Handler = () => { };

    private static readonly Chain Shared = new();

    private static Kept Listened()
    {
        var kept = new Kept("a") { OnPick = Handler };
        kept.Changed += Handler;
        return kept;
    }

    private static Chain Ring()
    {
        var chain = new Chain();
        chain.Next = new Chain { Next = chain };
        return chain;
    }

    /// <summary>Each value, and whether the page's data leaves it out.</summary>
    private static readonly Dictionary<string, (object? Value, bool IsUncarried)> Values = new()
    {
        ["nothing"] = (null, false),
        ["a text"] = ("a", false),
        ["a time"] = (new DateTime(2026, 12, 25), false),
        ["an empty list"] = (Array.Empty<Choice>(), false),
        ["a handler"] = (Handler, true),
        ["a record with a handler"] = (new Choice("a", Handler), true),
        ["a record whose handler is not there"] = (new Choice("a", null), false),
        ["a list of records with a handler"] = (new List<Choice> { new("a", null), new("b", Handler) }, true),
        ["a map to records with a handler"] = (new Dictionary<string, Choice> { ["a"] = new("a", Handler) }, true),
        ["a map with no handler"] = (new Dictionary<string, Choice> { ["a"] = new("a", null) }, false),
        ["a pair with a handler"] = (KeyValuePair.Create("a", new Choice("a", Handler)), true),
        ["a query of records with a handler"] = (new[] { new Choice("a", Handler) }.Where(choice => choice.Run is not null), true),
        ["a member that answers a handler"] = (new Computed(Handler), true),
        ["a handler the object keeps to itself, one it says not to write and one that listens"] = (Listened(), false),
        ["an object that holds itself"] = (Ring(), true),
        ["an object that answers another for ever"] = (new Endless(0), true),
        ["a member that throws"] = (new Throwing(), true),
        ["one object twice"] = (new[] { Shared, Shared, new Chain { Next = Shared } }, false),
    };

    public static TheoryData<string> Names => new(Values.Keys);

    [Theory]
    [MemberData(nameof(Names))]
    public void WhatTheServersWriterLeavesOut_IsWhatStaysWithItsInstance(string name)
    {
        var (value, isUncarried) = Values[name];

        Uncarried.Is(value).Should().Be(isUncarried);
        IsWritten(value).Should().Be(!isUncarried, "the page's data is what the server's own writer writes");
    }

    [Fact]
    public void ANode_StaysWithItsInstance_AloneOrInWhatHoldsIt()
    {
        VisualNode node = new Text("a");

        Uncarried.Is(node).Should().BeTrue();
        Uncarried.Is(new[] { node }).Should().BeTrue();
        Uncarried.Is(("a", node)).Should().BeTrue();
        Uncarried.Is(("a", "b")).Should().BeFalse();
    }

    private static bool IsWritten(object? value)
    {
        try
        {
            JsonSerializer.Serialize(value, EqJson.Options);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
