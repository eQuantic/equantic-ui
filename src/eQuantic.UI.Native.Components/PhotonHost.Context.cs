using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The Photon half of <see cref="ContextTarget"/> (#1531): a person asks for the menu of something by a secondary
/// click, which a shell hands over through <see cref="ContextRequest"/>; by a finger held still for
/// <see cref="ContextTarget.HoldMs"/>, which the host counts itself, so every touch shell has the long press; or by
/// the menu key or Shift+F10 with the focus inside the target. The innermost target under the pointer or around the
/// focus answers alone, as the browser's <c>dom/context-request.ts</c> answers it.
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>
    /// A shell's secondary click at (<paramref name="x"/>, <paramref name="y"/>): the right button, a Control-click on
    /// a Mac, a pointer's secondary click on a tablet. The innermost <see cref="ContextTarget"/> under the point hears
    /// the request, at the point in its own box. Answers whether one did, so a shell that answers nothing can let
    /// the platform's own menu open. <paramref name="buttons"/> and <paramref name="modifiers"/> are what the shell
    /// saw, which the listeners under the point hear (#1562): a Control-click is the primary button with Control held.
    /// <paramref name="timeMs"/> is when the shell saw the click, in milliseconds on its monotonic clock (#1563);
    /// without it, the host's own clock.
    /// </summary>
    public bool ContextRequest(float x, float y, PointerKind kind = PointerKind.Mouse,
        PointerButtons buttons = PointerButtons.Secondary, KeyModifiers modifiers = KeyModifiers.None,
        double? timeMs = null, int pointer = TheMouse)
    {
        using var turn = Follow(pointer);
        y += _lift;
        _press.ContextHold = null;
        var point = new Point(x, y);
        // A press already held keeps its own arena: this click is a second button of the same pointer.
        var pressHeld = _press.Held;
        var answered = RequestAt(point);
        // The listeners under the click hear it as the button the shell saw, its down and its up at once (#1562). A
        // Control-click nothing answered presses as it always did, and the listeners hear that press instead. A click
        // while a press is followed is a second button on the same pointer, which a browser reports as no new down:
        // the press stays followed.
        if (kind != PointerKind.Touch && _press.Listening is null && (buttons != PointerButtons.Primary || answered))
        {
            var time = PointerTime(timeMs);
            // A shell asks for it once the click is over, with nothing pressed any more: no reading of a pen (#1669).
            HearDown(point, kind, buttons, modifiers, time, default);
            // One click: the up holds the keys its down held, at the time its down was seen.
            HearUp(point, modifiers, time, default);
            // The recognizers under it are offered the click as every pointer, each by what it allows (#1563).
            if (!pressHeld) OfferClick(point, kind, buttons, modifiers, time);
        }
        // An answered Control-click keeps its button down for the menu, and the shell ends it with PointerCancel rather
        // than a press's up: until then the pointer is held, and its moves hover nothing.
        if (answered && buttons == PointerButtons.Primary) _press.Held = true;
        return answered;
    }

    /// <summary>The request of the innermost enabled target under <paramref name="point"/>, at the point in its box.
    /// A disabled target answers nothing, and no target around it answers in its place.</summary>
    private bool RequestAt(Point point)
    {
        // A field inside a target keeps its own menu: its copy and paste are the field's.
        if (_lastFrame is not { ContextRegions: { Count: > 0 } regions } || OverTextField(point)) return false;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (!Covers(regions, i, regions[i].Visible, point)) continue;
            var target = regions[i].Node;
            if (!target.Enabled) return false;
            var turned = TransformedAt(regions, i);
            var at = turned is { } drawn
                ? drawn.Inverse.Transform(point) - new Point(drawn.Local.X, drawn.Local.Y)
                : point - new Point(regions[i].Bounds.X, regions[i].Bounds.Y);
            target.OnRequested(new ContextRequest(at));
            NeedsRender = true;
            return true;
        }
        return false;
    }

    /// <summary>The menu key, or Shift+F10: the request of the innermost enabled target around the focus, with no
    /// point. Answers whether one did.</summary>
    private bool RequestByKeyboard(string key, KeyModifiers modifiers)
    {
        if (!(key == "ContextMenu" && modifiers == KeyModifiers.None) && !(key == "F10" && modifiers == KeyModifiers.Shift))
            return false;
        // A field being edited keeps its own menu, as it keeps the pointer's.
        if (_textAt is not null || _focusedAt is not { } stop
            || _lastFrame is not { ContextRegions: { Count: > 0 } regions })
            return false;
        // A composite keeps the focus on its one stop and names where the keyboard is by its active cell: the
        // target around THAT item answers (#1532), as the web's follows aria-activedescendant.
        var focused = ActiveItemOf(stop) ?? stop;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            var at = regions[i].Element;
            if (!ReferenceEquals(at, focused) && !IsUnder(focused, at)) continue;
            if (!regions[i].Node.Enabled) return false;
            regions[i].Node.OnRequested(new ContextRequest(null));
            NeedsRender = true;
            return true;
        }
        return false;
    }

    /// <summary>
    /// The position of the item a focused composite names as active (<see cref="Navigable.ActiveCell"/>): its
    /// row's, then the row's cell of that index among the composite's kind of item (a tree's items, a grid's
    /// cells), counted in tree order as the web numbers them: the cells of a grid or a tree that stands inside a
    /// cell are that one's own (#2706). Null when the focus is not on a composite, or it names no cell, or the
    /// cell is not there.
    /// </summary>
    private Element? ActiveItemOf(Element focused)
    {
        if (focused.Configuration is not Navigable { ActiveCell: { } cell } grid) return null;
        if (focused.ChildAt(cell.Row) is not { } row) return null;
        var role = grid.Role == NavigableRole.Tree ? PressableRole.TreeItem : PressableRole.GridCell;
        var seen = 0;
        Element? found = null;
        void Walk(Element at)
        {
            if (found is not null) return;
            if (at.Configuration is Pressable pressable && pressable.Role == role && seen++ == cell.Item)
            {
                found = at;
                return;
            }
            if (at.Configuration is Navigable or TableViewport { Role: TableRole.Grid }) return;
            at.VisitChildren(Walk);
        }
        Walk(row);
        return found ?? row;
    }

    /// <summary>Whether a point lands on a text field, whose own menu a request there leaves alone.</summary>
    private bool OverTextField(Point point)
    {
        if (_lastFrame is not { } frame) return false;
        var fields = frame.TextRegions;
        for (var i = 0; i < fields.Count; i++)
        {
            if (Covers(fields, i, fields[i].Bounds, point)) return true;
        }
        return false;
    }

    /// <summary>A finger or a pen pressing a target: a candidate long press, timed from the frame it asks for.</summary>
    private void PressContext(Point point, PointerKind kind)
    {
        _press.ContextHold = null;
        if (kind == PointerKind.Mouse || _lastFrame is not { ContextRegions: { Count: > 0 } regions }
            || OverTextField(point)) return;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (!Covers(regions, i, regions[i].Visible, point)) continue;
            if (!regions[i].Node.Enabled) return;
            _press.ContextHold = (point, null, regions[i].Element, kind);
            NeedsRender = true;
            return;
        }
    }

    /// <summary>A finger that travels past the slop is scrolling or dragging, and its hold asks for nothing.</summary>
    private void MoveContext(Point point)
    {
        if (_press.ContextHold is { } hold && PastSlop(hold.At, point)) _press.ContextHold = null;
    }

    /// <summary>Whether a pointer that went down at <paramref name="from"/> has gone too far by <paramref name="to"/>, in any
    /// direction, for its press to still be a tap or a hold.</summary>
    private static bool PastSlop(Point from, Point to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        return dx * dx + dy * dy > Touch.PressCancelSlop * Touch.PressCancelSlop;
    }

    /// <summary>
    /// Before a frame: a hold is stamped with the first frame's time, and once it lasted
    /// <see cref="ContextTarget.HoldMs"/> it is a long press. The target under it hears the request, and the press it
    /// began presses nothing on release: the menu was the answer.
    /// </summary>
    private void TickContext(double timeMs)
    {
        // The app's answer to a request may end a press, its own or another's.
        foreach (var press in _presses.ToArray())
        {
            if (press.ContextHold is not { } hold) continue;
            using var turn = Follow(press);
            TickHold(hold, timeMs);
        }
    }

    private void TickHold((Point At, double? PressedAtMs, Element Target, PointerKind Kind) hold, double timeMs)
    {
        // A hold that lifted a sortable item is the lift's (250 ms, before this one's 500): it asks for nothing.
        if (_sort is { Active: true } sort && ReferenceEquals(sort.Press, _press)
            || _zone is { Active: true } zone && ReferenceEquals(zone.Press, _press))
        {
            _press.ContextHold = null;
            return;
        }
        if (hold.PressedAtMs is not { } pressedAt)
        {
            _press.ContextHold = hold with { PressedAtMs = timeMs };
            return;
        }
        if (timeMs - pressedAt < ContextTarget.HoldMs) return;
        _press.ContextHold = null;
        if (!RequestAt(hold.At)) return;
        _press.Swallowed = true;
        // The menu was asked for: the hold takes the pointer, from a recognizer waiting under it too (#1563), and from all
        // the press armed beside it but a sheet's tap, which selects the cell the menu was asked of (EndArmedPress).
        TakePress(BuiltInGestureKind.ContextHold, hold.Kind);
    }

    /// <summary>When a finger's hold is due, for a frame then even if nothing else asks for one.</summary>
    private double? ContextDueMs()
    {
        double? due = null;
        foreach (var press in _presses)
        {
            if (press.ContextHold is not { PressedAtMs: { } pressedAt }) continue;
            var at = pressedAt + ContextTarget.HoldMs;
            if (due is null || at < due) due = at;
        }
        return due;
    }
}
