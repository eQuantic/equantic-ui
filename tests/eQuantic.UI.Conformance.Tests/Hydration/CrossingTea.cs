namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose only code the browser runs is its interface's default member.</summary>
public sealed class CrossingTea : ICrossingDescribed
{
    public string Name { get; set; } = "";
}
