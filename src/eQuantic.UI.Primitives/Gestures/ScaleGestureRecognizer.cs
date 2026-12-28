namespace eQuantic.UI.Primitives;

/// <summary>
/// Two or more fingers that carry, scale and turn what is under them, on a screen or on a trackpad (#1663): Flutter's
/// <c>ScaleGestureRecognizer</c>. A <see cref="Scalable"/> hosts it, and an app hosts it beside recognizers of its own in a
/// <see cref="RawGestureDetector"/>.
/// <list type="bullet">
/// <item>One finger is never its own: it lets it go at its up, so what the finger is on is pressed, and a list around it
/// scrolls. A mouse has no second finger, and is not heard.</item>
/// <item>Two fingers are its own once one of them travels past <see cref="Touch.PressCancelSlop"/>: before that they may be
/// two taps. Each finger counts from the movement that took it past, whole, and what it did before counts for nothing: the
/// gesture starts with no jump, and two fingers that go the same way turn nothing, however few of their movements the system
/// tells.</item>
/// <item>A finger that lands or lifts while two remain changes nothing, and the gesture goes on. It ends when fewer are
/// left.</item>
/// <item>A trackpad's gesture is its own by a pinch or a turn, or by a swipe that nothing else took.</item>
/// </list>
/// </summary>
[TwinIsTranspiled]
public sealed class ScaleGestureRecognizer : GestureRecognizer
{
    /// <summary>What a trackpad's pinch scales by before it is one, on either side of 1.</summary>
    private const float PinchSlop = 0.05f;

    /// <summary>What a trackpad's fingers turn by before it is a turn, in radians: three degrees.</summary>
    private const float TurnSlop = 0.05f;

    /// <summary>How many times larger one step without fingers makes the content.</summary>
    private const float ZoomStep = 1.25f;

    /// <summary>The fingers it follows, in the order they landed.</summary>
    private readonly List<ScaleFinger> _fingers = new();

    /// <summary>What the trackpad's gesture it follows did so far, or null while it follows none.</summary>
    private PanZoomReading? _pad;

    /// <summary>Whether the trackpad's gesture is its own.</summary>
    private bool _padWon;

    private bool _going;
    private ScaleReading _reading;

    /// <summary>The gesture began: nothing scaled, turned or moved yet.</summary>
    public Action<ScaleReading>? OnStart { get; set; }

    /// <summary>The fingers moved.</summary>
    public Action<ScaleReading>? OnUpdate { get; set; }

    /// <summary>Fewer than two fingers are left, or the system took them. It hears the whole gesture.</summary>
    public Action<ScaleReading>? OnEnd { get; set; }

    public override bool IsPointerAllowed(PointerEvent down) => down.Kind != PointerKind.Mouse && _pad is null;

    public override bool IsPanZoomAllowed(PointerEvent start) => _fingers.Count == 0;

    /// <summary>The step of the zoom without fingers <paramref name="key"/> asks for on every target: 1 larger, -1 smaller,
    /// null for a key that zooms nothing. The equals sign is the plus key with no Shift held.</summary>
    public static int? StepOf(string key) => key is "+" or "=" ? 1 : key == "-" ? -1 : null;

    /// <summary>
    /// A step of the zoom without fingers, from a key or an assistive technology, in a box of <paramref name="box"/>: larger
    /// with a positive <paramref name="direction"/>, smaller with a negative one. It is heard as a gesture about the box's
    /// middle, whole. Nothing while fingers have it.
    /// </summary>
    public void Zoom(int direction, Size box)
    {
        if (_going || direction == 0) return;
        var middle = new Point(box.Width / 2, box.Height / 2);
        Begin(middle);
        Advance(middle, middle, direction > 0 ? ZoomStep : 1 / ZoomStep, 0);
        End();
    }

    protected override void AddAllowedPointer(PointerEvent down)
    {
        if (down.Phase == PointerPhase.PanZoomStart)
        {
            _pad = down.PanZoom;
            _padWon = false;
            return;
        }
        // Two fingers travel from where they are as the second lands, and one that joins them needs to travel nowhere.
        if (!_going) Rest();
        _fingers.Add(new ScaleFinger(down.Pointer, down.Position) { Counts = _going });
        if (_going) ResolvePointer(down.Pointer, GestureDisposition.Accepted);
    }

    public override void AcceptGesture(int pointer)
    {
        if (_pad is not null) _padWon = true;
    }

    public override void RejectGesture(int pointer)
    {
        if (_pad is not null) _pad = null;
        else Leave(pointer);
    }

    protected override void HandleEvent(PointerEvent ev)
    {
        switch (ev.Phase)
        {
            case PointerPhase.Move:
                Move(ev);
                break;
            case PointerPhase.Up:
            case PointerPhase.Cancel:
                // One finger alone is what it was on's.
                if (!_going) ResolvePointer(ev.Pointer, GestureDisposition.Rejected);
                Leave(ev.Pointer);
                break;
            case PointerPhase.PanZoomUpdate:
                MovePad(ev);
                break;
            case PointerPhase.PanZoomEnd:
                if (!_going) Resolve(GestureDisposition.Rejected);
                _pad = null;
                End();
                break;
        }
    }

    private void Move(PointerEvent ev)
    {
        var finger = Find(ev.Pointer);
        if (finger is null) return;
        finger.Counts = finger.Counts || _fingers.Count > 1 && Distance(finger.From, ev.Position) > Touch.PressCancelSlop;
        if (finger.Counts && !_going)
        {
            Resolve(GestureDisposition.Accepted);
            if (_fingers.Count > 1) Begin(Middle());
        }
        if (!finger.Counts || !_going)
        {
            finger.At = ev.Position;
            return;
        }
        var from = Middle();
        var (spread, angle) = (Spread(from), Angle());
        finger.At = ev.Position;
        var to = Middle();
        var parted = Spread(to);
        // Fingers on one point have no distance to grow from.
        var scale = spread > 0 && parted > 0 ? parted / spread : 1;
        Advance(from, to, scale, Turn(Angle() - angle));
    }

    private void MovePad(PointerEvent ev)
    {
        if (_pad is not { } before) return;
        var now = ev.PanZoom;
        _pad = now;
        if (!_going)
        {
            if (!_padWon)
            {
                if (!PastThePadsSlop(now.Pan, now.Scale, now.Rotation)) return;
                Resolve(GestureDisposition.Accepted);
                if (_pad is null) return;
            }
            Begin(ev.Position);
        }
        var to = new Point(ev.Position.X + now.Pan.X - before.Pan.X, ev.Position.Y + now.Pan.Y - before.Pan.Y);
        Advance(ev.Position, to, before.Scale > 0 ? now.Scale / before.Scale : 1, now.Rotation - before.Rotation);
    }

    private void Begin(Point at)
    {
        _going = true;
        _reading = new ScaleReading(at, Point.Zero, 1, 0);
        OnStart?.Invoke(_reading);
    }

    private void Advance(Point from, Point to, float scale, float turn)
    {
        _reading = _reading.Next(from, to, scale, turn);
        OnUpdate?.Invoke(_reading);
    }

    private void End()
    {
        if (!_going) return;
        _going = false;
        Rest();
        OnEnd?.Invoke(_reading);
    }

    /// <summary>The fingers left have to travel again before they are a gesture.</summary>
    private void Rest()
    {
        foreach (var finger in _fingers)
        {
            finger.From = finger.At;
            finger.Counts = false;
        }
    }

    private void Leave(int pointer)
    {
        var finger = Find(pointer);
        if (finger is null) return;
        _fingers.Remove(finger);
        if (_fingers.Count < 2) End();
    }

    private ScaleFinger? Find(int pointer)
    {
        foreach (var finger in _fingers)
            if (finger.Pointer == pointer) return finger;
        return null;
    }

    private static bool PastThePadsSlop(Point pan, float scale, float rotation) =>
        scale > 1 + PinchSlop || scale < 1 / (1 + PinchSlop) || MathF.Abs(rotation) > TurnSlop
        || Distance(Point.Zero, pan) > Touch.PressCancelSlop;

    /// <summary>The point between the fingers.</summary>
    private Point Middle()
    {
        var (x, y) = (0f, 0f);
        foreach (var finger in _fingers)
        {
            x += finger.At.X;
            y += finger.At.Y;
        }
        return new Point(x / _fingers.Count, y / _fingers.Count);
    }

    /// <summary>How far the fingers are from <paramref name="middle"/>, on average.</summary>
    private float Spread(Point middle)
    {
        var sum = 0f;
        foreach (var finger in _fingers) sum += Distance(finger.At, middle);
        return sum / _fingers.Count;
    }

    /// <summary>The angle of the line from the first finger to the second.</summary>
    private float Angle() => _fingers.Count < 2 ? 0
        : MathF.Atan2(_fingers[1].At.Y - _fingers[0].At.Y, _fingers[1].At.X - _fingers[0].At.X);

    /// <summary>The shorter way around: an angle that goes past the half turn comes back from the other side.</summary>
    private static float Turn(float by) =>
        by > MathF.PI ? by - 2 * MathF.PI : by <= -MathF.PI ? by + 2 * MathF.PI : by;

    private static float Distance(Point one, Point other)
    {
        var (across, down) = (one.X - other.X, one.Y - other.Y);
        return MathF.Sqrt(across * across + down * down);
    }
}
