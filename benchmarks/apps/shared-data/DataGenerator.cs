namespace BenchBoard.Data;

/// <summary>
/// The data every BenchBoard serves, from one seed: the same names, statuses, quantities and prices in
/// the three implementations and in every run. The seed is part of what a report names.
/// </summary>
public sealed class DataGenerator(ulong seed)
{
    /// <summary>The seed a published run uses.</summary>
    public const ulong DefaultSeed = 20260101;

    private static readonly string[] Words =
        ["Alder", "Birch", "Cedar", "Dune", "Ember", "Fjord", "Glade", "Harbor", "Iris", "Juniper", "Kelp", "Lagoon", "Maple", "Nectar", "Orchard", "Pebble"];

    private static readonly string[] Regions = ["North", "South", "East", "West", "Central"];

    public DataGenerator() : this(DefaultSeed)
    {
    }

    /// <summary>The list of <c>/</c>: <paramref name="count"/> items, numbered from 1.</summary>
    public Item[] Items(int count)
    {
        var random = new SeededRandom(seed);
        var items = new Item[count];
        for (var i = 0; i < count; i++)
        {
            var id = i + 1;
            var word = Words[random.Next(Words.Length)];
            var status = (ItemStatus)random.Next(3);
            items[i] = new Item(id, $"Item {id:000} {word}", status);
        }

        return items;
    }

    /// <summary>The rows of <c>/grid</c>: <paramref name="count"/> rows, numbered from 1.</summary>
    public GridRow[] Rows(int count)
    {
        var random = new SeededRandom(seed ^ 0xA5A5A5A5UL);
        var rows = new GridRow[count];
        for (var i = 0; i < count; i++)
        {
            var id = i + 1;
            var word = Words[random.Next(Words.Length)];
            var region = Regions[random.Next(Regions.Length)];
            rows[i] = new GridRow(id, $"{word} {id:0000}", region, 1 + random.Next(99), 5 + random.Next(495));
        }

        return rows;
    }
}
