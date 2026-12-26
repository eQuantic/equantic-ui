namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object made over another the page holds, which it keeps to itself, on <see cref="CrossingGivenPage"/>.</summary>
public sealed class CrossingDisplay(CrossingCounter counter)
{
    public string Said() => "over " + counter.Said();
}
