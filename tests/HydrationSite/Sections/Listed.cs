using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A row of a list, told by its symbol: a base a component of another project derives from (#2726).</summary>
public abstract class Listed : StatelessComponent
{
    private readonly FocusNode _focus = new();

    /// <summary>What the row is of.</summary>
    public string Symbol { get; init; } = "";

    /// <summary>Whether the reader is in the row.</summary>
    protected bool HasFocus => _focus.HasFocus;
}
