using System.Collections.Generic;
using System.Linq;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object made over another's list, and over its prices.</summary>
public sealed class CrossingTotal(List<int> items, Dictionary<string, int> prices, HashSet<string> tags)
{
    public string Sum() => $"{items.Sum()} {prices.Values.Sum()} {tags.Count}";
}
