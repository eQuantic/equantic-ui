using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A plain class that holds what the browser has to make again: a value of the vocabulary's and a 64-bit number.</summary>
public sealed class CrossingPanel
{
    public Rect Area { get; set; }

    public long Serial { get; set; }

    public CrossingPanel? Beside { get; set; }
}
