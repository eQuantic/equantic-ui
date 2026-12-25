namespace eQuantic.UI;

/// <summary>
/// A rule of what crosses with a component, as the build says it was broken. The source generator reports it of the app's
/// components, in the editor, and eqc of what the generator cannot read: a component, or a base of one, that another
/// project declares (#2958). One sentence for both.
/// </summary>
internal sealed class BoundaryRule
{
    /// <summary>A server value is used where the browser cannot follow it (<see cref="ServerValueAnalysis"/>).</summary>
    public static readonly BoundaryRule ServerValueEscapes = new(
        "EQ2114", "A server value is used in a way the browser cannot follow",
        "'{0}' uses '{1}', which only the server has, at '{2}': {3}. The browser builds the page without "
        + "it, and the build sends only what it can see the browser read of it. Decide on the server, in "
        + "PrefetchAsync or a [ServerOnly] member, and keep the result in a field; or call a [ServerAction] "
        + "when the browser's state is an input.");

    /// <summary>The server fills in a hand of the host the component holds (<see cref="HostHandUse"/>).</summary>
    public static readonly BoundaryRule HostHandFilledIn = new(
        "EQ2117", "The server fills in an object that stays with it",
        "'{0}' fills in '{1}' on the server, at '{2}'. A {3} does not cross to the browser, which starts with one of "
        + "its own, so what is written there would be drawn by the server and then be gone. Keep what was loaded in a "
        + "field of its own, which crosses, and use it in Build.");

    private BoundaryRule(string code, string title, string message) => (Code, Title, Message) = (code, title, message);

    public string Code { get; }
    public string Title { get; }

    /// <summary>What it says of a <see cref="BoundaryStop"/>: its page, its value, its expression and its reason.</summary>
    public string Message { get; }
}
