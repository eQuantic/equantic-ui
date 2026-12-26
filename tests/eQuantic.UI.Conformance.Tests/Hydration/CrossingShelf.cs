using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A base with a property of the name its derived type captures a parameter under, and two a derived type can
/// override, one of which it does.</summary>
public abstract class CrossingShelf(string title) : StatelessComponent
{
    public string Title { get; } = title;

    public virtual int Rank { get; set; }

    public virtual int Level { get; set; }
}
