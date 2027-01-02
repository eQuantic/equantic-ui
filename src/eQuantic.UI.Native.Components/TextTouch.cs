using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A finger on the text of a field that may come to select in it (#3432): one that stays still until it holds the word under
/// it, one that landed on the caret and may move it, or one that has a handle.
/// </summary>
/// <param name="field">The field's position.</param>
/// <param name="part">What it moves once it has the pointer.</param>
/// <param name="at">Where it went down, in window coordinates.</param>
internal sealed class TextTouch(Element field, TextPart part, Point at)
{
    public Element Field { get; } = field;

    public TextPart Part { get; set; } = part;

    public Point At { get; } = at;

    /// <summary>The time of the first frame after it went down, which a hold is counted from.</summary>
    public double? PressedAtMs { get; set; }

    /// <summary>Whether it has the pointer: everything else the press armed is over, and what it does is select.</summary>
    public bool Taken { get; set; }

    /// <summary>Whether it moved past the slop since.</summary>
    public bool Moved { get; set; }

    /// <summary>Where it is, in window coordinates: the page may move under it.</summary>
    public Point Last { get; set; } = at;

    /// <summary>From the finger to the middle of the line it moves, kept while it moves: a handle hangs under its line, and the
    /// end would jump down to the finger.</summary>
    public Point Reach { get; set; }

    /// <summary>The word a hold took, which stays selected wherever the finger goes on to.</summary>
    public (int Start, int End) Word { get; set; }
}
