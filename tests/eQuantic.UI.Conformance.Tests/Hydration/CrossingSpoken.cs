namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose code only another object the page holds runs.</summary>
public sealed class CrossingSpoken
{
    public string Owner { get; set; } = "";

    public string Said() => "cart of " + Owner;
}
