using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// The face the sheet's cross-target goldens set their text in (#989, 7.2): a TrueType font whose every printable
/// character is as wide as <see cref="ApproximateTextMeasurer"/> measures it, so a browser lays the text out where
/// Photon's Reference backend does and a caret, a list's panel and a hint land on the same pixels on both targets.
/// <para>
/// The advances are not copied from the measurer's constants: each one is what the measurer answers for that character
/// alone at an em of 1000 units, so a class of advances that moves there moves the face, and
/// <c>ApproximateFaceFileTests</c> fails on the committed file until it is written again. The glyphs are plain boxes,
/// which no golden compares (the check masks every text box) and the Reference backend draws as bars anyway.
/// </para>
/// <para>
/// The line height is not the face's to give: the measurer takes it from the <see cref="TypeStyle"/>, and a browser
/// sets <c>line-height</c> from the same style, so both targets stack lines alike with any ascent and descent. The
/// face keeps <see cref="TestFont"/>'s.
/// </para>
/// </summary>
internal static class ApproximateFace
{
    /// <summary>The family's name, written into the file and declared by the page that sets text in it.</summary>
    public const string Family = "eQuantic Approximate Face";

    /// <summary>The em the advances are written in.</summary>
    private const int UnitsPerEm = 1000;

    private static readonly TypeStyle OneEm = new(UnitsPerEm, UnitsPerEm, FontWeight.Regular, 0, TypeScaling.Linear(1, 1));

    /// <summary>What the measurer says <paramref name="character"/> is wide, in units of the em.</summary>
    public static int AdvanceOf(char character) =>
        (int)MathF.Round(ApproximateTextMeasurer.Instance.Measure(character.ToString(), OneEm, TypeScale.None, float.PositiveInfinity, 0).Width);

    /// <summary>The font file: the printable ASCII range at the measurer's advances.</summary>
    public static byte[] Build() => TestFont.Build(Family, advance: AdvanceOf('x'), advanceOf: AdvanceOf);
}
