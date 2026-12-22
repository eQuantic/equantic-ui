using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>An anchored panel where it stands in the window (<see cref="AnchoredPanel.In"/>).</summary>
/// <param name="Panel">The panel, laid out.</param>
/// <param name="Bounds">The box it shows in: its own, or the room it was cut to.</param>
/// <param name="Scroll">What scrolls it, when it is taller than that room.</param>
/// <param name="Row">The row the keyboard is on, for a list with one.</param>
internal readonly record struct PlacedPanel(LayoutNode Panel, Rect Bounds, ScrollRegion? Scroll, PanelRow? Row);
