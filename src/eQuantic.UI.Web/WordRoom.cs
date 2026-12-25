using System.Text.RegularExpressions;

namespace eQuantic.UI.Web;

/// <summary>
/// Whether a word may be broken to fit the room its container has (#2930), said by the declarations that settle it and
/// written in their own atomic rules. The TypeScript twin is <c>word-room.ts</c>.
/// <para>
/// CSS asks a word how narrow it can be, and a container as wide as what it holds is never under the answer. With
/// <c>overflow-wrap: anywhere</c> the answer is a letter, so the container stops at its room and the word breaks in it, as
/// Photon's and Flutter's do, while a box of a fixed width in it still makes it as wide as the box. It is the wrong answer
/// where a width is settled by what the words ask for: a line whose items share what is short takes from each one down to that
/// width, and a short word beside a long sentence was squeezed to a letter a line (#2912). There a word answers with itself,
/// <c>break-word</c>.
/// </para>
/// <para>
/// So <see cref="InALine"/> is whether one is asked: a row, a grid with a column as wide as what it holds and an element out of
/// the flow say it to what they hold, however deep, since the line asks for all of it. A share, whose minimum is zero, is not
/// asked by the line it stands in, only by one that line stands in, so it takes what its own line was told. A width that no
/// word takes part in (one in pixels, one of the window, a view that scrolls across) ends it. In a line a container would be as
/// wide as its longest word again, so where a room is settled inside one (a share of it, a cap in pixels, a grid's column)
/// <see cref="Cap"/> says that nothing in it is wider than what holds it, until the next line.
/// </para>
/// </summary>
internal static partial class WordRoom
{
    /// <summary>The custom property that is empty in a line and not there anywhere else, so what reads it before a value
    /// (<c>var(--eq-line) break-word</c>) says the value in a line and nothing outside.</summary>
    public const string InALine = "--eq-line";

    /// <summary>The custom property of how wide what stands in a room may be, read after <see cref="InALine"/>.</summary>
    public const string Cap = "--eq-cap";

    /// <summary>The class of an element that is a room of its own wherever it stands: its width is not asked of its words.</summary>
    public const string RoomClass = "eq-room";

    /// <summary>The value of <see cref="Cap"/> in a line, and no value out of one.</summary>
    public const string CapInALine = $"var({InALine}) var({Cap})";

    // Four weights, since one element may hold several of these and its classes come in no order: what a line says of its
    // items weighs nothing, then what a row that wraps says of them, then a share, then a width of the element's own.
    private const string ItemsOfARow = $";:where(&>:not(:only-child)){{{InALine}: ;{Cap}:initial}}";
    private const string ItemsOfAGrid = $";:where(&>:not(:only-child)){{{InALine}: ;{Cap}:100%}}";
    private const string OutOfTheFlow = $";:where(&){{{InALine}: ;{Cap}:initial}}";

    // An item of a row that wraps has a line of its own when it is too wide, so nothing is taken from it: it stands where the
    // row does.
    private const string ItemsThatWrap = $";:where(&)>:not(x){{{InALine}:inherit;{Cap}:inherit}}";

    private const string AShare = $";:where(&):not(x y){{{InALine}:inherit;{Cap}:100%}}";

    /// <summary>What the rule of <paramref name="declaration"/> says after it, or nothing.</summary>
    public static string After(string declaration) => declaration switch
    {
        "flex-direction:row" => ItemsOfARow,
        "flex-wrap:wrap" => ItemsThatWrap,
        "position:absolute" or "position:fixed" => OutOfTheFlow,
        "min-width:0" => AShare,
        _ when AsWideAsWhatItHolds().IsMatch(declaration) => ItemsOfAGrid,
        _ when AWidthNoWordTakesPartIn().IsMatch(declaration) => $";{InALine}:initial",
        _ when ACapNoWordTakesPartIn().IsMatch(declaration) => $";{Cap}:100%",
        _ => "",
    };

    [GeneratedRegex("^grid-template-columns:(auto .*|.* auto( .*)?)$", RegexOptions.CultureInvariant)]
    private static partial Regex AsWideAsWhatItHolds();

    [GeneratedRegex(@"^(width:([0-9.]+(px|vw)|calc\([^%]+\))|overflow-x:auto)$", RegexOptions.CultureInvariant)]
    private static partial Regex AWidthNoWordTakesPartIn();

    [GeneratedRegex(@"^max-width:([0-9.]+(px|vw)|calc\([^%]+\))$", RegexOptions.CultureInvariant)]
    private static partial Regex ACapNoWordTakesPartIn();
}
