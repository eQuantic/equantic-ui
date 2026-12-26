namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object with a property that runs another's code, and one of its own the page runs.</summary>
public sealed class CrossingSpokenShelf(CrossingSpoken spoken)
{
    private int _turns;

    public string Label => spoken.Said();

    public string Turn() => $"{++_turns}";
}
