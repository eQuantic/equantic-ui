using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// What a page does with patterns (#1131): the server draws each answer with .NET's <c>Regex</c> and the browser with the
/// runtime's twin, so an answer that differs is a text the page hydrates otherwise. Each line is one JavaScript's own
/// engine answers in another way, or refuses.
/// </summary>
[Page("/patterns")]
public sealed class PatternsPage : StatelessComponent
{
    private static readonly Regex Address = new(@"^(?<name>[\w-.]+)@(?<host>[\w-]+)\.com$", RegexOptions.IgnoreCase);

    private static string Host(Match match) => match.Success ? match.Groups["host"].Value : "none";

    private static string Initials(string text)
    {
        var initials = "";
        foreach (Match word in Regex.Matches(text, @"\b\p{L}")) initials += word.Value;
        return initials;
    }

    private static string Refusal(string pattern)
    {
        try
        {
            return new Regex(pattern).ToString();
        }
        catch (ArgumentException error)
        {
            return error.Message;
        }
    }

    public override VisualNode Build(ComponentContext context) => Column(gap: Space.S2, children: [
        Text("Host: " + Host(Address.Match("Érica.B-c@Equantic-UI.com")), TypeRole.BodyM),
        Text("Initials: " + Initials("Édouard çelik 9lives"), TypeRole.BodyM),
        Text("Slug: " + Regex.Replace("São Paulo, 25 de março", @"\W+", "-"), TypeRole.BodyM),
        Text("Swapped: " + Regex.Replace("John Smith", @"(?<first>\w+)\s(\w+)", "$1, ${first}"), TypeRole.BodyM),
        Text("Doubled: " + Regex.Replace("a1b22", @"\d+", number => number.Value + number.Value), TypeRole.BodyM),
        Text("Lines: " + string.Join("|", Regex.Split("one\r\ntwo\nthree", @"\r?\n")), TypeRole.BodyM),
        Text("Refused: " + Refusal("*a\\q"), TypeRole.BodyM),
    ]);
}
