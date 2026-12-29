using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>A finger's pan of one scroll view: the axis it moves along, where the finger and the view stood when it was
/// armed, how far the finger had gone and how fast it went at its last move, and what takes the screen to the space the view
/// was laid out in. <c>Begun</c> is its place among the pans that began, zero for a candidate: of the fingers panning one
/// view, the view follows the last. <c>Waits</c> says another finger took the view from this one.</summary>
internal record struct ScrollPan(Element Element, ScrollAxis Axis, float MaxOffset, float Start, float FromOffset,
    float Gone, double LastTimeMs, float Velocity, bool Active, Matrix2D? Space, int Begun = 0, bool Waits = false);
