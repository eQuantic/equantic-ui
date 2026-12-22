using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

// A local inferred from `this` is the class, which TypeScript typed as the polymorphic `this` (#1995): walked to null,
// handed a sibling, and read from a closure.
public sealed class EmittedSelfWalk
{
    public EmittedSelfWalk? Next { get; set; }

    public int Weight { get; set; }

    public int Count()
    {
        var n = this;
        var c = 0;
        while (n != null)
        {
            c++;
            n = n.Next;
        }
        return c;
    }

    public EmittedSelfWalk Heaviest(EmittedSelfWalk other)
    {
        var best = this;
        if (other.Weight > best.Weight) best = other;
        return best;
    }

    public Func<int> Weigh()
    {
        var self = this;
        return () => self.Weight;
    }
}
