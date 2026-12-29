using eQuantic.UI.Native.Framework;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The states a place lends what stands in it (<see cref="PressScope.Look"/>), kept for a subtree painted later than the walk
/// reaches it, when the scope has gone back to what stood before: the chrome fixed to the window, and what a Hero's flight
/// carries (#1561).
/// </summary>
/// <param name="SurfaceScrolled">Whether the surface it is written in had scrolled.</param>
/// <param name="InScrolledHeader">Whether it stands in a scrolled header.</param>
/// <param name="CollapseFraction">How far the collapsing header it is written in has collapsed: the fraction the web's
/// <c>--eq-collapse</c> hands it through the document (#1558).</param>
/// <param name="Control">The states of the control it is a part of.</param>
internal readonly record struct PlaceLook(bool SurfaceScrolled, bool InScrolledHeader, float? CollapseFraction,
    ControlScope Control)
{
    /// <summary>This look with nobody's touch in it, which a drawing of the subtree elsewhere keeps: its control's press,
    /// focus and hover stay with the control, and that it holds text goes with the drawing (#3010).</summary>
    public PlaceLook Untouched() =>
        this with { Control = Control with { InPressedControl = false, InFocusedControl = false, ControlHovered = null } };
}
