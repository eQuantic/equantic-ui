namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A base that keeps a title anybody may change, below <see cref="CrossingEdition"/>.</summary>
public class CrossingTitled(string title)
{
    public string Title { get; set; } = title;
}
