namespace eQuantic.UI.Primitives;

/// <summary>
/// The line a border's side is drawn with (#712). Append-only, as every enum of the vocabulary.
/// <para>
/// The lengths of a dashed and of a dotted line are the browser's on the web, and Photon draws what Chrome draws: a
/// dashed side below 3 wide has dashes of three widths and gaps of two, from 3 up dashes of two widths and gaps of one,
/// and a dotted side has dots one width across, square up to 3 wide and round above, a width apart. A side begins and
/// ends on a whole dash, the gaps of dashes and round dots taking up what its length leaves; along a side square dots
/// stay a width apart and the side takes it at its ends. The widths that pick the rule are device pixels, as
/// Chrome's are: a 2 wide line at scale 2 is 4 pixels, dashed two widths and one and dotted round.
/// </para>
/// </summary>
public enum BorderLine : byte
{
    /// <summary>One unbroken line: the default.</summary>
    Solid,

    /// <summary>Square-ended dashes.</summary>
    Dashed,

    /// <summary>Dots one width across.</summary>
    Dotted,
}
