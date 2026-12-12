using BenchBoard.Data;

namespace BenchBoard.Harness.Tests;

/// <summary>
/// The measured gestures each wait for a change in the DOM, which only happens if the seeded data lets the
/// gesture change something. These read the data the three apps show and say so before a run does.
/// </summary>
public sealed class GesturePreconditionTests
{
    private readonly DataGenerator _data = new();

    [Fact]
    public void TheInlineEditChangesTheTotalOfRowOneWhicheverQuantityItTypesFirst()
    {
        var row = _data.Rows(1000)[0];

        Assert.NotEqual(11, row.Qty);
        Assert.NotEqual(22, row.Qty);
        Assert.NotEqual(0, row.Price);
    }

    [Fact]
    public void SortingByNameMovesTheFirstRowEveryTimeItIsClicked()
    {
        var rows = _data.Rows(1000);
        var ascending = rows.OrderBy(row => row.Name, StringComparer.Ordinal).First().Id;
        var descending = rows.OrderByDescending(row => row.Name, StringComparer.Ordinal).First().Id;

        Assert.NotEqual(rows[0].Id, ascending);
        Assert.NotEqual(ascending, descending);
    }

    [Fact]
    public void TheFilterTypingChangesTheCountEveryTimeItAlternates()
    {
        var items = _data.Items(100);

        Assert.NotEqual(items.Length, items.Count(item => item.Name.ToLowerInvariant().Contains("item 0")));
    }

    [Fact]
    public void TheDataIsTheSameOnEveryCallAndForTheSameSeed()
    {
        Assert.Equal(_data.Items(100), new DataGenerator(DataGenerator.DefaultSeed).Items(100));
        Assert.Equal(_data.Rows(1000), new DataGenerator().Rows(1000));
        Assert.NotEqual(_data.Items(100), new DataGenerator(1).Items(100));
    }

    [Fact]
    public void AValidEntryHasTheSameReferenceFromAnyCaller()
    {
        var entry = new FormEntry("Ada Lovelace", "ada@example.com", "36", "London", "United Kingdom", "Analytical Engines", "A message that is long enough", true);

        Assert.Equal(Receipt.Of(entry), Receipt.Of(entry with { Terms = false }));
        Assert.Equal(0, FormErrors.Of(entry).Count);
        Assert.Equal(8, FormErrors.Of(new FormEntry("", "", "", "", "", "", "", false)).Count);
    }
}
