namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>What a press counts on, so a button's method changes what the prefetch never touched.</summary>
public sealed class CrossingCounter
{
    private int _clicks;

    public string Title { get; set; } = "";

    public void Click() => _clicks++;

    public string Said() => $"{Title} {_clicks}";
}
