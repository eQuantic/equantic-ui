using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class that keeps to itself how often it was added to.</summary>
public sealed class CrossingTally
{
    private readonly List<string> _lines = new();
    private int _seen;

    public IReadOnlyList<string> Lines => _lines;

    public void Add(string line)
    {
        _lines.Add(line);
        _seen++;
    }

    public string Said() => $"{_lines.Count} {_seen}";
}
