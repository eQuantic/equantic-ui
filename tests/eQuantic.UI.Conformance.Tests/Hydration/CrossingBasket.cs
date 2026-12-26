using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class of the app's own that shows the lines it keeps and lets nobody change them, on <see cref="CrossingBasketPage"/>.</summary>
public sealed class CrossingBasket
{
    private readonly List<string> _lines = new();

    public string Owner { get; set; } = "nobody";

    public IReadOnlyList<string> Lines => _lines;

    public int Count => _lines.Count;

    public void Add(string line) => _lines.Add(line);

    public string Said() => $"{Owner} {string.Join("+", _lines)}";
}
