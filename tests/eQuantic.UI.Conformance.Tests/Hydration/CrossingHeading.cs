using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A base with a property of the name its derived type captures a parameter under, a private method of another's,
/// and a property the derived type overrides.</summary>
public abstract class CrossingHeading(string title) : StatelessComponent
{
    public string Title { get; protected set; } = title.ToUpperInvariant();

    public virtual int Level { get; protected set; } = 1;

    private string Symbol() => "#";

    protected string Marked => Symbol() + Title;
}
