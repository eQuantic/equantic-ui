using System.Text.RegularExpressions;

namespace eQuantic.UI.Web;

/// <summary>
/// Whether a word may be broken to fit the room its container has (#2930), said by the declarations that settle it and
/// written in their own atomic rules. The TypeScript twin is <c>word-room.ts</c>.
/// <para>
/// CSS asks a word how narrow it can be, and a container as wide as what it holds is never under the answer. With
/// <c>overflow-wrap: anywhere</c> the answer is a letter, so the container stops at its room and the word breaks in it, as
/// Photon's and Flutter's do. It is the wrong answer in one place: a line whose items share what is short takes from each
/// one down to that width, and a short word beside a long sentence was squeezed to a letter a line (#2912). There a word
/// answers with itself, <c>break-word</c>.
/// </para>
/// <para>
/// So <see cref="Variable"/> is what every text wraps by, <c>anywhere</c> where nothing said otherwise. A row, and a grid with
/// a column as wide as what it holds, hand <c>break-word</c> to the items that stand beside another. An element whose width is
/// not its words' to decide (a width in pixels, a minimum of zero, a place out of the flow) hands <c>anywhere</c> again to
/// what is in it, and so does a row that wraps, which gives an item too wide a line of its own.
/// </para>
/// </summary>
internal static partial class WordRoom
{
    /// <summary>The custom property a text's <c>overflow-wrap</c> reads.</summary>
    public const string Variable = "--eq-wrap";

    // The item's own word on it, of one class, wins over the line's, which weighs nothing.
    private const string Within = $";{Variable}:anywhere";
    private const string EachItem = $";&>:where(*){{{Variable}:anywhere}}";
    private const string ItemsSideBySide = $";:where(&>:not(:only-child)){{{Variable}:break-word}}";

    /// <summary>What the rule of <paramref name="declaration"/> says after it, or nothing.</summary>
    public static string After(string declaration) =>
        SharesALine().IsMatch(declaration) ? ItemsSideBySide
        : declaration == "flex-wrap:wrap" ? EachItem
        : SettlesItsWidth().IsMatch(declaration) ? Within
        : "";

    [GeneratedRegex("^(flex-direction:row|grid-template-columns:(auto .*|.* auto( .*)?))$", RegexOptions.CultureInvariant)]
    private static partial Regex SharesALine();

    [GeneratedRegex("^(min-width:0|position:(absolute|fixed)|width:[0-9.]+px)$", RegexOptions.CultureInvariant)]
    private static partial Regex SettlesItsWidth();
}
