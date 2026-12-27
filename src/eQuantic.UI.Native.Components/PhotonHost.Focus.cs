using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The focus walk on Photon (#1897): one <see cref="FocusManager"/> decides where Tab, Shift+Tab, a request and a
/// node's <c>NextFocus</c> go, as it does in the browser, and the host lands on what it answers. Every DECISION about
/// where the focus goes is the manager's, a modal layer's on the way in and out included (#1899); a WRITE the host makes
/// for its own reasons (a press, a field that took the keyboard when it appeared, Photon's sort following a moved item)
/// is reported to it, never a second order. The precedent is the arena beside it (<see cref="GestureRouter"/>,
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
    /// tells its nodes so. The report that follows is before a field of the frame takes the keyboard for itself, so what a
    /// layer that opened records is what had the focus before it (#1899).
    /// </summary>
    private void AttachFocus()
    {
        var frame = _lastFrame!;
        _attachedFrames++;
        (_traversal, _traversalBefore) = (_traversalBefore, _traversal);
        _traversal.Clear();
        var stops = frame.FocusStops;
        for (var i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            if (!_places.TryGetValue(stop.Id, out var place)) _places.Add(stop.Id, place = new FocusPlace(stop.Id));
            place.Seen = _attachedFrames;
            place.Bounds = stop.Bounds;
            _traversal.Add(new TraversalStop(place, frame.ChainOf(stop) ?? NoFocusNodes));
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

    /// <summary>Tells the manager where the focus is now, whatever put it there. Nothing changes for a report that
    /// repeats the last, so the host may say it whenever it is about to ask the manager something.</summary>
    private void ReportFocus()
    {
        var at = FocusedId is { } id && _places.TryGetValue(id, out var place) && place.Seen == _attachedFrames ? place : null;
        if (at is not null) at.Visible = _focusVisible;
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

    /// <summary>Puts the focus where the manager's answer says: on its stop, whatever kind it is, or nowhere, which is
    /// what a modal layer with nothing to stop on holds the keyboard by and what an unfocus asks for. The stop is brought
    /// into view when the answer is a walk's (<see cref="FocusMove.Reveals"/>), and a request leaves the scroll where it
    /// is: a tree given the keyboard back after a rename stays where the person was. A layer's own move shows the ring as
    /// it was, on the way in, and as it was on the opener, on the way back (#1899): the person moved nothing.</summary>
    private bool LandOn(FocusMove move)
    {
        if (move.To is FocusPlace place)
        {
            var stops = _lastFrame!.FocusStops;
            for (var i = 0; i < stops.Count; i++)
            {
                if (stops[i].Id != place.Id) continue;
                var visible = move.Opener is FocusPlace opener ? opener.Visible : _focusVisible;
                var landed = Land(stops[i], move.Reveals);
                if (move.Enters || move.Opener is not null) _focusVisible = visible;
                return landed;
            }
            return false;
        }
        EndEditing();
        ClearFocus();
        return true;
    }
}
