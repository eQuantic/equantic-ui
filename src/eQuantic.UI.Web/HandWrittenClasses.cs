using System.Collections.Frozen;

namespace eQuantic.UI.Web;

/// <summary>
/// The classes the realizer and the theme's stylesheet write by hand whose name a hash can also spell: <c>eq-</c> and up
/// to seven base-36 characters. They are owned before a page names anything, so an atomic declaration offered one takes
/// its next name, and no declaration draws, or is drawn by, a rule of the theme's own (#1947). The TypeScript twin is
/// <c>HAND_WRITTEN_CLASSES</c>.
/// <para>
/// <c>AHandWrittenClassIsNeverAHashsTests</c> reads the sources and fails on a name of that shape that is not here, so a
/// new class joins the list or takes a name no hash spells (a longer one, or one with a hyphen).
/// </para>
/// </summary>
internal static class HandWrittenClasses
{
    public static readonly FrozenSet<string> Names = FrozenSet.ToFrozenSet(
        ["eq-box", "eq-corner", "eq-desc", "eq-entry", "eq-field", "eq-ink", "eq-layer", "eq-lift", "eq-link", "eq-loop", "eq-press", "eq-room", "eq-shape", "eq-slot"],
        StringComparer.Ordinal);
}
