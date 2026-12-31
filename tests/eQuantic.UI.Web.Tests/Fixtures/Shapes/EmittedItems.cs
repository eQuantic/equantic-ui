using System;
using System.Collections.Generic;
using System.Linq;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

public static class EmittedItems
{
    private static readonly Comparison<EmittedItem> ByDepth = static (a, b) => a.Depth.CompareTo(b.Depth);
    public static void Order(List<EmittedItem> items) => items.Sort(ByDepth);

    /// <summary>A lookup ToLookup makes is an array to the module's types, and one handed in is anything that answers as one.</summary>
    public static bool Has(List<EmittedItem> items, ILookup<int, EmittedItem> known, int depth)
    {
        var made = items.ToLookup(item => item.Depth);
        return made.Contains(depth) && known.Contains(depth) && made.Count + known.Count > 1 && made[depth].Any() && known[depth].Any();
    }
}
