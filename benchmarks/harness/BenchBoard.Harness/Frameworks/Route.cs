namespace BenchBoard.Harness.Frameworks;

/// <summary>
/// One of BenchBoard's three routes, with the control the first working click is tried on and what it
/// reads to see that the click worked.
/// </summary>
/// <param name="Path">The route.</param>
/// <param name="Name">The word a file name uses for it.</param>
/// <param name="ClickSelector">The control the probe clicks.</param>
/// <param name="ReadSelector">What the probe reads: the click worked when its text differs from before the first click.</param>
public sealed record Route(string Path, string Name, string ClickSelector, string ReadSelector)
{
    public static Route Items { get; } = new("/", "items", "[id='item-1-toggle']", "[id='item-1-status']");
    public static Route Grid { get; } = new("/grid", "grid", "[id='sort-qty']", "[id='sort-qty']");
    public static Route Form { get; } = new("/form", "form", "[id='submit']", "[id='error-summary']");

    public static IReadOnlyList<Route> All { get; } = [Items, Grid, Form];
}
