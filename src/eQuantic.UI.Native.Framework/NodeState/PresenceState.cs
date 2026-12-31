using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a <see cref="Presence"/>'s position keeps: when its entrance began, and the last paint of its
/// subtree. When the position leaves the tree, that paint is handed to the clock that ran the entrance,
/// which replays it as the exit.
/// </summary>
internal sealed class PresenceState : IDisposable
{
    /// <summary>The clock whose entrance this is, which takes the exit.</summary>
    public PresenceClock? Clock;

    /// <summary>The frame time the entrance began at, or NaN before the first measure.</summary>
    public double EnteredAtMs = double.NaN;

    /// <summary>How the subtree enters, and so how its exit leaves.</summary>
    public PresenceMotion Kind;

    /// <summary>What the last frame that drew the subtree drew of it, with the textures of its texts and pictures.</summary>
    public Picture? LastPaint;

    /// <summary>The frame that drew <see cref="LastPaint"/>, and where in its commands the subtree's begin.</summary>
    public (int Frame, int From) LastPaintIn;

    /// <summary>When <see cref="LastPaint"/> was painted, counted across every presence of the clock:
    /// the order two exits that start together are drawn in.</summary>
    public long PaintedAt;

    /// <summary>The position left the tree: its last paint leaves as an exit.</summary>
    public void Dispose()
    {
        if (Clock is { } clock && LastPaint is { } paint) clock.Depart(Kind, paint, LastPaintIn, PaintedAt);
        Clock = null;
        LastPaint = null;
    }
}
