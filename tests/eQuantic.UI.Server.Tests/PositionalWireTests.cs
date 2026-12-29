using System.Text.Json;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A value tuple and a pair cross the wire as the array of their items, which is what the browser holds (#3110).
/// System.Text.Json leaves a tuple's items out, since they are fields, and reads none back, and it wrote a pair as an
/// object. Each item is written and read as a value of its own type, by the converter that does so everywhere else.
/// </summary>
public class PositionalWireTests
{
    private sealed record Spot(long Row, (string Shelf, decimal Price)? Held);

    private static void Crosses<T>(T value, string wire)
    {
        JsonSerializer.Serialize(value, EqJson.Options).Should().Be(wire);
        JsonSerializer.Deserialize<T>(wire, EqJson.Options).Should().BeEquivalentTo(value);
    }

    [Fact]
    public void ATuple_CrossesAsItsItems()
    {
        Crosses((5, "a"), """[5,"a"]""");
        Crosses(ValueTuple.Create(7), "[7]");
        Crosses((9007199254740993L, 1.50m, new DateOnly(2026, 1, 2)), """["9007199254740993","1.50","2026-01-02"]""");
        Crosses((1, (2, "b")), """[1,[2,"b"]]""");
        Crosses<(int, string?)>((0, null), "[0,null]");
    }

    [Fact]
    public void ATupleOfMoreThanSevenItems_IsOneArray()
    {
        Crosses((1, 2, 3, 4, 5, 6, 7, 8L), """[1,2,3,4,5,6,7,"8"]""");
        Crosses((1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, "o", 1.5m), """[1,2,3,4,5,6,7,8,9,10,11,12,13,14,"o","1.5"]""");
    }

    [Fact]
    public void APair_CrossesAsItsKeyAndItsValue()
    {
        Crosses(KeyValuePair.Create("a", 9007199254740993L), """["a","9007199254740993"]""");
        Crosses(new List<KeyValuePair<int, (int, string)>> { new(1, (2, "b")) }, """[[1,[2,"b"]]]""");
        Crosses(new Dictionary<(int, long), string> { [(1, 2)] = "x" }, """[[[1,"2"],"x"]]""");
    }

    [Fact]
    public void AMemberAndAValueThatMayBeNull_CrossAlike()
    {
        Crosses(new Spot(1, ("b2", 2.50m)), """{"row":"1","held":["b2","2.50"]}""");
        Crosses(new Spot(1, null), """{"row":"1","held":null}""");
        Crosses<(int, int)?>(null, "null");
    }

    /// <summary>An argument is a browser's input: an array that is not the tuple's, or no array, is refused.</summary>
    [Theory]
    [InlineData("[]")]
    [InlineData("[1]")]
    [InlineData("""[1,"a",2]""")]
    [InlineData("""["a",1]""")]
    [InlineData("""{"item1":1,"item2":"a"}""")]
    [InlineData("5")]
    [InlineData("null")]
    public void WhatIsNotItsItems_IsNotReadAsOne(string wire)
    {
        var reading = () => JsonSerializer.Deserialize<(int, string)>(wire, EqJson.Options);

        reading.Should().Throw<JsonException>();
    }
}
