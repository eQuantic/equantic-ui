using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class that makes an index the first time it is asked, one of its properties among those that ask.</summary>
public sealed class CrossingIndexed
{
    private HashSet<string>? _index;

    public int Distinct => Index().Count;

    public List<string> Lines { get; set; } = new();

    public bool Has(string line) => Index().Contains(line);

    private HashSet<string> Index() => _index ??= new(Lines);
}
