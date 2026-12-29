using System.Text.RegularExpressions;

namespace eQuantic.UI.Web;

/// <summary>
/// Whether a word may be broken to fit the room its container has (#2930), said by the declarations that settle it.
/// <para>
/// CSS asks a word how narrow it can be, and a container as wide as what it holds is never under the answer. With
/// <c>overflow-wrap: anywhere</c> the answer is a letter, so the container stops at its room and the word breaks in it, as
/// Photon's and Flutter's do, while a box of a fixed width in it still makes it as wide as the box. It is the wrong answer
/// where a width is settled by what the words ask for: a line whose items share what is short takes from each one down to that
/// width, and a short word beside a long sentence was squeezed to a letter a line (#2912). There a word answers with itself,
/// <c>break-word</c>, and the line is drawn as it always was.
/// </para>
/// <para>
/// <see cref="InALine"/> is whether one is asked: a row, a grid with a column as wide as what it holds and an element out of
/// the flow say it to what they hold, however deep. A share of a line, and a box that has the whole of its stack, are given
/// their width instead of asking for it, and are a room of their own when what gives it was given its own in turn:
/// <see cref="Hugs"/> is whether an element is as wide as what it holds, which a row shared out in equal parts must not be, or
/// the part of a short word is narrower than the word with the page empty beside it. A width in pixels is nobody's to ask, and
/// all it holds knows it stands in one (<see cref="InPixels"/>).
/// </para>
/// <para>
/// A declaration that is always the same text has always the same class, so what it says is written once, in the file every page
/// shares (<see cref="Rules"/>). One with a size in it, a width or a grid's columns, says it in its own atomic rule
/// (<see cref="After"/>), whose TypeScript twin is <c>word-room.ts</c>.
/// </para>
/// </summary>
internal static partial class WordRoom
{
    /// <summary>The custom property that is empty in a line and not there anywhere else, so what reads it before a value
    /// (<c>var(--eq-line) break-word</c>) says the value in a line and nothing outside.</summary>
    public const string InALine = "--eq-line";

    /// <summary>The custom property that is empty where an element is as wide as what it holds, and not there where its width
    /// comes from what holds it, all the way from the window or from a width in pixels.</summary>
    public const string Hugs = "--eq-hugs";

    /// <summary>The custom property that is empty in all that a width in pixels holds, however deep. Such a stack may be as
    /// narrow as the icon it is drawn around, and the mark in its corner is wider than it: "99+" is not broken for that.</summary>
    public const string InPixels = "--eq-px";

    /// <summary>The class of an element out of the flow that has the whole width of what it stands in.</summary>
    public const string RoomClass = "eq-room";

    /// <summary>The class of one that has it to grow into, and is as wide as what it holds.</summary>
    public const string CornerClass = "eq-corner";

    /// <summary>
    /// What each declaration of one text says, for the file every page shares. What an element says of those it holds and what
    /// each says of itself meet on one element, so each has a weight of its own: that its items hug, that they have all of it,
    /// what an item says for itself, a width of all of it, what a line says of its items, a share of the line, and past them
    /// all a width in pixels (<see cref="After"/>).
    /// </summary>
    public static string Rules()
    {
        // The shares of a row are the items whose minimum is nothing, a Flexible and what fills, and what fills with a minimum of its own.
        var (row, share) = (Of("flex-direction:row"), $":is({Of("min-width:0")},.{WebLoweringVisitor.FillsLeast})");
        return string.Concat(
            $":where({Of("align-items:flex-start", "align-items:center", "align-items:flex-end", "grid-area:1 / 1")})>*{{{Hugs}: }}",
            $":where({Of("align-items:stretch")})>:not(x){{{Hugs}:inherit}}",
            // An item of a row that wraps has a line of its own when it is too wide, so nothing is taken from it.
            $":where({Of("flex-wrap:wrap")})>:not(x){{{InALine}:inherit}}",
            $":where({Of("align-self:flex-start", "align-self:center", "align-self:flex-end")}):not(x y){{{Hugs}: }}",
            $":where({Of("align-self:stretch")}):not(x y){{{Hugs}:inherit}}",
            $":where({Of("width:100%")}):not(x y z){{{Hugs}:inherit}}",
            $":where({row}>*,{Of("width:fit-content", "flex:1 0 max-content")}):not(x y z w){{{Hugs}: }}",
            $":where({row}>:not(:only-child)){{{InALine}: }}",
            $":where({row})>{share}{{{Hugs}:inherit}}",
            $":where({row})>{share}:not(:only-child){{{InALine}:var({Hugs})}}",
            $":where({Of("position:absolute", "position:fixed")}){{{Hugs}: ;{InALine}: }}");
    }

    private static string Of(params string[] declarations) => StyleSink.Selecting(declarations);

    /// <summary>What the rule of <paramref name="declaration"/> says after it, or nothing.</summary>
    public static string After(string declaration) =>
        AColumnAsWideAsWhatItHolds().IsMatch(declaration) ? $";:where(&>*):not(x y z w){{{Hugs}: ;{InALine}: }}"
        // Out of a line it is given by the window, and in one the line takes from it down to its words.
        : APartOfTheWindow().IsMatch(declaration) ? $";{Hugs}:var({InALine})"
        : AWidthInPixels().IsMatch(declaration) ? $";&&&{{{Hugs}:initial;{InALine}:initial;{InPixels}: }}"
        : "";

    [GeneratedRegex("^grid-template-columns:(.* )?auto( .*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex AColumnAsWideAsWhatItHolds();

    [GeneratedRegex(@"^width:([0-9.]+vw|calc\([^%]+\))$", RegexOptions.CultureInvariant)]
    private static partial Regex APartOfTheWindow();

    [GeneratedRegex(@"^width:[0-9.]+px$", RegexOptions.CultureInvariant)]
    private static partial Regex AWidthInPixels();
}
