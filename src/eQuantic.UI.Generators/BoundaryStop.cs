using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Generators;

/// <summary>
/// A place where the browser would draw something the server did not, which fails the build: where it is, the component
/// and the member it concerns, the expression, and why. Either a use of a server value the projection cannot follow
/// (EQ2114), whose reason says what the build cannot tell, or a hand of the host the server's code fills in (EQ2117),
/// whose reason is the hand's type.
/// </summary>
internal sealed class BoundaryStop
{
    public BoundaryStop(Location location, string page, string value, string expression, string reason)
    {
        Location = location; Page = page; Value = value; Expression = expression; Reason = reason;
    }

    public Location Location { get; }
    public string Page { get; }
    public string Value { get; }
    public string Expression { get; }
    public string Reason { get; }

    /// <summary>What <paramref name="syntax"/> says, on one line and no longer than a message can hold.</summary>
    public static string Quote(SyntaxNode syntax)
    {
        var text = string.Join(" ", syntax.ToString().Split(
            new[] { ' ', '\t', '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries));
        return text.Length <= 80 ? text : text.Substring(0, 77) + "...";
    }
}
