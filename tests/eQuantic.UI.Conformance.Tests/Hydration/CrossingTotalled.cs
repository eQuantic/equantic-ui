using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose hidden object works on the collections the class shows.</summary>
public sealed class CrossingTotalled
{
    private readonly List<int> _items = new();
    private readonly Dictionary<string, int> _prices = new();
    private readonly HashSet<string> _tags = new();
    private readonly CrossingTotal _total;

    public CrossingTotalled() => _total = new CrossingTotal(_items, _prices, _tags);

    public IReadOnlyList<int> Items => _items;

    public IReadOnlyDictionary<string, int> Prices => _prices;

    public IReadOnlyCollection<string> Tags => _tags;

    public void Add(int item)
    {
        _items.Add(item);
        _prices["tea"] = item;
        _tags.Add("new");
    }

    public string Sum() => _total.Sum();
}
