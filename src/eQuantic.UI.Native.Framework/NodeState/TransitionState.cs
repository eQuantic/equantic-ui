using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a gliding node's position keeps (a styled box, a pinned header, a weighted child): one track
/// per number it glides, and how many custom shadows it drew last. Resolved through the host's
/// <see cref="TransitionClock"/>.
/// </summary>
internal sealed class TransitionState
{
    private sealed class Track
    {
        public float From;
        public float To;
        public double StartMs;
        // The spec the track was retargeted under — duration and curve are the AUTHOR's, per node,
        // not one constant for every animation on the target.
        public float DurationMs;
        public float DelayMs;
        public Curve Easing;
        // The value the glide under way left, and how much of its way it makes: sent back to that value, it takes only
        // the part of its time it has gone (CSS's reversing shortening factor, #3012).
        public float Left;
        public float Factor = 1;
    }

    /// <summary>The tracks, by key and colour component (0 for a number, 0 to 3 for a colour's red,
    /// green, blue and alpha).</summary>
    private readonly Dictionary<(TrackKey Key, int Component), Track> _tracks = new();

    /// <summary>How many shadows of each kind the box drew the last frame it was drawn, or null the first
    /// time (see <see cref="TransitionClock.ShadowsDrawn"/>).</summary>
    public (int Outer, int Inner)? ShadowsDrawn;

    /// <summary>
    /// The value of a track this frame under <paramref name="motion"/>: the target the first time
    /// (transitions animate changes, not appearances), the interpolation otherwise, retargeted from
    /// where it is now when the target changed. <paramref name="moving"/> says whether it is still
    /// on its way.
    /// </summary>
    public float Resolve(TrackKey key, int component, float target, double timeMs, TransitionSpec motion,
        out bool moving)
    {
        if (!_tracks.TryGetValue((key, component), out var track))
        {
            // First sighting: mount AT the target — transitions animate changes, not appearances.
            _tracks[(key, component)] = new Track
            {
                From = target, To = target, StartMs = timeMs, Left = target,
                DurationMs = motion.DurationMs, DelayMs = motion.DelayMs, Easing = motion.Easing,
            };
            moving = false;
            return target;
        }

        var current = ValueAt(track, timeMs);
        if (track.To != target)
        {
            // Retarget: continue from wherever the interpolation currently is, under the spec in
            // force NOW — an author who changed the duration between renders meant the new one.
            var (left, factor) = (current, 1f);
            if (target == track.Left && track.From != track.To && timeMs < track.StartMs + track.DelayMs + track.DurationMs)
            {
                factor = Math.Clamp(MathF.Abs(Progress(track, timeMs) * track.Factor + (1 - track.Factor)), 0f, 1f);
                left = track.To;
            }
            track.From = current;
            track.To = target;
            track.Left = left;
            track.Factor = factor;
            track.StartMs = timeMs;
            track.DurationMs = motion.DurationMs * factor;
            // A wait is waited whole; a head start is part of the way, and shortens with it.
            track.DelayMs = motion.DelayMs >= 0 ? motion.DelayMs : motion.DelayMs * factor;
            track.Easing = motion.Easing;
            current = ValueAt(track, timeMs);
        }

        moving = current != track.To;
        return current;
    }

    /// <summary>Shows <paramref name="value"/> at once and remembers it, so what glides next starts there.</summary>
    public void Hold(TrackKey key, int component, float value)
    {
        if (!_tracks.TryGetValue((key, component), out var track)) _tracks[(key, component)] = track = new Track();
        (track.From, track.To, track.Left, track.Factor) = (value, value, value, 1);
    }

    /// <summary>Snaps a track: forgets it, so a later spec starts from the value shown.</summary>
    public void Forget(TrackKey key, int component) => _tracks.Remove((key, component));

    /// <summary>The value a track is gliding TOWARD, or null when there is no such track.</summary>
    public float? Target(TrackKey key, int component) =>
        _tracks.TryGetValue((key, component), out var track) ? track.To : null;

    private static float ValueAt(Track track, double timeMs)
    {
        if (track.From == track.To) return track.To;
        return track.From + (track.To - track.From) * Progress(track, timeMs);
    }

    /// <summary>How far along its curve the glide is.</summary>
    private static float Progress(Track track, double timeMs)
    {
        // The delay holds the FROM value; the curve is the author's, evaluated for real — the
        // smoothstep that stood in here made every Photon animation move on one curve while the
        // web moved on the one the token named.
        var waited = timeMs - track.StartMs - track.DelayMs;
        // Turned round before it had moved, a glide has no way to make and no time to make it in.
        if (track.DurationMs <= 0) return waited >= 0 ? 1 : 0;
        return track.Easing.Ease(Math.Clamp((float)waited / track.DurationMs, 0f, 1f));
    }
}
