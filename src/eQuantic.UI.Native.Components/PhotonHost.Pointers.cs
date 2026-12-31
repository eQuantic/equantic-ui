using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Every pointer a shell reports is followed on its own (#3223): each down, move, up and cancel names its pointer, and
/// what that pointer pressed is its <see cref="PointerPress"/>, so five fingers hold five buttons. While an event is
/// handled <c>_press</c> is its pointer's.
/// <para>
/// What only one pointer may have says which one has it:
/// </para>
/// <list type="bullet">
/// <item>A control, a drag surface and a table's scroll keep the first pointer that pressed them, until it lifts. Another
/// one on a table, or along a drag surface's axis, moves nothing around it either.</item>
/// <item>A scroll view follows the last finger that began to pan it, and goes back to the one before when that one lifts,
/// as Flutter's <c>MultitouchDragStrategy.latestPointer</c> does.</item>
/// <item>The caret is the last press's that took it: what another pointer was selecting ends where it is.</item>
/// <item>One item is carried at a time, the first one's.</item>
/// </list>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The pointer a shell that names none reports: the mouse, whose id is 1 in a browser too.</summary>
    private const int TheMouse = 1;

    /// <summary>The pointer whose event is being handled, and the mouse's between events.</summary>
    private PointerPress _press;

    /// <summary>The mouse's, which outlives its presses: it hovers with nothing pressed.</summary>
    private readonly PointerPress _mouse = new(TheMouse);

    /// <summary>Every pointer followed, in the order each was first heard of.</summary>
    private readonly List<PointerPress> _presses = [];

    /// <summary>How many pans have begun, which orders the fingers panning one scroll view.</summary>
    private int _pansBegun;

    /// <summary>Handles what follows as pointer <paramref name="pointer"/>'s, until the answer is disposed of.</summary>
    private PointerTurn Follow(int pointer)
    {
        foreach (var press in _presses)
            if (press.Id == pointer) return Follow(press);
        // A pen out of range or a finger that lifted says nothing more: only what is still down, and the mouse, is kept.
        for (var i = _presses.Count - 1; i >= 0; i--)
            if (!_presses[i].Held && !ReferenceEquals(_presses[i], _mouse)) LetGo(_presses[i]);
        var made = new PointerPress(pointer);
        _presses.Add(made);
        return Follow(made);
    }

    private PointerTurn Follow(PointerPress press)
    {
        var before = _press;
        _press = press;
        return new PointerTurn(this, before);
    }

    /// <summary>The time one pointer's event is handled: its end gives <c>_press</c> back, to the pointer an app's
    /// callback pressed another from, or to the mouse.</summary>
    private readonly ref struct PointerTurn(PhotonHost host, PointerPress before)
    {
        public void Dispose() => host._press = before;
    }

    /// <summary>A pointer that is gone is followed no more, and the canvas it was over hears that it left. The mouse's is
    /// kept.</summary>
    private void LetGo(PointerPress press)
    {
        LeaveCanvas(press);
        if (!ReferenceEquals(press, _mouse)) _presses.Remove(press);
    }

    /// <summary>The canvas <paramref name="press"/>'s pointer was over hears that it left.</summary>
    private void LeaveCanvas(PointerPress press)
    {
        if (press.OverCanvas is not { } leaving) return;
        press.OverCanvas = null;
        leaving.Node.OnPointerLeave?.Invoke();
        NeedsRender = true;
    }

    /// <summary>The controls held pressed now, one for each pointer that holds one: the mouse's first, and the others' in the
    /// order they came.</summary>
    public IReadOnlyList<Pressable> Pressed
    {
        get
        {
            var held = new List<Pressable>();
            foreach (var press in _presses)
                if (press.Control is { } control) held.Add(control);
            return held;
        }
    }

    /// <summary>The positions of the controls held pressed, which the frame draws pressed: the pressable each pointer went
    /// down on, and the control of several nodes its press is in (#2602).</summary>
    private List<Element>? PressedPlaces()
    {
        List<Element>? places = null;
        foreach (var press in _presses)
        {
            if (press.ControlAt is { } at) (places ??= []).Add(at);
            if (press.InControlAt is { } around) (places ??= []).Add(around);
        }
        return places;
    }

    /// <summary>Whether a pointer other than the one being handled answers <paramref name="asked"/>.</summary>
    private bool AnotherPointer(Func<PointerPress, bool> asked)
    {
        foreach (var press in _presses)
            if (!ReferenceEquals(press, _press) && asked(press)) return true;
        return false;
    }

    /// <summary>Whether a pointer is drawing a selection, in a field or in a code surface: the caret does not blink
    /// under it.</summary>
    private bool Selecting
    {
        get
        {
            foreach (var press in _presses)
                if (press.SelectsText || press.SelectsCode || press.Text is { Taken: true }) return true;
            return false;
        }
    }

    /// <summary>Whether any pointer is down.</summary>
    private bool AnyHeld
    {
        get
        {
            foreach (var press in _presses)
                if (press.Held) return true;
            return false;
        }
    }

    /// <summary>The caret goes where the pointer being handled takes it: what another one was selecting ends where it is,
    /// told to its surface while that surface is still the one edited.</summary>
    private void TakeCaret()
    {
        // A surface told of it may answer by ending a press.
        foreach (var press in _presses.ToArray())
        {
            if (ReferenceEquals(press, _press)
                || !(press.SelectsText || press.SelectsCode || press.InSheet || press.Text is { Taken: true })) continue;
            using var turn = Follow(press);
            press.SelectsText = false;
            press.Text = null;
            CancelCodePress();
            CancelSheetPress(press.Kind);
        }
    }

    /// <summary>A candidate pan becomes the finger's, and its view follows it from where the view stands: the other fingers
    /// panning that view wait.</summary>
    private ScrollPan BeginPan(ScrollPan pan)
    {
        foreach (var press in _presses)
        {
            if (ReferenceEquals(press, _press)) continue;
            if (press.Pan is { Active: true } own && ReferenceEquals(own.Element, pan.Element))
                press.Pan = own with { Waits = true };
            if (press.PanBeside is { Active: true } beside && ReferenceEquals(beside.Element, pan.Element))
                press.PanBeside = beside with { Waits = true };
        }
        // Read now and not where the finger went down: another one may have moved the view while this one rested on it.
        return pan.CountedFrom(ScrollOffsetOf(pan.Element)) with { Active = true, Begun = ++_pansBegun };
    }

    /// <summary>The finger of <paramref name="pan"/> has gone <paramref name="gone"/> along its axis since it was armed, and
    /// its view follows it, unless another finger began to pan the same view after it: then only the finger's place is
    /// kept, and the view goes on from where that one leaves it.</summary>
    private ScrollPan PanBy(ScrollPan pan, float gone)
    {
        // Velocity from the LAST step only: a flick is what the hand was doing when it let go, not the average of a long,
        // wandering drag.
        var elapsed = (float)(_lastTimeMs - pan.LastTimeMs);
        if (elapsed > 0) pan.Velocity = (gone - pan.Gone) / elapsed;
        if (Leads(pan))
        {
            if (pan.Waits) pan = pan.CountedFrom(ScrollOffsetOf(pan.Element) + pan.Gone) with { Waits = false };
            // The content moves OPPOSITE the finger: dragging up reveals what is below.
            if (_scrolls.ScrollTo(pan.Element, pan.From - gone, pan.End)) NeedsRender = true;
        }
        return pan with { Gone = gone, LastTimeMs = _lastTimeMs };
    }

    /// <summary>Whether <paramref name="pan"/> is the one its scroll view follows: no finger began to pan the same view
    /// after it.</summary>
    private bool Leads(ScrollPan pan) => !PannedByAnother(pan, after: pan.Begun);

    /// <summary>Whether another finger is panning <paramref name="pan"/>'s view too, by a pan that began after the
    /// <paramref name="after"/>th.</summary>
    private bool PannedByAnother(ScrollPan pan, int after = 0)
    {
        return AnotherPointer(press => Pans(press.Pan) || Pans(press.PanBeside));

        bool Pans(ScrollPan? other) =>
            other is { Active: true } own && ReferenceEquals(own.Element, pan.Element) && own.Begun > after;
    }

    /// <summary>A flick of the pan that ended carries the view on, unless another finger is still panning it, or took it and
    /// this one has not moved it since.</summary>
    private void Flick(ScrollPan pan)
    {
        if (pan.Waits || PannedByAnother(pan)) return;
        if (_scrolls.Fling(pan.Element, -pan.Velocity, pan.End)) NeedsRender = true;
    }
}
