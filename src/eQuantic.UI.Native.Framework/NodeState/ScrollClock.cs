using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// The host's scroll MOTION (scroll compositor v1): whether a wheel glides, the scroll views gliding
/// toward where a wheel or a fling sent them, and their advance before each frame. Where a view IS
/// lives on its position (<see cref="NodeStates"/>), so the next scroll view drawn at its place
/// starts at its own offset; the host moves a view through this clock, by the view's element, and the
/// layout reads the offset off the element with no clock at all.
/// </summary>
public sealed class ScrollClock
{
    /// <summary>
    /// How much of the remaining distance is covered each millisecond, as a fraction. Exponential
    /// rather than a fixed duration because notches ARRIVE while the last one is still settling:
    /// a duration would restart on every one, and the content would crawl. Chasing a target eats
    /// them all — the wheel stays in charge, the pixels just stop teleporting.
    /// </summary>
    private const float SmoothingPerMs = 0.022f;

    /// <summary>Below this the glide is over — a fraction of a pixel is not a frame's worth.</summary>
    private const float RestingDp = 0.5f;

    /// <summary>
    /// How far a fling carries per dp/ms of release velocity. The glide's own decay does the
    /// slowing down, so this only says how much runway the flick buys.
    /// </summary>
    private const float FlingReach = 90;

    private readonly List<ScrollState> _gliding = new();

    /// <summary>The frame the glides last moved on, or NaN while nothing glides: a window at rest draws no frame, and
    /// the time it rested is no part of the glide that starts next (#2861).</summary>
    private double _lastTimeMs = double.NaN;

    /// <summary>
    /// Whether a wheel or drag glides to where it was sent instead of jumping. On by default; the
    /// host turns it off for an app that asked, and ALWAYS off under Reduce Motion — a smooth
    /// scroll is movement, and that setting means what it says.
    /// </summary>
    public bool Smooth { get; set; } = true;

    /// <summary>Where the view at <paramref name="at"/> stands, or null when there is no view there, or none
    /// drawn yet.</summary>
    public static float? OffsetOf(Element? at) => NodeStates.Find<ScrollState>(at)?.Offset;

    /// <summary>What its content has moved the view at <paramref name="at"/> by so far: its corrections
    /// (<see cref="ScrollView.OffsetCorrection"/>), without what an end refused, and what an end that came nearer took. The
    /// host counts a finger's scroll from its press, and moves that start by what this changed by since.</summary>
    public static float CorrectedOf(Element? at) => NodeStates.Find<ScrollState>(at)?.Corrected ?? 0;

    /// <summary>
    /// Writes back where <paramref name="view"/>, a <see cref="ScrollView"/>'s node, stands once its frame is laid out,
    /// which is where the realizer paints it. The frame's measures read where the view stood and write nothing, since any
    /// of them may be provisional: this is the node the frame keeps.
    /// </summary>
    /// <returns>Whether the end of content that shrank since the last frame pulled the view back.</returns>
    public static bool Settle(LayoutNode view)
    {
        if (view.Source is not ScrollView scroll || NodeStates.For<ScrollState>(view.Element) is not { } state) return false;
        state.Settle(scroll, view.ScrollOffset, view.ScrollRange);
        return state.Cut > 0;
    }

    /// <summary>
    /// Writes back where what scrolls at <paramref name="at"/> stands once its frame is laid out, for a box that is no
    /// <see cref="ScrollView"/>: a panel cut to the room it has, <paramref name="range"/> taller than that. One nothing
    /// has scrolled keeps nothing.
    /// </summary>
    public static void Settle(Element? at, float standing, float range) =>
        NodeStates.Find<ScrollState>(at)?.Settle(standing, range);

    /// <summary>
    /// Writes back where the field at <paramref name="at"/> stands once its caret took it there: <see cref="Settle(Element?, float, float)"/>,
    /// and a glide on its way ends, since it was going where the caret is not.
    /// </summary>
    internal static void Follow(Element? at, float standing, float range)
    {
        if (NodeStates.Find<ScrollState>(at) is not { } view) return;
        view.Target = null;
        view.Settle(standing, range);
    }

    /// <summary>
    /// Puts an offset exactly where the caller says, now. This is what a FINGER does: the content
    /// is under it and follows it, with nothing to smooth — smoothing a direct manipulation is how
    /// a surface stops feeling attached to the hand. A glide on its way ends, though the view stands there already.
    /// </summary>
    public bool ScrollTo(Element at, float offset, float maxOffset)
    {
        if (NodeStates.For<ScrollState>(at) is not { } view) return false;
        view.Target = null;
        var next = Math.Clamp(offset, 0, MathF.Max(0, maxOffset));
        if (view.Offset == next) return false;
        view.Offset = next;
        return true;
    }

    /// <summary>
    /// Sends the view at <paramref name="at"/> to <paramref name="offset"/>, clamped to [0, <paramref name="maxOffset"/>]:
    /// gliding, or there at once where nothing glides (<see cref="Smooth"/>). Sent to where it stands it stays there, and a
    /// glide that was taking it elsewhere ends. Returns true when it has somewhere to go.
    /// </summary>
    public bool GlideTo(Element at, float offset, float maxOffset)
    {
        if (!Smooth) return ScrollTo(at, offset, maxOffset);
        if (NodeStates.For<ScrollState>(at) is not { } view) return false;
        var current = Within(view.Offset, maxOffset);
        var target = Within(offset, maxOffset);
        if (target == current) return ScrollTo(at, offset, maxOffset);
        Glide(view, current, target);
        view.Sent = true;
        return true;
    }

    /// <summary>
    /// Carries on after the finger lifts, in proportion to how fast it was moving. The glide is
    /// already an exponential decay, so a fling is nothing more than a target far enough away —
    /// the slowing down comes free and matches every other movement in the app.
    /// </summary>
    public bool Fling(Element at, float velocity, float maxOffset)
    {
        if (!Smooth || MathF.Abs(velocity) < 0.05f) return false;
        if (NodeStates.For<ScrollState>(at) is not { } view) return false;
        var current = Within(view.Offset, maxOffset);
        var target = Within(current + velocity * FlingReach, maxOffset);
        if (target == current) return false;
        Glide(view, current, target);
        return true;
    }

    /// <summary>Adjusts an offset by <paramref name="delta"/> (positive scrolls toward the content
    /// end), clamped to [0, <paramref name="maxOffset"/>]. Returns true when the value changed. A notch adds to where the
    /// ones before it are going, and to where the view stands when an ask was taking it somewhere: the person has it now.</summary>
    public bool ScrollBy(Element at, float delta, float maxOffset)
    {
        if (NodeStates.For<ScrollState>(at) is not { } view) return false;
        var current = Within(view.Offset, maxOffset);
        if (view.Sent) view.Target = null;
        var from = Smooth && view.Target is { } pending ? pending : current;
        var next = Within(from + delta, maxOffset);

        if (!Smooth)
        {
            if (next == current) return false;
            view.Offset = next;
            return true;
        }

        if (next == from && MathF.Abs(next - current) < RestingDp) return false;
        Glide(view, current, next);
        return true;
    }

    /// <summary>An offset inside a range of <paramref name="maxOffset"/>, which is where the view that has it stands.</summary>
    private static float Within(float offset, float maxOffset) => Math.Clamp(offset, 0, MathF.Max(0, maxOffset));

    /// <summary>
    /// Sends <paramref name="view"/> from where it stands, written on it, to <paramref name="target"/>: one an app
    /// asked past the end (ScrollView.Request) stands at the end, and unwritten it stayed there until the glide had
    /// crossed the hidden excess. A movement that moves nothing writes nothing.
    /// </summary>
    private void Glide(ScrollState view, float standing, float target)
    {
        // A glide that starts here is counted from where the view stands, cut included.
        if (view.Target is null) view.TargetCut = view.Cut;
        view.Offset = standing;
        view.Target = target;
        view.Sent = false;
        if (view.Listed) return;
        view.Listed = true;
        _gliding.Add(view);
    }

    /// <summary>
    /// Moves every gliding offset toward its target for the time that passed. Returns true while
    /// anything is still moving, which is what keeps the frames coming — and stops them the moment
    /// it arrives, so a still page costs nothing. A view whose position left the tree stops where it
    /// was, and so does one a finger took since (<see cref="ScrollTo"/> drops its target).
    /// <para>
    /// The first frame of a glide from rest is its beginning, drawn where the view stands, as Flutter's ticker counts from
    /// its first tick and as a table's scroll does (<c>TableScroll.Advance</c>).
    /// </para>
    /// </summary>
    public bool Advance(double timeMs)
    {
        for (var i = _gliding.Count - 1; i >= 0; i--)
        {
            var view = _gliding[i];
            if (view.Target is not null && !view.Released) continue;
            view.Listed = false;
            _gliding.RemoveAt(i);
        }

        if (_gliding.Count == 0)
        {
            _lastTimeMs = double.NaN;
            return false;
        }

        // Smoothing switched off with a glide in flight — because the app said so, or because
        // Reduce Motion arrived. What was asked for still has to HAPPEN; it just happens now.
        if (!Smooth)
        {
            foreach (var view in _gliding) Land(view);
            _gliding.Clear();
            return true;
        }

        var elapsed = double.IsNaN(_lastTimeMs) ? 0 : MathF.Max(0, (float)(timeMs - _lastTimeMs));
        _lastTimeMs = timeMs;
        if (elapsed <= 0) return true;

        // 1 - (1-k)^dt: the same fraction per millisecond however long the frame took, so the glide
        // looks the same at 120 Hz and at 30.
        var step = 1 - MathF.Pow(1 - SmoothingPerMs, elapsed);
        for (var i = _gliding.Count - 1; i >= 0; i--)
        {
            var view = _gliding[i];
            var target = view.Target!.Value;
            var current = view.Offset;
            var distance = target - current;
            if (MathF.Abs(distance) < RestingDp)
            {
                // One last frame lands exactly on the target.
                Land(view);
                _gliding.RemoveAt(i);
                continue;
            }

            view.Offset = current + distance * step;
        }

        return true;
    }

    private static void Land(ScrollState view)
    {
        view.Offset = view.Target!.Value;
        view.Cut = view.TargetCut;
        view.Target = null;
        view.Listed = false;
    }
}
