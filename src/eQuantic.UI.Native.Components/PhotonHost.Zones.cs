using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The Photon half of <see cref="DropZone"/> and <see cref="DragItem"/> (#2117): an item carried over the zones of its
/// group and dropped wherever in one the person lets go, by a pointer and by the keyboard, as the browser's
/// <c>dom/drop-zone.ts</c> carries it, with the same arithmetic (<see cref="ZonePlacement"/>) and the same reports.
/// <para>
/// The pickup, the copy, its lean, the dimming and the edge scroll are a sortable item's (<c>PhotonHost.Sorting</c>):
/// a mouse or a pen past <see cref="SortPlacement.PickUpTravel"/>, a finger after holding still for
/// <see cref="SortPlacement.HoldMs"/>. Over a zone of the same group the place is the item's top-left corner where the
/// pointer carries it, measured from the zone's top-left (Photon lays out left to right, so its reading start) and
/// snapped to the zone's steps, offered to the zone's guard once per place and reported while it changes; on release
/// the zone it lands in reports the drop. Escape puts it back.
/// </para>
/// <para>
/// With the focus in an item, Space picks it up: the arrows move it by its zone's steps, and on an axis without one or
/// past the zone's edge to the nearest zone of its group that way (<see cref="ZonePlacement.Neighbour"/>), passing over
/// the places the guard refuses; Space or Enter drops it, and Escape, Tab or a press puts it back. Each step is said
/// through the live region of the zone it was picked up from, in that zone's <see cref="DropZone.Announcements"/>, the
/// place in the app's words (<see cref="DropZone.Describes"/>). The host never applies a drop.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The item being carried over the zones, or a pointer's candidate to carry.</summary>
    private ZoneGesture? _zone;

    /// <summary>The id of an item the keyboard just dropped, whose focus follows it to where the app builds it.</summary>
    private string? _zoneRefocus;

    /// <summary>
    /// The item the keyboard carries, or just put back, whose focus the next frame keeps (#2123): at every place a zone
    /// reports an app may build the item again, one place further along, as a week that draws where it would land does,
    /// and the focus left with the place it held. <c>Step</c> is a Tab that ended the carry, which moves on from the item
    /// once the page is built as the cancel left it, as the browser's Tab moves after the write the cancel asked for.
    /// </summary>
    private (string Id, int Step)? _zoneKept;

    /// <summary>The most places a key passes over looking for one the zones accept, as the web's.</summary>
    private const int MostRefused = 500;

    // ---- the pointer ------------------------------------------------------------------------------------------

    /// <summary>A press over an item of an enabled zone: a candidate a pointer may pick up. A press in a field inside
    /// an item is the field's.</summary>
    private void PressZone(Point point, PointerKind kind)
    {
        if (_zone is { Press: not null }) return;
        _zone = null;
        if (_lastFrame is not { SortRegions: { Count: > 0 } regions } || OverField(point)) return;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (regions[i].Node is not DragItem item || !Covers(regions, i, regions[i].Visible, point)) continue;
            var zone = ZoneOf(regions, i);
            if (!item.Enabled || zone < 0 || regions[zone].Node is not DropZone { Enabled: true } node) return;
            var box = regions[i].Bounds;
            _zone = new ZoneGesture(regions[i].Element, item, regions[zone].Element, node)
            {
                Press = _press,
                Kind = kind,
                Start = point,
                Pointer = point,
                Size = new Size(box.Width, box.Height),
                Grab = new Point(point.X - box.X, point.Y - box.Y),
            };
            // A finger's hold is counted from the frame this asks for: a press carries no time of its own.
            if (kind == PointerKind.Touch) NeedsRender = true;
            return;
        }
    }

    /// <summary>A move, which is the carry's once its item is picked up, and picks it up when it travels far enough
    /// under a mouse or a pen. A finger that travels before its hold is scrolling, and the candidate ends.</summary>
    private bool MoveZone(Point point)
    {
        if (_zone is not { } zone || !ReferenceEquals(zone.Press, _press)) return false;
        if (!zone.Active)
        {
            var travel = MathF.Sqrt((point.X - zone.Start.X) * (point.X - zone.Start.X)
                + (point.Y - zone.Start.Y) * (point.Y - zone.Start.Y));
            if (zone.Kind == PointerKind.Touch)
            {
                if (travel > Touch.PressCancelSlop) _zone = null;
                return false;
            }
            if (travel <= SortPlacement.PickUpTravel) return false;
            if (!LiftZone(zone)) return false;
            // Picked up where it was pressed, as the web places the item before the move that armed it.
            PlaceZone(zone);
        }
        zone.Pointer = point;
        Lean(zone);
        PlaceZone(zone);
        NeedsRender = true;
        return true;
    }

    /// <summary>A release: an item picked up lands where it was offered, and a candidate that never was leaves the
    /// press to press.</summary>
    private bool ReleaseZone()
    {
        if (_zone is not { } zone || !ReferenceEquals(zone.Press, _press)) return false;
        _zone = null;
        if (!zone.Active) return false;
        var landed = zone.Landing;
        EndZoneLift(zone);
        landed?.Node.OnDropped(landed.Value.Drop);
        NeedsRender = true;
        return true;
    }

    /// <summary>The system took the pointer: the item goes back.</summary>
    private void CancelPointerZone()
    {
        if (_zone is not { } zone || !ReferenceEquals(zone.Press, _press)) return;
        _zone = null;
        if (zone.Active) EndZoneLift(zone);
    }

    private bool LiftZone(ZoneGesture zone)
    {
        if (LiftCarry(zone, null)) return true;
        _zone = null;
        return false;
    }

    /// <summary>The item is put down: dimmed no more, its copy gone, and the zone it was over told it left.</summary>
    private void EndZoneLift(ZoneGesture zone)
    {
        if (zone.Lift is { } lift)
        {
            lift.Lifted = false;
            lift.Copy = null;
        }
        zone.Landing?.Node.OnHovered?.Invoke(null);
        zone.Landing = null;
        NeedsRender = true;
    }

    /// <summary>Where the item would land under the pointer, offered to the zone's guard once per place, and reported to
    /// the zones while it changes.</summary>
    private void PlaceZone(ZoneGesture zone)
    {
        var regions = _lastFrame?.SortRegions ?? Array.Empty<SortRegion>();
        var target = ZoneUnder(regions, zone);
        (Element Zone, DropZone Node, ZoneDrop Drop)? next = null;
        if (target >= 0)
        {
            var node = (DropZone)regions[target].Node;
            var at = regions[target].Element;
            var drop = DropIn(zone, node, regions[target].Bounds, zone.Pointer.X - zone.Grab.X,
                zone.Pointer.Y - zone.Grab.Y);
            if (zone.Asked is not { } asked || !ReferenceEquals(asked.Zone, at) || !Same(asked.Drop, drop))
                zone.Asked = (at, drop, node.Accepts?.Invoke(drop) != false);
            // The pointer moves within a place without asking again, and the place carries where it is now.
            if (zone.Asked.Value.Accepted) next = (at, node, drop);
        }
        Report(zone, next);
    }

    /// <summary>The drop the item's corner at (<paramref name="left"/>, <paramref name="top"/>) on screen means in a
    /// zone drawn at <paramref name="box"/>, the pointer where it is: each measured from the zone's top-left, the corner
    /// snapped to the zone's steps and kept inside it.</summary>
    private static ZoneDrop DropIn(ZoneGesture zone, DropZone node, Rect box, float left, float top) =>
        new(zone.ItemNode.Id, zone.SourceNode.Id, node.Id,
            ZonePlacement.Place(left - box.X, top - box.Y, zone.Size, new Size(box.Width, box.Height), node.Step))
        {
            Pointer = new Point(zone.Pointer.X - box.X, zone.Pointer.Y - box.Y),
        };

    /// <summary>Tells the zones where the item is now: the one it leaves hears null, the one it lands in hears the place
    /// when it changed.</summary>
    private static void Report(ZoneGesture zone, (Element Zone, DropZone Node, ZoneDrop Drop)? next)
    {
        var was = zone.Landing;
        if (was is { } before && (next is not { } after || !ReferenceEquals(after.Zone, before.Zone)))
            before.Node.OnHovered?.Invoke(null);
        if (next is { } now && (was is not { } then || !ReferenceEquals(then.Zone, now.Zone) || !Same(then.Drop, now.Drop)))
            now.Node.OnHovered?.Invoke(now.Drop);
        zone.Landing = next;
    }

    /// <summary>The zone under the pointer that takes the item: the deepest one shown there of its group, or with no
    /// group its own zone alone, as <see cref="DropZone.Group"/> promises; never one inside the carried item, nor, unless it
    /// is asked for one that is <paramref name="hidden"/>, one that something is drawn over there. -1 when none.</summary>
    private int ZoneUnder(IReadOnlyList<SortRegion> regions, ZoneGesture zone, bool hidden = false)
    {
        var group = zone.SourceNode.Group;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (regions[i].Node is not DropZone { Enabled: true } node) continue;
            var at = regions[i].Element;
            if (ReferenceEquals(at, zone.Item) || IsUnder(at, zone.Item)) continue;
            if (group.Length == 0 ? !ReferenceEquals(at, zone.Source) : node.Group != group) continue;
            if (Reaches(regions, i, zone, hidden)) return i;
        }
        return -1;
    }

    /// <summary>The zone an item belongs to: the nearest one above it, which in tree order is the last zone before it
    /// that holds it. -1 for an item no zone holds.</summary>
    private static int ZoneOf(IReadOnlyList<SortRegion> regions, int item)
    {
        for (var i = item - 1; i >= 0; i--)
        {
            if (regions[i].Node is DropZone && IsUnder(regions[item].Element, regions[i].Element)) return i;
        }
        return -1;
    }

    private static bool Same(ZoneDrop a, ZoneDrop b) => a.To == b.To && a.Position == b.Position;

    // ---- the frame --------------------------------------------------------------------------------------------

    /// <summary>Before a frame is realized: a finger's hold picks the item up once it is long enough, the copy's lean
    /// eases, and the scroll view under the pointer scrolls near its edge. Answers whether it scrolled.</summary>
    private bool TickZone(double timeMs)
    {
        if (_zone is not { Press: { } press } zone) return false;
        using var turn = Follow(press);
        if (!zone.Active)
        {
            if (zone.Kind != PointerKind.Touch) return false;
            zone.PressedAtMs ??= timeMs;
            if (timeMs - zone.PressedAtMs < SortPlacement.HoldMs || !LiftZone(zone)) return false;
            PlaceZone(zone);
        }
        var elapsed = EaseLean(zone, timeMs);
        var regions = _lastFrame?.SortRegions ?? Array.Empty<SortRegion>();
        return ScrollUnder(zone.Landing?.Zone ?? Behind(regions, ZoneUnder(regions, zone), ZoneUnder(regions, zone, hidden: true))
            ?? zone.Source, zone.Pointer, elapsed);
    }

    /// <summary>After a frame is realized: the place again when the scroll moved the zones, the copy over everything
    /// the frame drew, and a keyboard's dropped item given back its focus.</summary>
    private void PaintZone(DisplayListBuilder builder, bool scrolled)
    {
        if (_zoneRefocus is { } id)
        {
            _zoneRefocus = null;
            RefocusZoned(id);
        }
        if (_zoneKept is { } kept)
        {
            _zoneKept = null;
            // The focus goes back to the item when it is not inside it: the focus left with the item's place, or stayed at
            // that place, which another item now holds, as a place is all Photon's focus knows an element by.
            if (kept.Step != 0 || !FocusInsideZoned(kept.Id)) RefocusZoned(kept.Id);
            if (kept.Step != 0) MoveFocus(kept.Step);
        }
        if (_zone is not { Active: true, ByKeyboard: false } zone) return;
        if (scrolled) PlaceZone(zone);
        PaintCopy(builder, zone);
    }

    /// <summary>Whether the carried item still needs frames of its own: the scroll under it is moving, or the copy is
    /// still leaning.</summary>
    private bool ZoneWantsFrames(bool scrolled) =>
        _zone is { Active: true, ByKeyboard: false } zone && (scrolled || zone.Angle != 0
            || (zone.Lean != 0 && _lastTimeMs - zone.MovedAtMs <= SortPlacement.TiltRestMs));

    /// <summary>When a finger's hold is due, for a frame then even if nothing else asks for one.</summary>
    private double? ZoneDueMs() =>
        _zone is { Active: false, ByKeyboard: false, Kind: PointerKind.Touch, PressedAtMs: { } pressedAt }
            ? pressedAt + SortPlacement.HoldMs
            : null;

    // ---- the keyboard -----------------------------------------------------------------------------------------

    /// <summary>A key while an item is carried over the zones: the arrows, Space, Enter, Escape and Tab of a keyboard's
    /// carry, and Escape of a pointer's, which is the carry's alone. Answers whether the key was the carry's.</summary>
    private bool ZoneKey(string key)
    {
        if (_zone is not { Active: true } zone) return false;
        if (!zone.ByKeyboard)
        {
            if (key != "Escape") return false;
            _zone = null;
            EndZoneLift(zone);
            return true;
        }
        switch (key)
        {
            case "ArrowDown": MoveKeyed(zone, 0, 1); break;
            case "ArrowUp": MoveKeyed(zone, 0, -1); break;
            // Photon lays out left to right, so the reading end is to the right.
            case "ArrowRight": MoveKeyed(zone, 1, 0); break;
            case "ArrowLeft": MoveKeyed(zone, -1, 0); break;
            case " " or "Space" or "Enter": DropKeyed(zone); return Handled();
            case "Escape": CancelZone(zone); break;
            case "Tab":
                // The focus is leaving: the item goes back, and Tab goes on from it once the page is built as the cancel
                // left it (#2123).
                CancelZone(zone);
                _zoneKept = (zone.ItemNode.Id, (_keyModifiers & KeyModifiers.Shift) != 0 ? -1 : 1);
                return Handled();
            default: return false;
        }
        // The carried item, or the one put back, keeps the keyboard however the app builds it again (#2123).
        _zoneKept = (zone.ItemNode.Id, 0);
        return Handled();

        bool Handled()
        {
            NeedsRender = true;
            return true;
        }
    }

    /// <summary>Space on the focused item, or inside it, picks it up for the keyboard when its zone takes items. Answers
    /// whether it did.</summary>
    private bool CarryZoneByKeyboard()
    {
        if (_zone is not null || _sort is not null || _focusedAt is not { } stop || _textAt is not null
            || _lastFrame is not { SortRegions: { Count: > 0 } regions }) return false;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (regions[i].Node is not DragItem item) continue;
            var at = regions[i].Element;
            if (!ReferenceEquals(at, stop) && !IsUnder(stop, at)) continue;
            var zoneAt = ZoneOf(regions, i);
            if (!item.Enabled || zoneAt < 0 || regions[zoneAt].Node is not DropZone { Enabled: true } node) return false;
            var box = regions[i].Bounds;
            var zone = new ZoneGesture(at, item, regions[zoneAt].Element, node)
            {
                Name = NameOf(item.Name, regions[i].Layout),
                Size = new Size(box.Width, box.Height),
            };
            if (!LiftZone(zone)) return false;
            _zone = zone;
            // Its own place, which no guard is asked about.
            var bounds = regions[zoneAt].Bounds;
            var picked = DropAt(zone, node, bounds, box.X - bounds.X, box.Y - bounds.Y);
            Report(zone, (regions[zoneAt].Element, node, picked));
            Speak(zone, Words(zone, words => words.PickedUp, regions[zoneAt].Element, node, picked));
            _zoneKept = (item.Id, 0);
            return true;
        }
        return false;
    }

    /// <summary>The drop the item's corner at (<paramref name="x"/>, <paramref name="y"/>) in a zone's coordinates means,
    /// snapped and kept inside, the pointer at its centre.</summary>
    private static ZoneDrop DropAt(ZoneGesture zone, DropZone node, Rect bounds, float x, float y)
    {
        var position = ZonePlacement.Place(x, y, zone.Size, new Size(bounds.Width, bounds.Height), node.Step);
        return new ZoneDrop(zone.ItemNode.Id, zone.SourceNode.Id, node.Id, position)
        {
            Pointer = new Point(position.X + zone.Size.Width / 2, position.Y + zone.Size.Height / 2),
        };
    }

    /// <summary>The next place one key takes the item to from <paramref name="drop"/> in <paramref name="within"/>: a
    /// step inside the zone, or the nearest zone of the group that way with the corner kept and snapped there. Null when
    /// there is none.</summary>
    private (Element Zone, DropZone Node, ZoneDrop Drop)? NextKeyed(ZoneGesture zone, Element within, DropZone node,
        ZoneDrop drop, int across, int down)
    {
        if (_lastFrame is not { } frame) return null;
        var regions = frame.SortRegions;
        var bounds = BoundsOf(regions, within);
        var moved = across != 0
            ? ZonePlacement.KeyStep(drop.Position.X, across, bounds.Width, zone.Size.Width, node.Step.Width)
            : ZonePlacement.KeyStep(drop.Position.Y, down, bounds.Height, zone.Size.Height, node.Step.Height);
        if (moved is { } step)
            return (within, node, across != 0
                ? DropAt(zone, node, bounds, step, drop.Position.Y)
                : DropAt(zone, node, bounds, drop.Position.X, step));
        var zones = new List<(Element Element, DropZone Node, Rect Bounds)>();
        var group = zone.SourceNode.Group;
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].Node is not DropZone { Enabled: true } each) continue;
            var at = regions[i].Element;
            if (ReferenceEquals(at, zone.Item) || IsUnder(at, zone.Item)) continue;
            if (group.Length == 0 ? !ReferenceEquals(at, zone.Source) : each.Group != group) continue;
            zones.Add((at, each, regions[i].Bounds));
        }
        var boxes = new Rect[zones.Count];
        var from = -1;
        for (var i = 0; i < zones.Count; i++)
        {
            boxes[i] = zones[i].Bounds;
            if (ReferenceEquals(zones[i].Element, within)) from = i;
        }
        var index = ZonePlacement.Neighbour(boxes, from, across, down);
        if (index < 0) return null;
        var target = zones[index];
        return (target.Element, target.Node, DropAt(zone, target.Node, target.Bounds, drop.Position.X, drop.Position.Y));
    }

    /// <summary>One key's move: the first place that way the zones accept, passing over the ones they refuse, as a
    /// pointer passes over a closed day. With none accepted, the item stays and the first refused place is said; at an
    /// edge with nowhere to go, where it still stands.</summary>
    private void MoveKeyed(ZoneGesture zone, int across, int down)
    {
        if (zone.Landing is not { } current) return;
        (Element Zone, DropZone Node, ZoneDrop Drop)? refused = null;
        var at = current;
        for (var tries = 0; tries < MostRefused; tries++)
        {
            if (NextKeyed(zone, at.Zone, at.Node, at.Drop, across, down) is not { } found) break;
            if (found.Node.Accepts?.Invoke(found.Drop) != false)
            {
                Report(zone, found);
                Speak(zone, Words(zone, words => words.Moved, found.Zone, found.Node, found.Drop));
                return;
            }
            refused ??= found;
            at = found;
        }
        if (refused is { } no) Speak(zone, Words(zone, words => words.Refused, no.Zone, no.Node, no.Drop));
        else Speak(zone, Words(zone, words => words.Moved, current.Zone, current.Node, current.Drop));
    }

    private void DropKeyed(ZoneGesture zone)
    {
        var landed = zone.Landing;
        if (landed is { } place) Speak(zone, Words(zone, words => words.Dropped, place.Zone, place.Node, place.Drop));
        _zone = null;
        EndZoneLift(zone);
        if (landed is not { } at) return;
        at.Node.OnDropped(at.Drop);
        _zoneRefocus = zone.ItemNode.Id;
    }

    private void CancelZone(ZoneGesture zone)
    {
        _zone = null;
        EndZoneLift(zone);
        if (zone.ByKeyboard && zone.SourceNode.Announcements is { } words)
            Say(zone, SortWords.Fill(words.PutBack, zone.Name));
    }

    /// <summary>A step's words, in the words of the zone the item was picked up from, the item's name and the place in
    /// the app's words (<see cref="DropZone.Describes"/> of the zone it is in) or by that zone's label. Empty for a zone
    /// given no words, which says nothing.</summary>
    private static string Words(ZoneGesture zone, Func<ZoneAnnouncements, string> step, Element at, DropZone node,
        ZoneDrop drop)
    {
        if (zone.SourceNode.Announcements is not { } words) return "";
        var place = node.Describes?.Invoke(drop) is { Length: > 0 } said ? said : node.Label.Length > 0 ? node.Label : node.Id;
        return SortWords.Fill(step(words), zone.Name, place);
    }

    /// <summary>Has the zone the carry started in say <paramref name="text"/>, as a sortable's carry says its steps; words
    /// left empty say nothing, and leave the zone no live region.</summary>
    private static void Speak(ZoneGesture zone, string text)
    {
        if (text.Length > 0) Say(zone, text);
    }

    /// <summary>Where a zone was drawn in the last frame.</summary>
    private static Rect BoundsOf(IReadOnlyList<SortRegion> regions, Element zone)
    {
        for (var i = 0; i < regions.Count; i++)
        {
            if (ReferenceEquals(regions[i].Element, zone)) return regions[i].Bounds;
        }
        return default;
    }

    /// <summary>Whether the focus is on the item <paramref name="id"/> names in the last frame, or inside it.</summary>
    private bool FocusInsideZoned(string id)
    {
        if (_focusedAt is not { IsActive: true } focused || _lastFrame is not { } frame) return false;
        var regions = frame.SortRegions;
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].Node is not DragItem item || item.Id != id) continue;
            return ReferenceEquals(focused, regions[i].Element) || IsUnder(focused, regions[i].Element);
        }
        return false;
    }

    /// <summary>The item the keyboard dropped, where the app built it: the focus goes to the first stop inside it, as
    /// the web moves it there.</summary>
    private void RefocusZoned(string id)
    {
        if (_lastFrame is not { } frame) return;
        var regions = frame.SortRegions;
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].Node is not DragItem item || item.Id != id) continue;
            FocusInside(frame, regions[i].Element);
            return;
        }
    }
}
