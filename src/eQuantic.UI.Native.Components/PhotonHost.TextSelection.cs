using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a finger does to the text of a field (#3432). A mouse selects as it is dragged, and a finger that is dragged scrolls,
/// so it selects by waiting: held still it takes the word under it, two quick touches take one too, and what it took has a
/// handle at each end to move it by. The field is drawn by Photon, so nothing of the platform's is there to do it.
/// <para>
/// What a finger left selected is remembered (<see cref="LeaveByFinger"/>), and the handles and the menu
/// (<see cref="TextMenu"/>) are there while the text and the selection are still those. A key, a letter, the app's own value or
/// another field makes them others, so nothing has to put the handles away.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The least a finger can be asked to land on, dp: what Apple's guidelines and Flutter's handles have, however
    /// small what is drawn.</summary>
    private const float FingerRoom = 44;

    /// <summary>Half the ball at the end of a handle on a phone of Apple's.</summary>
    private const float BallRadius = 6;

    /// <summary>The side of the drop that hangs under a line everywhere else, whose three round corners have half of it.</summary>
    private const float DropSide = 22;

    /// <summary>How fast text scrolls to a finger past its edge, dp for each millisecond, at its fastest: about twelve lines a
    /// second, which a person can still stop at the word they want.</summary>
    private const float EdgeSpeed = 0.25f;

    /// <summary>How far past the edge that is reached.</summary>
    private const float EdgeReach = 48;

    /// <summary>The text and the selection as a finger left them, and in which field.</summary>
    private (Element Field, string Text, int Start, int End)? _byFinger;

    /// <summary>The first of what may be two quick touches on a field: where it was in the window and in the field, and where the
    /// field stood.</summary>
    private (Element Field, Point Window, Point Within, Point Corner)? _tapped;

    /// <summary>The place of the last touch among those its platform counts together, and of the last of them that was no tap.</summary>
    private int _counted, _noTap;

    /// <summary>Whether text is scrolling to a finger past its edge, which wants the next frame.</summary>
    private bool _textScrolls;

    /// <summary>Whether what is selected now is what a finger left.</summary>
    private bool ByFinger => _byFinger is { } left && ReferenceEquals(left.Field, _textAt)
        && Selection == (left.Start, left.End) && EditedValue == left.Text;

    /// <summary>What is selected now is a finger's.</summary>
    private void LeaveByFinger() =>
        _byFinger = _textAt is { } at && EditedValue is { } text ? (at, text, Selection.Start, Selection.End) : null;

    /// <summary>Whether a finger is selecting now. A phone's keyboard that is not open yet waits until it lifts: it would lift
    /// the screen, and the text with it, from under the finger (<see cref="TextInputSession.Poll"/>).</summary>
    internal bool FingerSelects
    {
        get
        {
            foreach (var press in _presses)
                if (press.Text is { Taken: true }) return true;
            return false;
        }
    }

    /// <summary>The field drawn at <paramref name="at"/>, an index into the last frame's text regions, or -1 when none is there
    /// or it is clipped away.</summary>
    private int FieldAt(Element? at)
    {
        if (at is null || _lastFrame is not { TextRegions: var fields }) return -1;
        for (var i = 0; i < fields.Count; i++)
            if (ReferenceEquals(fields[i].Element, at)) return i;
        return -1;
    }

    /// <summary>The size of the <paramref name="i"/>th field in its own space: under a transform, the box on screen is
    /// another.</summary>
    private Size RoomOf(int i)
    {
        var fields = _lastFrame!.TextRegions;
        return (TransformedAt(fields, i)?.Local ?? fields[i].Bounds).Size;
    }

    // ---- The touches that count as quick ones ---------------------------------------------------

    /// <summary>
    /// How many quick taps the touch that lands makes, itself included. A platform counts the touches close to each other in time
    /// and in place (<paramref name="clickCount"/>), and one that scrolled, held or was taken away was no tap: those up to it do
    /// not count, for a field and for a code editor alike.
    /// </summary>
    private int TapsOf(int clickCount)
    {
        // Another count began.
        if (clickCount <= _noTap) _noTap = 0;
        _counted = clickCount;
        return clickCount - _noTap;
    }

    /// <summary>A finger past the slop is no tap.</summary>
    private void Slid(Point point, PointerKind kind)
    {
        if (kind == PointerKind.Touch && _press.Held && PastSlop(_press.LandedAt, InWindow(point))) CountsNoTap();
    }

    private void CountsNoTap() => _noTap = _counted;

    // ---- The press ------------------------------------------------------------------------------

    /// <summary>
    /// A finger went down on the <paramref name="i"/>th field: a tap when it lifts, which puts the caret there, and until then
    /// it may be there to scroll. Held still it takes a word, and from the caret it may move the caret.
    /// </summary>
    private void PressText(int i, int clickCount, Point point)
    {
        var fields = _lastFrame!.TextRegions;
        var field = fields[i];
        var within = ToLocal(fields, i, field.Bounds, point);
        // One that quickly follows a touch beside this field is the first on it.
        if (!ReferenceEquals(_tapped?.Field, field.Element)) clickCount = 1;
        _press.Taps = (field.Element, clickCount, InWindow(point), within);
        if (clickCount == 1) TouchedFirst(i, point);
        var caret = CaretUnder(i, point);
        _press.Text = new TextTouch(field.Element, caret is null ? TextPart.Words : TextPart.Caret, InWindow(point))
        {
            Reach = caret is { } line ? line.Center - point : Point.Zero,
        };
        // The hold counts from the next frame.
        NeedsRender = true;
    }

    /// <summary>The first of what may be two quick touches is on the <paramref name="i"/>th field.</summary>
    private void TouchedFirst(int i, Point point)
    {
        var fields = _lastFrame!.TextRegions;
        _tapped = (fields[i].Element, InWindow(point), ToLocal(fields, i, fields[i].Bounds, point), CornerOf(i));
    }

    /// <summary>The caret of the <paramref name="i"/>th field, on screen, when nothing is selected and a finger at
    /// <paramref name="point"/> is on it.</summary>
    private Rect? CaretUnder(int i, Point point)
    {
        var fields = _lastFrame!.TextRegions;
        if (HasSelection || !ReferenceEquals(fields[i].Element, _textAt)) return null;
        return Seen(i, PlaceIn(i, TextOf(fields[i]), CaretIndex, _caretUpstream)) is { } line && Fingertip(line).Contains(point)
            ? line : null;
    }

    /// <summary>The box a finger has to land in to be on <paramref name="drawn"/>.</summary>
    private static Rect Fingertip(Rect drawn)
    {
        var width = MathF.Max(drawn.Width, FingerRoom);
        var height = MathF.Max(drawn.Height, FingerRoom);
        return new Rect(drawn.Center.X - width / 2, drawn.Center.Y - height / 2, width, height);
    }

    /// <summary>A press goes to what a finger selected before anything under it is asked. A mouse or a pen that comes down
    /// anywhere puts the handles away: it selects by dragging.</summary>
    private bool PressSelected(Point point, PointerKind kind, int clickCount)
    {
        _press.MenuStood = TextMenu is not null;
        NeedsRender |= _menuOpen;
        if (kind != PointerKind.Touch)
        {
            NeedsRender |= _byFinger is not null;
            _byFinger = null;
            return false;
        }
        // A second touch on the field is the field's, and one beside it may be on a handle that hangs there.
        if (clickCount > 1 && _tapped is { } first)
            return TouchAgain(point, clickCount) || !IsOn(first.Field, point) && GripText(point);
        _tapped = null;
        return GripText(point);
    }

    /// <summary>
    /// A finger went down on a handle: it moves that end of the selection, or the caret, from the start, and nothing under it
    /// is pressed. The handle whose drawing is nearest has it where two are in reach, and past the drawing itself a control
    /// or another field next to it goes first.
    /// </summary>
    private bool GripText(Point point)
    {
        TextHandle? nearest = null;
        var least = float.MaxValue;
        foreach (var handle in Handles())
        {
            if (!Fingertip(handle.Drawn).Contains(point)) continue;
            var away = handle.Drawn.Center - point;
            var distance = away.X * away.X + away.Y * away.Y;
            if (distance >= least) continue;
            (nearest, least) = (handle, distance);
        }
        if (nearest is not { } held) return false;
        if (!held.Drawn.Inflate(4).Contains(point) && TargetAt(point) is var beside && (beside is { Swallowed: true } or { Pressable: >= 0 }
            || beside.Taker is { } taker && !ReferenceEquals(taker.At, _textAt))) return false;
        // The drop under a caret may be over the word that is touched twice.
        if (FieldAt(_textAt) is >= 0 and var i) TouchedFirst(i, point);
        // Another finger that was moving an end lets go of it.
        TakeCaret();
        _press.Text = new TextTouch(_textAt!, held.Part, InWindow(point)) { Taken = true, Reach = held.Line.Center - point };
        NeedsRender = true;
        return true;
    }

    /// <summary>
    /// The second of two quick touches on a field that moved between them: the first one opened the keyboard, which lifts the
    /// screen or scrolls the field above it, and the second lands on whatever stands under the finger by then. It is the
    /// first one's field's, where it would have been.
    /// </summary>
    private bool TouchAgain(Point point, int clickCount)
    {
        if (_tapped is not { } first || FieldAt(first.Field) is not (>= 0 and var i) || CornerOf(i) == first.Corner) return false;
        _press.Taps = (first.Field, clickCount, InWindow(point), first.Within + (InWindow(point) - first.Window));
        return true;
    }

    /// <summary>Whether <paramref name="point"/> is on what is seen of the field at <paramref name="at"/>.</summary>
    private bool IsOn(Element at, Point point) => FieldAt(at) is >= 0 and var i && _lastFrame!.TextRegions is var fields
        && Covers(fields, i, fields[i].Visible ?? fields[i].Bounds, point);

    /// <summary>A point of the frame where the window shows it, which <see cref="_lift"/> parts: a finger is there, whatever a
    /// keyboard that rises under it does to the page.</summary>
    private Point InWindow(Point point) => new(point.X, point.Y - _lift);

    /// <summary>A point of the window in the frame: <see cref="InWindow"/> the other way.</summary>
    private Point InFrame(Point point) => new(point.X, point.Y + _lift);

    /// <summary>Where the window shows the corner of the <paramref name="i"/>th field.</summary>
    private Point CornerOf(int i)
    {
        var bounds = _lastFrame!.TextRegions[i].Bounds;
        return InWindow(new Point(bounds.X, bounds.Y));
    }

    // ---- The move -------------------------------------------------------------------------------

    /// <summary>
    /// The finger moved: past the slop it holds no word any more and is there to scroll, unless it landed on the caret, which
    /// it moves. One that selects moves what it has. Answers whether the move was the text's.
    /// </summary>
    private bool MoveText(Point point, PointerKind kind)
    {
        if (_press.Text is not { } touch) return false;
        if (!touch.Moved && !PastSlop(touch.At, point)) return touch.Taken;
        if (!touch.Taken)
        {
            // Down from the caret of a field of one line there is nothing to move it to: that finger scrolls the page.
            var away = point - touch.At;
            var several = FieldAt(touch.Field) is >= 0 and var i && FieldLines.Takes(_lastFrame!.TextRegions[i].Entry);
            if (touch.Part != TextPart.Caret || !several && MathF.Abs(away.Y) > MathF.Abs(away.X))
            {
                _press.Text = null;
                return false;
            }
            touch.Taken = true;
            TakePress(BuiltInGestureKind.Text, kind);
        }
        (touch.Moved, touch.Last) = (true, point);
        MoveEnd(touch);
        return true;
    }

    /// <summary>Takes what <paramref name="touch"/> moves to the character under the finger, or to the nearest one the field
    /// shows. An end stops one character before the other.</summary>
    private void MoveEnd(TextTouch touch)
    {
        if (!ReferenceEquals(touch.Field, _textAt) || FieldAt(touch.Field) is not (>= 0 and var i)) return;
        var fields = _lastFrame!.TextRegions;
        var room = RoomOf(i);
        var right = FieldLines.Takes(fields[i].Entry) ? room.Width : room.Width - EmitVisitor.CaretFollowMargin;
        var at = ToLocal(fields, i, fields[i].Bounds, InFrame(touch.Last) + touch.Reach);
        var (index, upstream) = IndexAt(fields[i],
            new Point(Math.Clamp(at.X, 0, MathF.Max(0, right)), Math.Clamp(at.Y, 0, MathF.Max(0, room.Height - 1))));
        var text = TextOf(fields[i]);
        var (start, end) = Selection;
        int? stays = null;
        switch (touch.Part)
        {
            case TextPart.Start when end > start:
                (stays, index, upstream) = (end, Math.Min(index, TextElements.At(text, end - 1).Start), false);
                break;
            case TextPart.End when end > start:
                (stays, index) = (start, Math.Max(index, TextElements.At(text, start).End));
                break;
            case TextPart.Words:
                // The dots of a field that hides what it holds say nothing of where its words end.
                if (fields[i].Entry.Obscure) return;
                var word = WordAt(text, index);
                var back = word.Start < touch.Word.Start;
                (stays, index) = back ? (touch.Word.End, word.Start) : (touch.Word.Start, Math.Max(word.End, touch.Word.End));
                upstream = !back && upstream;
                break;
        }
        if (index == Caret && stays == _anchor && upstream == _caretUpstream) return;
        Caret = index;
        _anchor = stays;
        _caretUpstream = upstream;
        LeaveByFinger();
        NeedsRender = true;
    }

    // ---- The clock ------------------------------------------------------------------------------

    /// <summary>
    /// Before a frame: a finger that stayed still for <see cref="ContextTarget.HoldMs"/> since the first frame that saw it takes
    /// the word under it, and one past the edge of the text it selects in scrolls it.
    /// </summary>
    private void TickText(double timeMs)
    {
        _textScrolls = false;
        for (var i = _presses.Count - 1; i >= 0; i--)
        {
            // What an app does when its field takes the caret may end a press, its own or another's.
            if (i >= _presses.Count || _presses[i].Text is not { } touch) continue;
            using var turn = Follow(_presses[i]);
            if (touch.Taken) ScrollToFinger(touch, timeMs - _lastTimeMs);
            else if (touch.PressedAtMs is not { } pressedAt) touch.PressedAtMs = timeMs;
            else if (timeMs - pressedAt >= ContextTarget.HoldMs) HoldText(touch);
        }
    }

    /// <summary>When the next finger has been still for long enough, for a frame then even if nothing else asks for one.</summary>
    private double? TextDueMs()
    {
        double? due = null;
        foreach (var press in _presses)
            if (press.Text is { Taken: false, PressedAtMs: { } at } && (due is null || at + ContextTarget.HoldMs < due))
                due = at + ContextTarget.HoldMs;
        return due;
    }

    /// <summary>The finger stayed still: the field is edited, with the word under it selected, and the press is the text's from
    /// here on. A field that hides what it holds is taken whole.</summary>
    private void HoldText(TextTouch touch)
    {
        if (FieldAt(touch.Field) is not (>= 0 and var i))
        {
            _press.Text = null;
            return;
        }
        var fields = _lastFrame!.TextRegions;
        var field = fields[i];
        var at = ToLocal(fields, i, field.Bounds, InFrame(touch.At));
        (touch.Taken, touch.Part, touch.Reach) = (true, TextPart.Words, Point.Zero);
        TakePress(BuiltInGestureKind.Text, PointerKind.Touch);
        CountsNoTap();
        BeginEditing(field, at, clickCount: 1);
        TakeWord(field);
        touch.Word = Selection;
        EndTextMenu();
        LeaveByFinger();
    }

    /// <summary>
    /// A finger past the edge of a field of several lines, or of a line longer than its field, scrolls it that way, faster the
    /// further it is, and what it moves goes on to what came in.
    /// </summary>
    private void ScrollToFinger(TextTouch touch, double elapsedMs)
    {
        if (!ReferenceEquals(touch.Field, _textAt) || FieldAt(touch.Field) is not (>= 0 and var i)) return;
        var fields = _lastFrame!.TextRegions;
        var room = RoomOf(i);
        var at = ToLocal(fields, i, fields[i].Bounds, InFrame(touch.Last) + touch.Reach);
        var text = TextOf(fields[i]);
        var lines = FieldLines.Takes(fields[i].Entry) ? FieldLines.Drawn(touch.Field, text) : null;
        var past = lines is null ? Past(at.X, room.Width) : Past(at.Y, room.Height);
        // Nothing more that way: the text ends where it is.
        if (past == 0 || (past < 0 ? CaretIndex == 0 : CaretIndex == text.Length)) return;
        var step = Math.Clamp(past / EdgeReach, -1, 1) * EdgeSpeed * (float)Math.Clamp(elapsedMs, 1, 64);
        if (lines is null) FieldText.Slide(touch.Field, MathF.Max(0, FieldText.SlidOf(touch.Field) + step));
        else _scrolls.ScrollTo(touch.Field, ScrollOffsetOf(touch.Field) + step, MathF.Max(0, lines.Height - room.Height));
        _textScrolls = true;
        MoveEnd(touch);

        static float Past(float at, float end) => at < 0 ? at : at > end ? at - end : 0;
    }

    // ---- The lift -------------------------------------------------------------------------------

    /// <summary>The finger lifted: what it selected has its menu. One that landed on a handle and moved nothing opens the menu, or
    /// puts it away. Answers false for a finger that selected nothing, whose press is a tap or nobody's.</summary>
    private bool ReleaseText()
    {
        if (_press.Text is not { } touch) return false;
        _press.Text = null;
        if (!touch.Taken) return false;
        if (touch.Part == TextPart.Words || touch.Moved) OpenTextMenu();
        else ToggleTextMenu();
        NeedsRender = true;
        return true;
    }

    /// <summary>The finger lifted from the field it went down on, never having gone past the slop, nor lifting beyond it with
    /// no move told: it was a tap on it.</summary>
    private bool TapField(Point point)
    {
        if (_press.Taps is not { } tap || PastSlop(tap.At, InWindow(point)) || FieldAt(tap.Field) is not (>= 0 and var i)) return false;
        TapText(i, tap.Within, tap.Clicks);
        return true;
    }

    /// <summary>
    /// A finger tapped a field. Once, the caret goes there, or the menu opens where it already was. Twice takes the word and
    /// three times the whole text, with the menu.
    /// </summary>
    private void TapText(int i, Point at, int clicks)
    {
        var field = _lastFrame!.TextRegions[i];
        if (clicks > 1)
        {
            BeginEditing(field, at, clicks);
            LeaveByFinger();
            OpenTextMenu();
            return;
        }
        if (ReferenceEquals(field.Element, _textAt))
        {
            var (index, upstream) = IndexAt(field, at);
            var (start, end) = Selection;
            // The caret is where the finger is, on the line it is on, and on a phone of Apple's a selection under it stays.
            if (start == end ? index == start && upstream == _caretUpstream : KeyboardConvention == KeyboardConvention.Apple && index >= start && index <= end)
            {
                LeaveByFinger();
                ToggleTextMenu();
                NeedsRender = true;
                return;
            }
        }
        BeginEditing(field, at, clicks);
        EndTextMenu();
        LeaveByFinger();
    }

    // ---- The words ------------------------------------------------------------------------------

    /// <summary>Selects the word the caret is in, or leaves the caret where it is when it is in none. A field that hides what
    /// it holds is selected whole: its words would tell how long each of them is.</summary>
    private void TakeWord(TextRegion field)
    {
        var text = TextOf(field);
        if (field.Entry.Obscure)
        {
            SelectAllText();
            return;
        }
        var (start, end) = WordAt(text, CaretIndex);
        if (end == start) return;
        Caret = end;
        _anchor = start;
    }

    /// <summary>
    /// The word at the boundary <paramref name="index"/> of <paramref name="text"/>: the one that goes on after it, the one
    /// that ends there, or what stands there that is neither a letter nor a space, one by itself and an emoji whole. Between
    /// spaces there is none, and both ends are <paramref name="index"/>.
    /// </summary>
    private static (int Start, int End) WordAt(string text, int index)
    {
        var at = index;
        if (at > 0 && (at == text.Length || !IsWord(text[at]) && !char.IsWhiteSpace(text[at - 1]))) at = TextElements.At(text, at - 1).Start;
        if (at == text.Length || char.IsWhiteSpace(text[at])) return (index, index);
        if (!IsWord(text[at])) return TextElements.At(text, at);
        var (start, end) = (at, at + 1);
        while (start > 0 && IsWord(text[start - 1])) start--;
        while (end < text.Length && IsWord(text[end])) end++;
        // Some emoji end in the mark a letter may have too, and a digit starts one: neither end falls inside a character.
        var first = TextElements.At(text, start);
        if (first.Start < start) start = first.End;
        return (start, TextElements.At(text, end - 1).End);
    }

    // ---- The handles ----------------------------------------------------------------------------

    /// <summary>
    /// Where the caret at <paramref name="index"/> stands in the <paramref name="i"/>th field, in the field's own space and
    /// wherever that is: past its edges, for a place that is scrolled away. After spaces that hang past the edge of a wrapped line
    /// it stands at that edge, where the caret is drawn.
    /// </summary>
    private Rect PlaceIn(int i, string text, int index, bool upstream)
    {
        var field = _lastFrame!.TextRegions[i];
        if (FieldLines.Takes(field.Entry) && FieldLines.Drawn(field.Element, text) is { } lines)
        {
            var line = lines.LineAt(index, upstream);
            return new Rect(Math.Clamp(lines.Across(line, index), 0, MathF.Max(0, RoomOf(i).Width - EntryPaint.CaretWidth)),
                line * lines.LineHeight - ScrollOffsetOf(field.Element), EntryPaint.CaretWidth, lines.LineHeight);
        }
        var style = TypeOf(field);
        return new Rect(AdvanceOf(Shown(field.Entry, text)[..index], style) - FieldText.SlidOf(field.Element), 0,
            EntryPaint.CaretWidth, style.LineHeight);
    }

    /// <summary>The handles there are now: one at each end of what a finger selected, or under the caret it put where the
    /// platform draws one there. None that is scrolled away, clipped or under a panel.</summary>
    private List<TextHandle> Handles()
    {
        var handles = new List<TextHandle>();
        if (!ByFinger || FieldAt(_textAt) is not (>= 0 and var i)) return handles;
        var text = TextOf(_lastFrame!.TextRegions[i]);
        var (start, end) = Selection;
        if (end > start)
        {
            // Where a wrap parts two lines, the end of what is selected is on the one it ends.
            Add(TextPart.Start, PlaceIn(i, text, start, false));
            Add(TextPart.End, PlaceIn(i, text, end, true));
        }
        else if (text.Length > 0 && KeyboardConvention != KeyboardConvention.Apple)
        {
            Add(TextPart.Caret, PlaceIn(i, text, start, _caretUpstream));
        }
        return handles;

        void Add(TextPart part, Rect place)
        {
            if (Seen(i, place) is { } line) handles.Add(new TextHandle(part, line, DrawnAt(part, line)));
        }
    }

    /// <summary>A place of the <paramref name="i"/>th field on screen, or null when it is not seen there.</summary>
    private Rect? Seen(int i, Rect place)
    {
        var fields = _lastFrame!.TextRegions;
        var room = RoomOf(i);
        var middle = place.Center;
        if (middle.Y < 0 || middle.Y > room.Height || place.X < -1 || place.X > room.Width + 1) return null;
        var line = ToScreen(fields, i, fields[i].Bounds, place);
        return (fields[i].Visible ?? fields[i].Bounds).Inflate(EntryPaint.CaretWidth).Contains(line.Center)
            && !UnderAPanel(fields, i, line.Center) ? line : null;
    }

    /// <summary>The box a handle is drawn in at <paramref name="line"/>. On a phone of Apple's it is a bar over the line with a
    /// ball, above it at the start and under it at the end. Everywhere else it is a drop that hangs under the line and points at it.</summary>
    private Rect DrawnAt(TextPart part, Rect line)
    {
        var x = line.Center.X;
        if (KeyboardConvention == KeyboardConvention.Apple)
            return part == TextPart.Start
                ? Rect.FromLTRB(x - BallRadius, line.Top - 2 * BallRadius + 1, x + BallRadius, line.Bottom)
                : Rect.FromLTRB(x - BallRadius, line.Top, x + BallRadius, line.Bottom + 2 * BallRadius - 1);
        return part switch
        {
            TextPart.Start => new Rect(x - DropSide, line.Bottom, DropSide, DropSide),
            TextPart.End => new Rect(x, line.Bottom, DropSide, DropSide),
            // Turned on its corner: the round part is half its side from the middle, whichever way it is turned.
            _ => new Rect(x - DropSide / 2, line.Bottom, DropSide, DropSide / 2 * (1 + MathF.Sqrt(2))),
        };
    }

    /// <summary>The handles, over everything the frame drew.</summary>
    private void PaintHandles(DisplayListBuilder builder)
    {
        var handles = Handles();
        if (handles.Count == 0) return;
        var theme = _textAt!.ThemeAbove() ?? _theme;
        var ink = Paint.Solid(theme.FocusRing.Resolve(_settings.Mode, _settings.Contrast));
        foreach (var (part, line, drawn) in handles)
        {
            if (KeyboardConvention == KeyboardConvention.Apple)
            {
                builder.FillRRect(new RRect(line, new CornerRadii(EntryPaint.CaretWidth / 2)), ink);
                var ball = part == TextPart.Start ? drawn.Top : drawn.Bottom - 2 * BallRadius;
                builder.FillRRect(new RRect(new Rect(drawn.X, ball, 2 * BallRadius, 2 * BallRadius), new CornerRadii(BallRadius)), ink);
                continue;
            }
            // The corner that points at the place in the text is the one that is not round.
            const float round = DropSide / 2;
            var pointed = part == TextPart.Start ? new CornerRadii(round, 0, round, round) : new CornerRadii(0, round, round, round);
            if (part != TextPart.Caret)
            {
                builder.FillRRect(new RRect(drawn, pointed), ink);
                continue;
            }
            var tip = new Point(drawn.Center.X, drawn.Top);
            builder.PushTransform(Matrix2D.Translation(tip.X, tip.Y));
            builder.PushTransform(Matrix2D.Rotation(MathF.PI / 4));
            builder.FillRRect(new RRect(new Rect(0, 0, DropSide, DropSide), pointed), ink);
            builder.Pop();
            builder.Pop();
        }
    }
}
