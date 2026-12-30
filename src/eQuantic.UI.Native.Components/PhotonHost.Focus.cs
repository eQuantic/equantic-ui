using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The focus walk on Photon (#1897): one <see cref="FocusManager"/> decides where Tab, Shift+Tab, a request and a
/// node's <c>NextFocus</c> go, as it does in the browser, and the host lands on what it answers. Every DECISION about
/// where the focus goes is the manager's, a modal layer's on the way in and out included (#1899), and a field's, a code
/// surface's and a sheet's (#1900); a WRITE the host makes for its own reasons (a press, an Escape that ends an edit,
/// Photon's sort following a moved item) is reported to it, never a second order. The precedent is the arena beside it (<see cref="GestureRouter"/>,
/// <c>PhotonHost.Gestures.cs</c>): a mechanism of the vocabulary that the host drives.
/// <para>
/// The manager keeps its stops by an object it can compare by identity, and a stop's identity is its id (a linked run
/// and a drawing's input shape have their own, inside the position of the paragraph or the drawing). The host keeps one
/// <see cref="FocusPlace"/> for each id a frame holds, and hands the manager the same object frame after frame.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The one walk of this host. Photon wraps at the outermost edge, so a Tab from the last control goes to
    /// the first. A move by direction measures a stop by the box the frame drew it in (#1898), kept on its place.</summary>
    private readonly FocusManager _focus = new(leavesViewAtRoot: false, boundsOf: position => ((FocusPlace)position).Bounds);

    /// <summary>What the manager knows a stop by: the stop's id, the frame that last held it, and the box it was drawn in
    /// there, on screen (the input sink places a stop through the transforms and the scrolls above it).</summary>
    private sealed class FocusPlace(int id)
    {
        public int Id { get; } = id;
        public int Seen { get; set; }
        public Rect Bounds { get; set; }

        /// <summary>Whether the focus showed its ring when it was last here: a layer that gives the focus back shows it as it
        /// showed when the layer opened.</summary>
        public bool Visible { get; set; }

        /// <summary>Whether what is typed went here when the focus was last here: an editor the person was in is given back
        /// entered, and one Tab had only arrived at is arrived at.</summary>
        public bool Entered { get; set; }
    }

    private readonly Dictionary<int, FocusPlace> _places = [];
    private readonly List<int> _leftPlaces = [];

    /// <summary>The frame's stops as the manager takes them, and the ones of the frame before, which it still reads as it
    /// takes these: <see cref="AttachFocus"/> swaps the two and refills.</summary>
    private List<TraversalStop> _traversal = [], _traversalBefore = [];

    /// <summary>The frame's modal layers as the manager takes them, refilled by every <see cref="AttachFocus"/>.</summary>
    private readonly List<ModalLayer> _modalLayers = [];

    private int _attachedFrames;

    /// <summary>The chain of a stop that stands under no focus node.</summary>
    private static readonly IReadOnlyList<FocusAttachment> NoFocusNodes = Array.Empty<FocusAttachment>();

    /// <summary>A node asked for the focus, or for it to move, between two frames: a request waits for the frame that
    /// follows the write it was made in, and Photon builds a frame only when asked. One asked while a frame adopts the
    /// focus, from a handler its report called, is taken by the same adoption.</summary>
    private void AskedForFocus() => NeedsRender = true;

    /// <summary>
    /// After a frame is realized: its stops, in paint order, each with the chain of focus nodes the walk kept, and the
    /// modal layers, bottom to top. The manager makes the tree of nodes from them, and a stop that had the focus and left
    /// tells its nodes so. The report that follows is before a node of the frame is given what it asked for, so what a
    /// layer that opened records is what had the focus before it (#1899). A field or a surface inside a composite is handed
    /// over beside the stop it follows, as one a walk goes past (#1900).
    /// </summary>
    private void AttachFocus()
    {
        var frame = _lastFrame!;
        _attachedFrames++;
        (_traversal, _traversalBefore) = (_traversalBefore, _traversal);
        _traversal.Clear();
        var stops = frame.FocusStops;
        AttachApart(frame, 0);
        for (var i = 0; i < stops.Count; i++)
        {
            AttachStop(frame, stops[i], apart: false);
            AttachApart(frame, stops[i].Id);
        }
        ForgetLeftPlaces();
        frame.ModalLayers(_modalLayers);
        _focus.Attach(_traversal, _modalLayers);
        // The control that has the focus may be no stop of this frame: the change that opened a dialog disabled the button
        // that opened it. It is what a layer opened now gives the focus back to, so it is told this once, and the report
        // before a request is answered says that nothing a person can use has the focus.
        if (FocusedId is { } id && _places.TryGetValue(id, out var held) && held.Seen != _attachedFrames)
        {
            held.Visible = _focusVisible;
            _focus.Focused(held);
        }
        else ReportFocus();
    }

    /// <summary>Drops the places of the stops this frame does not hold, but for the ones that may hold a stop again: the
    /// control that has the focus, and what an open layer gives the focus back to, which a dialog often disables while it
    /// is open (#1899). Under a new object the manager would not know the opener when it is a stop again.</summary>
    private void ForgetLeftPlaces()
    {
        foreach (var (id, place) in _places)
            if (place.Seen != _attachedFrames && id != FocusedId) _leftPlaces.Add(id);
        if (_leftPlaces.Count == 0) return;
        if (_focus.KeepsAnOpener)
            foreach (var opener in _focus.Openers)
                if (opener is FocusPlace place) _leftPlaces.Remove(place.Id);
        foreach (var id in _leftPlaces) _places.Remove(id);
        _leftPlaces.Clear();
    }

    /// <summary>One place the focus can stand in the frame, handed to the manager with what it says of itself.</summary>
    private void AttachStop(RealizeResult frame, FocusStop stop, bool apart)
    {
        if (!_places.TryGetValue(stop.Id, out var place)) _places.Add(stop.Id, place = new FocusPlace(stop.Id));
        place.Seen = _attachedFrames;
        place.Bounds = stop.Bounds;
        _traversal.Add(new TraversalStop(place, frame.ChainOf(stop) ?? NoFocusNodes,
            TakesText: stop.Entry is not null || stop.Code is not null || stop.Sheet is not null, SkipTraversal: apart));
    }

    /// <summary>What a composite keeps out of the Tab order right after the stop <paramref name="after"/>.</summary>
    private void AttachApart(RealizeResult frame, int after)
    {
        var apart = frame.ApartStops;
        for (var i = 0; i < apart.Count; i++)
            if (apart[i].After == after) AttachStop(frame, apart[i].Stop, apart: true);
    }

    /// <summary>
    /// Whether the window has the keyboard, which a desktop shell says (<see cref="FollowKeyboard"/>) and a phone never does,
    /// since its keyboard goes with the field. While another window has it no node has the focus and no caret is drawn. The
    /// stop that had it keeps it for every decision made meanwhile, and its nodes have the focus again when the keyboard
    /// comes back (#1900).
    /// </summary>
    public bool HasKeyboard
    {
        get => _hasKeyboard;
        set
        {
            if (_hasKeyboard == value) return;
            _hasKeyboard = value;
            if (value) _focus.Resume();
            else _focus.Suspend();
            RestartBlink();
            NeedsRender = true;
        }
    }

    private bool _hasKeyboard = true;

    /// <summary>The window has the keyboard while its app is resumed, and another has it otherwise, for as long as the answer
    /// is not disposed: what a desktop shell arms the host with. Before the app first says where it is, the window is taken
    /// to have it.</summary>
    public IDisposable FollowKeyboard(IAppLifecycle lifecycle)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        var following = lifecycle.Subscribe(state => HasKeyboard = state == AppLifecycleState.Resumed);
        if (lifecycle.Current is not (AppLifecycleState.Resumed or AppLifecycleState.Detached)) HasKeyboard = false;
        return following;
    }

    /// <summary>Tells the manager where the focus is now, whatever put it there. Nothing changes for a report that
    /// repeats the last, so the host may say it whenever it is about to ask the manager something. A write that moves the
    /// focus says it as it is made, so a field hears it was left before the button pressed next runs its handler.</summary>
    private void ReportFocus()
    {
        var at = FocusedId is { } id && _places.TryGetValue(id, out var place) && place.Seen == _attachedFrames ? place : null;
        if (at is not null)
        {
            at.Visible = _focusVisible;
            at.Entered = _textAt is not null;
        }
        _focus.Focused(at);
    }

    /// <summary>
    /// The end of a frame's adoption: the position that holds the focus, wherever the frame's writes and adopters left
    /// it, is reported, and what a node asked for since the write the frame shows is applied, so a control the same
    /// state change removed is gone before the focus moves. The report comes first because the manager answers a request
    /// by where the focus is: a request for the stop that already has it moves nothing. Answers whether the focus moved,
    /// which the frame that draws its ring is owed for: this frame was drawn before it.
    /// </summary>
    private bool AdoptFocusNodes()
    {
        ReportFocus();
        if (_focus.TakeRequest() is not { } move || !LandOn(move)) return false;
        ReportFocus();
        return true;
    }

    /// <summary>The caret and the selection's other end of the last field that left the tree while it was edited.</summary>
    private (int Caret, int? Anchor) _leftCaret;

    /// <summary>Puts the focus where the manager's answer says: on its stop, whatever kind it is, or nowhere, which is
    /// what a modal layer with nothing to stop on holds the keyboard by and what an unfocus asks for. The stop is brought
    /// into view when the answer is a walk's (<see cref="FocusMove.Reveals"/>), and a request leaves the scroll where it
    /// is: a tree given the keyboard back after a rename stays where the person was. A layer's own move shows the ring as
    /// it was, on the way in, and as it was on the opener, on the way back (#1899): the person moved nothing. An editor is
    /// entered by a request and by a layer that starts in it, and only arrived at by a walk; one given back is as it was
    /// left (#1900).</summary>
    private bool LandOn(FocusMove move)
    {
        if (move.To is FocusPlace place)
        {
            if (_lastFrame!.HolderOf(place.Id) is not { } stop) return false;
            var opener = move.Opener as FocusPlace;
            var visible = opener?.Visible ?? _focusVisible;
            var landed = Land(stop, move.Reveals, opener?.Entered ?? (move.Enters || !move.Reveals));
            if (move.Enters || opener is not null) _focusVisible = visible;
            // The field somebody was typing in was made another control: the caret and the selection stay where they were.
            if (move.Replaces is not null && _textAt is not null) (Caret, _anchor) = _leftCaret;
            return landed;
        }
        LeaveText();
        ClearFocus();
        ReportFocus();
        return true;
    }
}
