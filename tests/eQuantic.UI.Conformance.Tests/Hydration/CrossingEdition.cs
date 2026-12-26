namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class that captures a parameter of the name its base keeps a member under, on <see cref="CrossingGivenPage"/>.</summary>
// The parameter is handed to the base and captured beside it: what the page is about.
#pragma warning disable CS9107
public sealed class CrossingEdition(string title) : CrossingTitled(title)
#pragma warning restore CS9107
{
    public string First => title;

    public string Said() => $"{First} {Title}";
}
