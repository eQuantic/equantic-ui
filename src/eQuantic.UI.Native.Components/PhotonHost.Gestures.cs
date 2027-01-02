using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The arena on Photon (#1563): Flutter's, whole. A pointer that goes down opens an arena whose members are the
/// recognizers of the <see cref="RawGestureDetector"/>s under it (hit by the listeners' rule, <see cref="HeardAt"/>)
/// and the host's own gestures the press armed (<see cref="BuiltInGesture"/>), in hit order, the innermost first;
/// the arena is the vocabulary's <see cref="GestureRouter"/>, the same code the browser runs transpiled.
/// <para>
/// Every built-in keeps the arming it had and takes the press when it arms (<see cref="TakePress"/>): the others end
/// there, and it asks for the pointer (<see cref="AskFor"/>), so one that then loses to it in the arena has nothing left to
/// drop. A recognizer's win takes the pointer from them too: each drops what it armed, the scroll view's pan included, and
/// the release presses nothing.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The pointer's arena and the recognizers' deadlines, on this host's frame clock.</summary>
    private readonly GestureRouter _router = new();

    /// <summary>Each detector position's recognizers, kept by the router and handed what the latest build wrote, with
    /// the box the detector was last drawn in, which its recognizers hear the pointer in.</summary>
    private readonly Dictionary<Element, (IReadOnlyList<GestureRecognizer> Recognizers, Rect Bounds)> _detectors =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// After a frame is realized: every detector it drew keeps its recognizers by its position, each handed what this
    /// build wrote (a place handed a factory of another type gets a new one), and a position that left the tree drops
    /// its recognizers, which let every pointer go.
    /// </summary>
    private void KeepDetectors()
    {
        if (_lastFrame is { PointerTargets: { Count: > 0 } targets })
        {
            foreach (var target in targets)
            {
                if (target is not { Detector: { } detector, Element: { } at }) continue;
                _detectors[at] = (_router.Recognizers(at, detector.Gestures), target.Bounds);
            }
        }
        if (_detectors.Count == 0) return;
        List<Element>? gone = null;
        foreach (var at in _detectors.Keys)
            if (!at.IsActive) (gone ??= []).Add(at);
        if (gone is null) return;
        foreach (var at in gone)
        {
            _detectors.Remove(at);
            _router.Forget(at);
        }
    }

    /// <summary>
    /// The press at <paramref name="point"/> was armed: its arena opens with the recognizers of the detectors under
    /// it and the host's gestures the press armed, the innermost first, and closes. With
    /// <paramref name="recognizersOnly"/> none of the host's gestures joins: a press a canvas took is the canvas's
    /// alone, and a secondary click is none of theirs, so only the recognizers around it compete for it. Answers
    /// whether a recognizer joined.
    /// </summary>
    private bool OpenArena(Point point, PointerKind kind, PointerButtons buttons, KeyModifiers modifiers, double timeMs,
        StylusReading stylus, bool recognizersOnly)
    {
        _press.Gestures.Clear();
        _press.BuiltInWins = false;
        _press.GestureTaken = false;
        if (!recognizersOnly) JoinBuiltIns(kind);
        var detectors = DetectorsAt(point);
        if (detectors.Count == 0 && _press.Gestures.Count == 0) return false;

        var order = new List<(Element? At, IGestureArenaMember Member)>(_press.Gestures.Count + detectors.Count);
        foreach (var gesture in _press.Gestures) order.Add((gesture.At, gesture));
        if (detectors.Count > 0) PlaceDetectors(order, detectors);

        var members = new List<IGestureArenaMember>(order.Count);
        foreach (var (_, member) in order) members.Add(member);
        var down = Heard(PointerPhase.Down, point, Point.Zero, kind, buttons, modifiers, timeMs, stylus);
        _press.RoutedAt = point;
        var entries = _router.Down(down, members, InBoxOf(down));

        var joined = false;
        for (var i = 0; i < members.Count; i++)
        {
            if (members[i] is BuiltInGesture gesture) gesture.Entry = entries[i];
            else if (entries[i] is not null) joined = true;
        }
        // A press on a table's scrollbar is the scroll's from the start.
        if (_press.Table is { Active: true }) AskFor(BuiltInGestureKind.TablePan);
        // And one on a handle of what is selected is the text's (#3432).
        else if (_press.Text is { Taken: true }) AskFor(BuiltInGestureKind.Text);
        // A recognizer's deadline counts from the next frame, which the press asks for.
        if (joined) NeedsRender = true;
        return joined;
    }

    /// <summary>The host's gestures the press armed, in hit order: the innermost first, by containment, and in the
    /// order the press armed them between nodes that do not hold each other. The detectors are then placed among
    /// them (<see cref="PlaceDetectors"/>), which reads this order.</summary>
    private void JoinBuiltIns(PointerKind kind)
    {
        if (_press.Control is not null && _press.ControlAt is { } pressedAt) Join(BuiltInGestureKind.Press, pressedAt, kind);
        else if (_press.Link is { } link) Join(BuiltInGestureKind.Press, link.At, kind);
        if (_press.Drag is { } drag) Join(BuiltInGestureKind.Drag, drag.Element, kind);
        if (_sort is { } sort && ReferenceEquals(sort.Press, _press)) Join(BuiltInGestureKind.Sort, sort.Item, kind);
        else if (_zone is { } zone && ReferenceEquals(zone.Press, _press)) Join(BuiltInGestureKind.Sort, zone.Item, kind);
        if (_press.ContextHold is { } hold) Join(BuiltInGestureKind.ContextHold, hold.Target, kind);
        if (_press.Text is { } text) Join(BuiltInGestureKind.Text, text.Field, kind);
        if (_press.Table is { } table) Join(BuiltInGestureKind.TablePan, table.Element, kind);
        // A pan armed under a table's candidate pan is the table's: it moves by what the table passes on (PassOn).
        else if (_press.Pan is { } pan) Join(BuiltInGestureKind.Pan, pan.Element, kind);
    }

    /// <summary>A gesture of the host's joins before the first one already joined whose node holds its node, which
    /// keeps the list innermost first: one inside it is already before that one.</summary>
    private void Join(BuiltInGestureKind kind, Element at, PointerKind pointer)
    {
        var place = _press.Gestures.Count;
        for (var i = 0; i < _press.Gestures.Count; i++)
        {
            if (_press.Gestures[i].At is not { } other || ReferenceEquals(other, at) || !Encloses(other, at)) continue;
            place = i;
            break;
        }
        _press.Gestures.Insert(place, new BuiltInGesture(kind, at, _press, pointer, Lost));
    }

    /// <summary>
    /// The detectors under <paramref name="point"/> by the listeners' rule, the innermost and topmost first, each with
    /// its paint order in the frame's targets and its recognizers.
    /// </summary>
    private List<(Element At, int Paint, IReadOnlyList<GestureRecognizer> Recognizers)> DetectorsAt(Point point)
    {
        var found = new List<(Element, int, IReadOnlyList<GestureRecognizer>)>();
        if (_detectors.Count == 0 || _lastFrame is not { PointerTargets: { Count: > 0 } targets }) return found;
        foreach (var index in HeardAt(targets, point))
        {
            if (targets[index] is not { Detector: not null, Element: { } at }) continue;
            if (_detectors.TryGetValue(at, out var kept)) found.Add((at, index, kept.Recognizers));
        }
        return found;
    }

    /// <summary>
    /// Places each detector's recognizers among the host's gestures in hit order: before every gesture of a node
    /// around the detector, after every gesture of a node inside it, and between nodes that do not hold each other,
    /// the one painted later first. A node the frame recorded nothing of, painted before its first listener, detector or
    /// control, lies under it.
    /// </summary>
    private void PlaceDetectors(List<(Element? At, IGestureArenaMember Member)> order,
        List<(Element At, int Paint, IReadOnlyList<GestureRecognizer> Recognizers)> detectors)
    {
        var painted = PaintOrder();
        var from = 0;
        foreach (var (at, paint, recognizers) in detectors)
        {
            var place = from;
            while (place < order.Count && !Before(at, paint, order[place].At, painted)) place++;
            foreach (var recognizer in recognizers) order.Insert(place++, (at, recognizer));
            from = place;
        }
    }

    /// <summary>Whether the detector at <paramref name="detector"/> comes before a member of the node at
    /// <paramref name="other"/> in hit order.</summary>
    private static bool Before(Element detector, int paint, Element? other, Dictionary<Element, int> painted)
    {
        if (other is null || ReferenceEquals(other, detector)) return true;
        if (Encloses(other, detector)) return true;
        if (Encloses(detector, other)) return false;
        return !painted.TryGetValue(other, out var otherPaint) || paint > otherPaint;
    }

    /// <summary>Each position's first place in the frame's targets, which is the order they were painted in.</summary>
    private Dictionary<Element, int> PaintOrder()
    {
        var painted = new Dictionary<Element, int>(ReferenceEqualityComparer.Instance);
        if (_lastFrame is not { PointerTargets: { } targets }) return painted;
        for (var i = 0; i < targets.Count; i++)
            if (targets[i].Element is { } at) painted.TryAdd(at, i);
        return painted;
    }

    /// <summary>An event of the pointer as a detector's recognizers hear it: in the box the detector was last drawn
    /// in, wherever the pointer is.</summary>
    private Func<object, PointerEvent> InBoxOf(PointerEvent ev) => position =>
        position is Element at && _detectors.TryGetValue(at, out var kept)
            ? ev with { Position = new Point(ev.Position.X - kept.Bounds.X, ev.Position.Y - kept.Bounds.Y) }
            : ev;

    /// <summary>A move, an up or a cancel of the pointer reaches the recognizers tracking it, before the host's own
    /// gestures hear it: an up then sweeps the arena, and a cancel takes the pointer from every member.</summary>
    private void Route(PointerPhase phase, Point point, Point delta, PointerKind kind, PointerButtons buttons,
        KeyModifiers modifiers, double timeMs, StylusReading stylus)
    {
        var ev = Heard(phase, point, delta, kind, buttons, modifiers, timeMs, stylus);
        _press.RoutedAt = point;
        _press.Cancelling = phase == PointerPhase.Cancel;
        try
        {
            _router.Route(ev, InBoxOf(ev));
        }
        finally
        {
            _press.Cancelling = false;
        }
        // A deadline a recognizer asked for while it heard this event counts from the next frame, which an idle shell
        // gives only when asked: until a tick stamps it, it has no time to be due at.
        if (_router.DeadlineAsked) NeedsRender = true;
    }

    /// <summary>The host's gesture of <paramref name="kind"/> armed: it asks for the pointer, and every other member
    /// loses it, a recognizer that was waiting included.</summary>
    private void AskFor(BuiltInGestureKind kind)
    {
        foreach (var gesture in _press.Gestures)
        {
            if (gesture.Kind != kind || gesture.Lost || gesture.Entry is not { } entry) continue;
            _press.BuiltInWins = true;
            entry.Resolve(GestureDisposition.Accepted);
            return;
        }
    }

    /// <summary>The pointer is about to lift from a field it neither held nor moved the caret of: the text wants nothing more
    /// of it, and leaves the arena to whoever does. The tap on the field is its own whichever of them wins, as the
    /// browser's is.</summary>
    private void LeaveArena()
    {
        if (_press.Text is not { Taken: false }) return;
        foreach (var gesture in _press.Gestures)
            if (gesture is { Kind: BuiltInGestureKind.Text, Won: false, Lost: false }) gesture.Entry?.Resolve(GestureDisposition.Rejected);
    }

    /// <summary>
    /// A host's gesture lost the pointer. To another of the host's gestures it drops nothing more: the one that took the
    /// press ended it (<see cref="TakePress"/>). To a recognizer it drops what it armed, and the release presses nothing.
    /// </summary>
    private void Lost(BuiltInGesture gesture)
    {
        // Its own pointer's, whichever one's event or deadline decided it: a recognizer of two fingers takes both at once.
        using var turn = Follow(gesture.Press);
        if (!_press.Gestures.Contains(gesture) || _press.BuiltInWins || _press.Cancelling) return;
        foreach (var other in _press.Gestures)
            if (other.Won) return;
        if (gesture.Kind == BuiltInGestureKind.Text)
        {
            // It holds no word any more. Lifted where it went down it still taps the field, which is not in the arena.
            _press.Text = null;
            return;
        }
        _press.GestureTaken = true;
        NeedsRender = true;
        switch (gesture.Kind)
        {
            case BuiltInGestureKind.Press:
                _press.Control = null;
                _press.ControlAt = null;
                _press.Link = null;
                HoldControl(null);
                break;
            case BuiltInGestureKind.Drag:
                _press.Drag = null;
                break;
            case BuiltInGestureKind.Sort:
                if (_sort is { Active: false } sort && ReferenceEquals(sort.Press, _press)) _sort = null;
                if (_zone is { Active: false } zone && ReferenceEquals(zone.Press, _press)) _zone = null;
                break;
            case BuiltInGestureKind.ContextHold:
                _press.ContextHold = null;
                break;
            case BuiltInGestureKind.TablePan:
                if (_press.Table is { Active: false } table)
                {
                    _press.Table = null;
                    table.Viewport.Scroll.Pointer(PointerPhase.Cancel, Point.Zero, gesture.Pointer, _lastTimeMs);
                }
                break;
            case BuiltInGestureKind.Pan:
                _press.Pan = null;
                _press.PanBeside = null;
                break;
        }
    }

    /// <summary>Before a frame: the recognizers' deadlines due by <paramref name="timeMs"/> pass, on the frame
    /// clock, and one asked for since the last frame starts counting from this one.</summary>
    private void TickGestures(double timeMs) => _router.Tick(timeMs);

    /// <summary>When the next recognizer's deadline is due, for a frame then even if nothing else asks for one.</summary>
    private double? GestureDueMs() => _router.NextDeadlineMs;

    /// <summary>
    /// A shell's secondary click, or a Control-click a target answered: a pointer that goes down and up at once, which
    /// the recognizers of the detectors under it are offered as every pointer is, each by its own
    /// <see cref="GestureRecognizer.IsPointerAllowed"/>. None of the host's gestures takes such a click.
    /// </summary>
    private void OfferClick(Point point, PointerKind kind, PointerButtons buttons, KeyModifiers modifiers, double timeMs)
    {
        OpenArena(point, kind, buttons, modifiers, timeMs, default, recognizersOnly: true);
        Route(PointerPhase.Up, point, Point.Zero, kind, PointerButtons.None, modifiers, timeMs, default);
    }
}
