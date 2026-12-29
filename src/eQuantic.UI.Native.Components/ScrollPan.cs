using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>A finger's pan of one scroll view: the axis it moves along, where the finger and the view stood when it was
/// armed, how far the finger had gone and how fast it went at its last move, and what takes the screen to the space the view
/// was laid out in. <c>FromOffset</c>, <c>MaxOffset</c> and <c>Corrected</c>, what the content had moved the view by
/// (<see cref="ScrollClock.CorrectedOf"/>), are read at one moment: what it moves the view by after that moves both the
/// place the pan counts from and the end it stops at (<see cref="From"/>, <see cref="End"/>). <c>Begun</c> is its place
/// among the pans that began, zero for a candidate: of the fingers panning one view, the view follows the last.
/// <c>Waits</c> says another finger took the view from this one.</summary>
internal record struct ScrollPan(Element Element, ScrollAxis Axis, float MaxOffset, float Start, float FromOffset,
    float Gone, double LastTimeMs, float Velocity, bool Active, Matrix2D? Space, float Corrected, int Begun = 0,
    bool Waits = false)
{
    /// <summary>What the content moved the view by since <c>FromOffset</c> was read.</summary>
    private readonly float Grown => ScrollClock.CorrectedOf(Element) - Corrected;

    /// <summary>Where the view stood when the pan was counted from there, moved by what its content moved it by since.</summary>
    public readonly float From => FromOffset + Grown;

    /// <summary>Where the content of the view ends now.</summary>
    public readonly float End => MaxOffset + Grown;

    /// <summary>The pan counted from <paramref name="offset"/> from now on, with the end its content has now.</summary>
    public readonly ScrollPan CountedFrom(float offset) =>
        this with { FromOffset = offset, MaxOffset = End, Corrected = ScrollClock.CorrectedOf(Element) };
}
