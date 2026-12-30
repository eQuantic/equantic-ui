namespace eQuantic.UI.Primitives;

/// <summary>
/// What a realizer drives with the focus, one per host (#1897): Flutter's <c>FocusManager</c> with its
/// <c>WidgetOrderTraversalPolicy</c>, which walks the focus tree's order and reads no geometry, written once and run
/// by every target (the browser runs its transpiled twin, as it runs <see cref="GestureRouter"/>), so two targets
/// cannot disagree on where Tab goes.
/// <list type="bullet">
/// <item><see cref="Attach"/>: the frame's stops, in the realizer's own tree order (Photon's paint order, the web's
/// document order), each with the focus nodes it stands under. The nodes' tree is made from them.</item>
/// <item><see cref="Focused"/>: the target moved the focus (a press, the browser, a field closing): the manager
/// adopts the position and every node whose focus changed hears it. A WRITE the target makes for its own reasons is
/// adopted, never a second order.</item>
/// <item><see cref="Suspend"/> and <see cref="Resume"/>: the window lost the keys, and got them back (#1900).</item>
/// <item><see cref="Traverse"/>: where Tab and Shift+Tab land. Every DECISION about where the focus goes is made here.</item>
/// <item><see cref="TakeRequest"/> and <see cref="RequestAsked"/>: what a node asked for between frames and what a
/// modal layer that opened or closed asks for, applied by the realizer after the write that follows it.</item>
/// <item>The function the manager is made with: the box a stop is drawn in, which a move by direction is decided from
/// (#1898), Flutter's <c>DirectionalFocusTraversalPolicyMixin</c>. It is called only while such a move is decided, so
/// a realizer that pays for reading geometry (the web) reads none for Tab.</item>
/// </list>
/// <para>
/// The walk, Flutter's reading order without geometry: its scope is the innermost <see cref="FocusScopeNode"/> in the
/// chain of the stop that has the focus (the root when there is none), and the modal scope when that stop is outside
/// it; its candidates are the traversable stops under the scope, in the realizer's order; with no focused stop it
/// enters at the first going forward and at the last going back; past the last one the scope's
/// <see cref="TraversalEdgeBehavior"/> decides: <see cref="TraversalEdgeBehavior.ClosedLoop"/> wraps,
/// <see cref="TraversalEdgeBehavior.Stop"/> stays, <see cref="TraversalEdgeBehavior.ParentScope"/> goes on in the
/// enclosing scope after the place of this one. At the root a manager wraps, or, made with
/// <c>leavesViewAtRoot</c>, answers that the focus leaves the page. A modal scope bounds the walk: it wraps as a
/// closed loop whatever it says, and with no traversable stop it holds the keyboard.
/// </para>
/// <para>
/// A modal layer (#1899) is a scope that takes the focus when it opens and gives it back when it closes, as a route's
/// scope does in Flutter. It starts on what the app asked for, on its first <c>autofocus</c>, or on its first stop. It
/// gives the focus back to the stop that had it, or, when that one is gone, to the stop now at its place, as WAI-ARIA's
/// dialog pattern asks for a logical element (#1811). The realizer hands the layers to <see cref="Attach"/> and lands on
/// what <see cref="TakeRequest"/> answers.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class FocusManager
{
    private readonly bool _leavesViewAtRoot;

    /// <summary>The chain of a position that stands under no node.</summary>
    private readonly IReadOnlyList<FocusAttachment> _none = new List<FocusAttachment>();

    /// <summary>The frame's stops, in the realizer's order.</summary>
    private IReadOnlyList<TraversalStop> _stops = new List<TraversalStop>();

    /// <summary>The topmost modal scope of the frame, or null.</summary>
    private FocusScopeNode? _modal;

    /// <summary>The place of the modal scope itself, where the focus is held when it has no stop.</summary>
    private object? _modalPosition;

    /// <summary>What each open modal layer keeps, bottom to top.</summary>
    private List<LayerFocus> _layers = new();

    /// <summary>The scopes of the layers that closed since the last <see cref="TakeRequest"/>.</summary>
    private readonly List<FocusScopeNode> _closed = new();

    /// <summary>The layer that opened on top since the last <see cref="TakeRequest"/>, which the focus goes into.</summary>
    private LayerFocus? _entering;

    /// <summary>What a layer that closed gives back at the next <see cref="TakeRequest"/>.</summary>
    private LayerFocus? _giving;

    /// <summary>What the last layer to close gave back to an opener that still has the focus: when that opener leaves in
    /// a later frame (the confirm closed first, and the row went when the server answered), its place takes the focus.</summary>
    private LayerFocus? _watched;

    /// <summary>The nodes the latest frame showed, and the list the frame before it filled, taken back for the next.</summary>
    private List<FocusNode> _nodes = new();
    private List<FocusNode> _spare = new();

    private int _frame;

    /// <summary>The position that holds the focus.</summary>
    private object? _primary;

    /// <summary>The nodes the focused position stands under, outermost first.</summary>
    private IReadOnlyList<FocusAttachment> _chain;

    /// <summary>The last position that had the focus and stopped being a stop while it had it, with the chain and the
    /// place it had: a button that opens a dialog and is disabled by the same change opened it all the same (#1899).</summary>
    private object? _lost;
    private IReadOnlyList<FocusAttachment> _lostChain;
    private int _lostPlace = -1;

    /// <summary>Whether that position took text and was its node's only stop.</summary>
    private bool _lostField;

    /// <summary>The move onto the field that took the place of the one somebody was typing in, owed at the next
    /// <see cref="TakeRequest"/>.</summary>
    private FocusMove? _replaced;

    /// <summary>The node that owns the focused position.</summary>
    private FocusNode? _primaryNode;

    /// <summary>Whether the keys go elsewhere (<see cref="Suspend"/>): the manager keeps deciding from the position that
    /// has the focus, and no node answers that it has it.</summary>
    private bool _suspended;

    /// <summary>The nodes last told that they have the focus, and the one told that it owns it: the focused position's,
    /// and none while the manager is suspended.</summary>
    private IReadOnlyList<FocusAttachment> _told;
    private FocusNode? _toldOwner;

    /// <summary>What a node asked for since the last <see cref="TakeRequest"/>: the last ask wins.</summary>
    private FocusRequest? _request;

    /// <summary>The box a stop's position is drawn in, in the window's coordinates.</summary>
    private readonly Func<object, Rect> _boundsOf;

    /// <summary>The boxes measured for the move by direction being decided, by stop: each stop is measured once.</summary>
    private readonly Dictionary<int, Rect> _boxes = new();

    /// <summary>A history with no step.</summary>
    private readonly IReadOnlyList<DirectionalStep> _noSteps = new List<DirectionalStep>();

    /// <summary>The stops the moves by direction left, oldest first, each with the way it went.</summary>
    private IReadOnlyList<DirectionalStep> _steps;

    /// <summary>Where the last move by direction put the focus: the history holds only while the focus is there.</summary>
    private object? _stepsEnd;

    /// <param name="leavesViewAtRoot">Whether a walk past the outermost scope leaves the page (the web, where the
    /// browser's own Tab takes the focus out of it, as Flutter's web embedding does) instead of wrapping to the
    /// first stop (Photon).</param>
    /// <param name="boundsOf">The box the stop at a position is drawn in, in the window's coordinates, as Flutter's
    /// <c>FocusNode.rect</c> answers it: Photon's frame holds it, and the web reads the element's box. Called only
    /// while a move by direction is decided, once for each stop that decision looks at.</param>
    public FocusManager(bool leavesViewAtRoot, Func<object, Rect> boundsOf)
    {
        _leavesViewAtRoot = leavesViewAtRoot;
        _boundsOf = boundsOf;
        _chain = _none;
        _told = _none;
        _lostChain = _none;
        _steps = _noSteps;
    }

    /// <summary>A node asked for the focus, for one to leave, or for it to move, between frames: the realizer owes the
    /// manager a <see cref="TakeRequest"/> after the write that follows, and a frame for it when none is due.</summary>
    public event Action? RequestAsked;

    /// <summary>The node that owns the stop holding the focus: Flutter's <c>primaryFocus</c>. A <c>Focus</c>
    /// around several stops is one node for all of them. Null when no stop holds the focus, when none has an owner, and
    /// while the manager is suspended.</summary>
    public FocusNode? PrimaryFocus => _toldOwner;

    /// <summary>The position that holds the focus, any stop's, or null. A suspended manager keeps it: it is the stop the
    /// keys come back to.</summary>
    public object? PrimaryPosition => _primary;

    /// <summary>
    /// The keys go elsewhere: to another window, another app or the browser's own bars (#1900). Every node that has the
    /// focus answers that it has not, and hears it, as Flutter's do when its app leaves the foreground on the desktop and
    /// the web. The position keeps the focus for every decision made meanwhile: a layer that opens records it, a request
    /// moves it and an <see cref="FocusNode.Unfocus"/> gives it up.
    /// </summary>
    public void Suspend()
    {
        if (_suspended) return;
        _suspended = true;
        Tell(_none, null);
    }

    /// <summary>The keys are back: the nodes of the stop that has the focus now, the same one unless something moved it
    /// meanwhile, answer that they have it, and hear it.</summary>
    public void Resume()
    {
        if (!_suspended) return;
        _suspended = false;
        Tell(_chain, _primaryNode);
    }

    /// <summary>
    /// The frame's stops, in the order of the realizer's tree. The nodes' tree is made from their chains; a node a
    /// frame no longer shows leaves it, and a stop that held the focus and is gone leaves nothing focused, which
    /// notifies. A node shown for the first time with <c>autofocus</c> asks for the focus once, unless a stop that takes
    /// text has it inside its nearest scope and unless an ask is waiting, and of several shown together the first in the
    /// frame's order asks; a node asked for before it was shown has its ask kept now, the later of them standing. A
    /// position is compared by identity.
    /// <para>
    /// The focus is the node's and not the control's, as in Flutter, so somebody typing goes on typing when the field under
    /// their node is made another control (#2836: a field given more lines is a <c>textarea</c> where it was an
    /// <c>input</c>): the field that took its place holds the focus, no node hears that it left, and
    /// <see cref="TakeRequest"/> answers the move that lands there.
    /// </para>
    /// </summary>
    /// <param name="stops">The frame's stops. The manager reads them until the frame after it is handed over, so that
    /// frame's come in another list: what the focused stop was is read from this one when it is gone.</param>
    /// <param name="layers">The modal, open layers of the frame, bottom to top, or null for none. The last one on screen
    /// is the modal scope: the walk keeps inside it and no ask reaches a stop outside it.</param>
    public void Attach(IReadOnlyList<TraversalStop> stops, IReadOnlyList<ModalLayer>? layers = null)
    {
        KeepWhatLeaves(stops);
        _stops = stops;
        _modal = null;
        _modalPosition = null;
        if (layers != null)
        {
            foreach (var layer in layers)
            {
                if (!layer.OnScreen) continue;
                _modal = layer.Scope;
                _modalPosition = layer.Position;
            }
        }
        var modal = _modal;
        _frame++;
        var shown = _spare;
        shown.Clear();
        List<FocusNode>? wanting = null;
        foreach (var stop in stops)
        {
            FocusNode? parent = null;
            FocusScopeNode? scope = null;
            foreach (var attachment in stop.Chain)
            {
                var node = attachment.Node;
                if (!ShownThisFrame(node))
                {
                    var first = !ReferenceEquals(node.Manager, this);
                    Show(node, parent, scope, shown);
                    node.OnFocusChange = attachment.OnFocusChange;
                    if (first && attachment.Autofocus)
                    {
                        wanting ??= new List<FocusNode>();
                        wanting.Add(node);
                    }
                }
                parent = node;
                if (node is FocusScopeNode own) scope = own;
            }
        }
        if (modal != null && !ShownThisFrame(modal)) Show(modal, null, null, shown);
        foreach (var node in _nodes)
        {
            // Shown again, or shown since by another manager, whose node it is now.
            if (ShownThisFrame(node) || !ReferenceEquals(node.Manager, this)) continue;
            node.Manager = null;
            node.Parent = null;
            node.EnclosingScope = null;
            node.Children.Clear();
        }
        _spare = _nodes;
        _nodes = shown;
        // A scope forgets the child it gives the focus back to once that child is no longer in it: gone from the frame,
        // or moved under another scope. Flutter's reparenting does the same: a node that changes scope leaves its old
        // scope's focused children, and one that moves inside the same scope stays among them.
        foreach (var node in shown)
            if (node is FocusScopeNode scope && scope.FocusedChild is { } child && !ReferenceEquals(child.EnclosingScope, scope))
                scope.FocusedChild = null;

        // A stop that held the focus and is gone leaves nothing focused, but for a field another one took the place of.
        if (_primary != null && IndexOfStop(_primary) < 0 && !IsModalPosition(_primary))
        {
            _replaced = InPlaceOfTheField();
            _primary = _replaced is { } moved ? moved.To : null;
            ForgetSteps();
        }
        Settle(ChainOf(_primary));
        CompareLayers(layers);
        if (layers != null)
        {
            foreach (var layer in layers)
                if (LayerOf(layer.Scope) is { } kept) kept.OnScreen = layer.OnScreen;
        }

        // The ask of a node that was not shown yet, the later of them standing against one made since.
        FocusRequest? pending = null;
        foreach (var node in shown)
        {
            if (node.PendingAsk <= 0) continue;
            if (pending == null || node.PendingAsk > pending.Ticket)
                pending = new FocusRequest(FocusRequestKind.Focus, node, node.PendingAsk);
            node.PendingAsk = 0;
        }
        if (pending != null && (_request == null || pending.Ticket > _request.Ticket)) _request = pending;

        if (wanting == null) return;
        foreach (var node in wanting) KeepForItsLayer(node);

        // Autofocus asks only while nothing else has, and the first of the positions shown now takes it, in the frame's
        // order, of those whose ask would land: Flutter's "the first one added to the tree will get focus", and the
        // browser's own autofocus. One that may not take the focus, or stands behind the modal scope, is passed over, and
        // so is one that would take it from somebody typing.
        if (_request != null) return;
        foreach (var node in wanting)
        {
            if (TextIsTakenIn(node.EnclosingScope) || Landing(node) < 0) continue;
            _request = new FocusRequest(FocusRequestKind.Focus, node, 0);
            return;
        }
    }

    /// <summary>
    /// The target moved the focus onto <paramref name="position"/>, or took it away (null): the manager adopts it,
    /// and every node whose <see cref="FocusNode.HasFocus"/> or <see cref="FocusNode.HasPrimaryFocus"/> changed
    /// raises <see cref="FocusNode.Changed"/> and calls its <c>onFocusChange</c> when <c>HasFocus</c> did, outermost
    /// first, whatever moved it: Tab, a press, a request, the browser, or the focused control leaving the tree.
    /// A position that is no stop of the frame holds the focus under no node.
    /// </summary>
    public void Focused(object? position)
    {
        // The field somebody was typing in is gone and the one in its place is not landed on yet: that one has the focus.
        if (position == null && _replaced is { } moved) position = moved.To;
        _primary = position;
        // The history is of moves by direction with nothing between them: a focus reported anywhere else ends it, so
        // coming back to where the last one landed does not bring it back.
        if (!ReferenceEquals(position, _stepsEnd)) ForgetSteps();
        var chain = ChainOf(position);
        RecordOpeners(position, chain);
        // Another stop has the focus: the one that lost it opens nothing more.
        if (IndexOfStop(position) >= 0) _lost = null;
        // The opener is watched while it has the focus: any other move ends that, and the focus going nowhere does too
        // unless it went because the opener left.
        if (_watched != null && !ReferenceEquals(position, _watched.Opener) && (position != null || IndexOfStop(_watched.Opener) >= 0))
            _watched = null;
        Settle(chain);
    }

    /// <summary>
    /// Where Tab (<paramref name="forward"/>) or Shift+Tab lands, from the stop that holds the focus. It decides and
    /// moves nothing: the realizer lands on the answer and reports it with <see cref="Focused"/>. When the answer
    /// leaves the page the browser's own Tab does it, and nothing is landed on.
    /// </summary>
    public FocusMove Traverse(bool forward) => TraverseFrom(_primary, forward);

    /// <summary>
    /// Whether Tab and Shift+Tab can land on <paramref name="position"/>: a stop of the frame whose owner may take the
    /// focus and does not skip traversal, under the modal scope when one is up. A realizer that lets the platform's own
    /// Tab run (the web, at the page's edges and when nothing holds the focus) holds every other control out of that
    /// key, so the platform lands only where this walk would.
    /// </summary>
    public bool Walks(object? position)
    {
        var at = IndexOfStop(position);
        return at >= 0 && InModal(at) && Traversable(at);
    }

    /// <summary>The walk of <see cref="Traverse"/> from <paramref name="from"/> instead of the focus.</summary>
    private FocusMove TraverseFrom(object? from, bool forward)
    {
        var at = IndexOfStop(from);
        FocusScopeNode? scope = at >= 0 ? InnermostScope(_stops[at].Chain) : null;
        var entering = at < 0;
        if (_modal != null && (at < 0 || !Under(at, _modal)))
        {
            scope = _modal;
            entering = true;
        }
        if (entering)
        {
            var enter = forward ? NextTraversable(scope, -1) : PreviousTraversable(scope, _stops.Count);
            if (enter >= 0) return new FocusMove(_stops[enter].Position, false, true);
            // A modal scope with no stop holds the keyboard: nothing behind it takes it.
            return new FocusMove(scope != null && ReferenceEquals(scope, _modal) ? _modalPosition : null, false, true);
        }
        var next = forward ? NextTraversable(scope, at) : PreviousTraversable(scope, at);
        if (next >= 0) return new FocusMove(_stops[next].Position, false, true);
        return PastEdge(scope, forward ? LastUnder(scope) : FirstUnder(scope), forward, from, at);
    }

    /// <summary>
    /// The move that what a node asked for since the last call comes to, once: the last ask wins. A node's ask for
    /// the focus lands on its first stop that may take it, behind no modal scope; a scope's on its
    /// <see cref="FocusScopeNode.FocusedChild"/>, or its first traversable stop. An unfocus is a move to no stop.
    /// A node that cannot be found, one that may not take the focus, one behind the modal scope, a move that leaves
    /// the page and a move that ends where it began are no move at all.
    /// <para>
    /// A modal layer moves the focus too (#1899), and an ask that comes to a move stands before it: into a layer that
    /// opened, the ask says where it starts, and beside a layer that closed, it says where the focus goes instead of back.
    /// Null when nothing moves.
    /// </para>
    /// </summary>
    public FocusMove? TakeRequest()
    {
        var entering = _entering;
        var giving = _giving;
        var replaced = _replaced;
        _entering = null;
        _giving = null;
        _replaced = null;
        // One layer took the place of another (a wizard's next step): it gives the focus back where that one would, a field
        // in it having taken the focus already or not. Of several that opened, the lowest does: the others stand over it.
        var owed = giving;
        foreach (var layer in _layers)
        {
            if (layer.Placed) continue;
            layer.Placed = true;
            if (owed == null || layer.Opener != null) continue;
            layer.TakeOver(owed);
            owed = null;
        }
        var asked = TakeAsk();
        var move = asked;
        if (entering != null && ReferenceEquals(entering.Scope, _modal) && !FocusIsInside(_modal))
        {
            if (asked is { } start && start.To != null) entering.Start = start.To;
            move = EnterLayer();
        }
        else if (asked == null && giving != null) move = GivenBack(giving);
        // What had the focus in a layer that closed has no place any more, counted as it was among that layer's stops. The
        // layers it still stands in are its own.
        if (IsInAClosedLayer(_lostChain)) _lostPlace = -1;
        _closed.Clear();
        return move ?? replaced;
    }

    /// <summary>
    /// Where the focus goes into the modal layer on top (#1899), or null when it is inside already or no layer is shown:
    /// the stop an ask of the app chose as the layer opened, else the autofocus another layer stood over when it was
    /// shown, else the scope's focused child, else its first traversable stop, else the layer's own position. A realizer
    /// asks it again when it lands after the pass that opened the layer, and when the focus landed behind the layer by a
    /// way the walk does not take.
    /// </summary>
    public FocusMove? EnterLayer()
    {
        if (_modal == null || FocusIsInside(_modal)) return null;
        var layer = LayerOf(_modal);
        var at = IndexOfStop(layer?.Start);
        if (at >= 0 && (!InModal(at) || !Requestable(at))) at = -1;
        if (at < 0 && layer?.Autofocus is { } asked) at = Landing(asked);
        if (at < 0) at = Landing(_modal);
        if (at >= 0) return new FocusMove(_stops[at].Position, false, true, true);
        return _primary == null && _modalPosition == null ? null : new FocusMove(_modalPosition, false, true, true);
    }

    /// <summary>
    /// Whether a modal layer is open, or an opener it gave the focus back to is watched (#1899): a realizer that reads its
    /// stops only when something may need them reads them on every pass meanwhile.
    /// </summary>
    public bool KeepsAnOpener => _layers.Count > 0 || _giving != null || _watched != null;

    /// <summary>
    /// The positions a layer may give the focus back to (#1899). A realizer whose stops are only what Tab reaches adds
    /// each of them that can still take the focus, as it adds the one that has it: a cell of a roving grid opens a dialog
    /// and Tab does not reach it.
    /// </summary>
    public IReadOnlyList<object> Openers
    {
        get
        {
            var openers = new List<object>();
            foreach (var layer in _layers)
                if (layer.Opener != null) openers.Add(layer.Opener);
            if (_giving != null && _giving.Opener != null) openers.Add(_giving.Opener);
            if (_watched != null && _watched.Opener != null) openers.Add(_watched.Opener);
            return openers;
        }
    }

    /// <summary>What <see cref="LayerFocus"/> the open layer of <paramref name="scope"/> keeps, or null.</summary>
    private LayerFocus? LayerOf(FocusScopeNode scope)
    {
        foreach (var layer in _layers)
            if (ReferenceEquals(layer.Scope, scope)) return layer;
        return null;
    }

    /// <summary>
    /// The layers of the frame against the ones before it: which opened, which closed, and what the closed ones give back.
    /// Of several that closed together the lowest whose opener can take the focus gives it, or the lowest of all. A layer
    /// whose opener stood in one that closed takes over that one's opener, and so on down to a layer still open or to the
    /// page, since every opener on the way went with its layer. A frame whose layers are the last one's, nearly every
    /// frame, changes nothing here.
    /// </summary>
    private void CompareLayers(IReadOnlyList<ModalLayer>? layers)
    {
        if (_watched != null && IndexOfStop(_watched.Opener) < 0)
        {
            _giving = _watched;
            _watched = null;
        }
        if (SameLayers(layers)) return;
        var open = new List<LayerFocus>();
        if (layers != null)
        {
            foreach (var layer in layers)
            {
                var known = LayerOf(layer.Scope);
                if (known == null)
                {
                    known = new LayerFocus(layer.Scope);
                    // A layer opens anew: it does not start where the focus was when it was last open.
                    layer.Scope.FocusedChild = null;
                    if (ReferenceEquals(layer.Scope, _modal)) _entering = known;
                }
                open.Add(known);
            }
        }
        foreach (var layer in _layers)
        {
            while (LeftBy(layer.Beneath, open) is { } closed) layer.TakeOver(closed);
        }
        LayerFocus? giving = null;
        foreach (var layer in _layers)
        {
            if (open.Contains(layer)) continue;
            _closed.Add(layer.Scope);
            if (giving == null || (!TakesItBack(giving) && TakesItBack(layer))) giving = layer;
        }
        if (giving != null)
        {
            _giving = giving;
            _watched = null;
        }
        _layers = open;
    }

    /// <summary>What the layer of <paramref name="scope"/> keeps when it is one of the last frame's and none of
    /// <paramref name="open"/>, or null.</summary>
    private LayerFocus? LeftBy(FocusScopeNode? scope, IReadOnlyList<LayerFocus> open)
    {
        var layer = scope == null ? null : LayerOf(scope);
        return layer == null || open.Contains(layer) ? null : layer;
    }

    /// <summary>
    /// Keeps the autofocus of <paramref name="node"/> for the layer it stands in, when another one stands over that layer
    /// (#1899): the ask is made once, as the node is shown, and nothing behind the modal scope takes the focus then. The
    /// layer starts there once it is the one on top, unless the focus has been in it, as a scope with a focused child asks
    /// for nothing. The first of the layer's asks.
    /// </summary>
    private void KeepForItsLayer(FocusNode node)
    {
        var scope = node.EnclosingScope;
        while (scope != null && LayerOf(scope) == null) scope = scope.EnclosingScope;
        if (scope == null || ReferenceEquals(scope, _modal)) return;
        var layer = LayerOf(scope);
        if (layer != null && !layer.Entered) layer.Autofocus ??= node;
    }

    /// <summary>Whether the layers handed over are the ones kept, in order.</summary>
    private bool SameLayers(IReadOnlyList<ModalLayer>? layers)
    {
        var count = layers == null ? 0 : layers.Count;
        if (count != _layers.Count) return false;
        for (var i = 0; i < count; i++)
            if (!ReferenceEquals(layers![i].Scope, _layers[i].Scope)) return false;
        return true;
    }

    /// <summary>Whether the opener <paramref name="layer"/> recorded is a stop the focus may go back to.</summary>
    private bool TakesItBack(LayerFocus layer)
    {
        var at = IndexOfStop(layer.Opener);
        return at >= 0 && InModal(at) && Requestable(at);
    }

    /// <summary>
    /// The first report after a layer opened says what had the focus then: the opener, when it is outside the layer, with
    /// its place among the stops Tab reaches beneath the layers that opened with this one. A focus inside the layer on top
    /// ends the asks for where it starts.
    /// </summary>
    private void RecordOpeners(object? position, IReadOnlyList<FocusAttachment> chain)
    {
        foreach (var layer in _layers)
            if (ReferenceEquals(layer.Scope, _modal) && Contains(chain, layer.Scope)) layer.Enter();
        // A realizer reports a control that has the focus and may not take it now as a place that is no stop: what it was
        // while it was one stands for it.
        var lost = position != null && ReferenceEquals(position, _lost) && IndexOfStop(position) < 0;
        var from = lost ? _lostChain : chain;
        FocusScopeNode? beneath = null;
        foreach (var layer in _layers)
            if (layer.Recorded && Contains(from, layer.Scope)) beneath = layer.Scope;
        // A control of a layer that closed in this frame is on its way out: it opened nothing that can go back to it.
        var opener = IsInAClosedLayer(from) ? null : position;
        foreach (var layer in _layers)
        {
            if (layer.Recorded) continue;
            layer.Recorded = true;
            if (opener == null || Contains(from, layer.Scope)) continue;
            layer.Opener = opener;
            layer.Beneath = beneath;
            layer.Place = lost ? _lostPlace : PlaceOf(opener, from, beneath);
        }
    }

    /// <summary>Keeps what the focused position was when <paramref name="stops"/>, the frame's, no longer hold it: its
    /// chain, and its place among the stops of the frame before, which <see cref="Attach"/> is about to forget.</summary>
    private void KeepWhatLeaves(IReadOnlyList<TraversalStop> stops)
    {
        if (_primary == null || IndexOfStop(_primary) < 0) return;
        foreach (var stop in stops)
            if (ReferenceEquals(stop.Position, _primary)) return;
        FocusScopeNode? beneath = null;
        foreach (var layer in _layers)
            if (Contains(_chain, layer.Scope)) beneath = layer.Scope;
        _lost = _primary;
        _lostChain = _chain;
        _lostPlace = PlaceOf(_primary, _chain, beneath);
        _lostField = _stops[IndexOfStop(_primary)].TakesText && OnlyStopOf(_primaryNode) >= 0;
    }

    /// <summary>The one stop <paramref name="node"/> owns in the frame, or -1 when it owns none or several.</summary>
    private int OnlyStopOf(FocusNode? node)
    {
        var only = -1;
        if (node == null) return only;
        for (var i = 0; i < _stops.Count; i++)
        {
            if (!ReferenceEquals(OwnerOf(_stops[i].Chain), node)) continue;
            if (only >= 0) return -1;
            only = i;
        }
        return only;
    }

    /// <summary>The move onto the field now under the node of the field that had the focus and is gone, when each is that
    /// node's only stop and the focus may go there, or null.</summary>
    private FocusMove? InPlaceOfTheField()
    {
        var at = _lostField ? OnlyStopOf(_primaryNode) : -1;
        if (at < 0 || !_stops[at].TakesText || !InModal(at) || !Requestable(at)) return null;
        return new FocusMove(_stops[at].Position, false, false, false, null, _primary);
    }

    /// <summary>How many stops Tab reaches under <paramref name="beneath"/> come before <paramref name="position"/>, or -1
    /// when it is no stop. A stop of a layer the position does not stand in (<paramref name="chain"/>) is not counted: a
    /// layer drawn before its opener goes when it closes.</summary>
    private int PlaceOf(object position, IReadOnlyList<FocusAttachment> chain, FocusScopeNode? beneath)
    {
        var at = IndexOfStop(position);
        if (at < 0) return -1;
        var place = 0;
        for (var i = 0; i < at; i++)
            if (Under(i, beneath) && Traversable(i) && !InALayerOutside(i, chain)) place++;
        return place;
    }

    /// <summary>Whether the stop stands in an open layer that <paramref name="chain"/> does not.</summary>
    private bool InALayerOutside(int stop, IReadOnlyList<FocusAttachment> chain)
    {
        foreach (var layer in _layers)
            if (Contains(_stops[stop].Chain, layer.Scope) && !Contains(chain, layer.Scope)) return true;
        return false;
    }

    /// <summary>Whether <paramref name="chain"/> stands in a layer that closed since the last <see cref="TakeRequest"/>:
    /// one a realizer still draws while it leaves.</summary>
    private bool IsInAClosedLayer(IReadOnlyList<FocusAttachment> chain)
    {
        foreach (var scope in _closed)
            if (Contains(chain, scope)) return true;
        return false;
    }

    /// <summary>
    /// The focus a layer that closed gives back: to its opener, or to the stop now at the opener's place among those of
    /// the layer it stood in, or of the page, the last one when it was the last. None when the focus is on a stop outside
    /// every layer that closed, where something else put it (#1185). With nothing to give, when nothing had the focus as
    /// the layer opened, and when the opener stood behind the layer now on top (a place counted among other stops is some
    /// control of that layer's, its destructive action as well as any), the focus goes into the layer still open, where
    /// that one starts, and nowhere when there is none. A layer still open that the window hid since holds nothing a person
    /// can use: one opened from it gives the focus back where the hidden one would.
    /// </summary>
    private FocusMove? GivenBack(LayerFocus layer)
    {
        if (_primary != null && !IsInAClosedLayer(_chain)) return null;
        if (layer.Opener == null) return EnterLayer();
        if (TakesItBack(layer))
        {
            _watched = layer;
            return new FocusMove(layer.Opener, false, true, false, layer.Opener);
        }
        if (layer.Place < 0 || !ReferenceEquals(layer.Beneath, _modal))
            return HiddenLayerOf(layer.Beneath) is { } hidden ? GivenBack(hidden) : EnterLayer();
        var last = -1;
        var place = 0;
        for (var i = 0; i < _stops.Count && place <= layer.Place; i++)
        {
            // A layer a realizer still draws while it leaves takes no focus back.
            if (!InModal(i) || !Traversable(i) || IsInAClosedLayer(_stops[i].Chain)) continue;
            last = i;
            place++;
        }
        return last < 0 ? EnterLayer() : new FocusMove(_stops[last].Position, false, true, false, layer.Opener);
    }

    /// <summary>What is kept of the open layer of <paramref name="scope"/>, when it is not on screen.</summary>
    private LayerFocus? HiddenLayerOf(FocusScopeNode? scope)
    {
        var layer = scope == null ? null : LayerOf(scope);
        return layer == null || layer.OnScreen ? null : layer;
    }

    /// <summary>What a node asked for, as a move on the frame as it stands, or null for none.</summary>
    private FocusMove? TakeAsk()
    {
        var request = _request;
        _request = null;
        if (request == null) return null;
        if (request.Kind != FocusRequestKind.Direction) return MoveOf(request);
        // A move by direction leaves its history when it is applied, never when it is only asked about.
        var directed = DirectedBy(request);
        var made = Settled(directed.Move);
        _steps = directed.Steps;
        _stepsEnd = made is { } landing ? landing.To : _primary;
        return made;
    }

    /// <summary>The move <paramref name="request"/> comes to on the frame as it stands, or null for none.</summary>
    private FocusMove? MoveOf(FocusRequest request)
    {
        if (request.Kind == FocusRequestKind.Unfocus)
            return Holds(request.Node) ? new FocusMove(null, false, false) : null;
        if (request.Kind == FocusRequestKind.Focus)
        {
            // A press may have put somebody in a field of its scope since the frame that asked.
            if (request.Ticket == 0 && TextIsTakenIn(request.Node.EnclosingScope)) return null;
            var at = Landing(request.Node);
            if (at < 0) return null;
            var position = _stops[at].Position;
            return ReferenceEquals(position, _primary) ? null : new FocusMove(position, false, false);
        }
        if (request.Kind == FocusRequestKind.Direction) return Settled(DirectedBy(request).Move);
        var move = TraverseFrom(request.Chained ? request.From : _primary, request.Kind == FocusRequestKind.Next);
        if (move.LeavesView) return null;
        return Settled(move);
    }

    /// <summary>A walk's answer as a move to apply: none where it lands on the focus, and a clear only when something
    /// holds the focus.</summary>
    private FocusMove? Settled(FocusMove move)
    {
        if (move.To == null) return _primary == null ? null : move;
        return ReferenceEquals(move.To, _primary) ? null : move;
    }

    /// <summary>Whether the ask waiting for the next write is <paramref name="node"/>'s ask for the focus: Flutter's
    /// <c>_markedForFocus</c>, which an <see cref="FocusNode.Unfocus"/> before the write cancels.</summary>
    internal bool Requests(FocusNode node) =>
        _request != null && _request.Kind == FocusRequestKind.Focus && ReferenceEquals(_request.Node, node);

    /// <summary>Whether a stop under <paramref name="node"/> has the focus, told or not: a node of a suspended manager
    /// answers <see cref="FocusNode.HasFocus"/> false and can still give it up.</summary>
    internal bool Holds(FocusNode node) => Contains(_chain, node);

    /// <summary>A node asked, and the later ask stands.</summary>
    internal void Ask(FocusRequest request)
    {
        _request = request;
        RequestAsked?.Invoke();
    }

    /// <summary>
    /// <see cref="FocusNode.NextFocus"/> and <see cref="FocusNode.PreviousFocus"/>: the walk is asked now for its answer
    /// and again after the write that follows, for its move. A walk asked while an earlier ask has not landed goes on
    /// from where that one lands, as Flutter's does: Flutter applies an ask in a microtask, so by the next key its
    /// <c>primaryFocus</c> is already the node asked for, where an ask here waits for the write. Four arrows pressed
    /// before one write move four stops, as four Tabs do.
    /// </summary>
    internal bool AskToMove(FocusNode node, bool forward)
    {
        var chained = _request != null;
        var from = chained ? Lands(_request!) : _primary;
        var move = TraverseFrom(from, forward);
        // A walk that would leave the page moves nothing and asks nothing, as Flutter's nextFocus that finds no node
        // changes nothing: an ask still waiting for the write keeps its place.
        if (move.LeavesView) return false;
        Ask(new FocusRequest(forward ? FocusRequestKind.Next : FocusRequestKind.Previous, node, FocusNode.NextAsk(),
            chained, from));
        return move.To != null && !ReferenceEquals(move.To, from);
    }

    /// <summary>Where the focus is once <paramref name="request"/> lands: where its move goes, or where the focus is
    /// when it comes to no move.</summary>
    private object? Lands(FocusRequest request) => MoveOf(request) is { } move ? move.To : _primary;

    /// <summary>
    /// <see cref="FocusNode.FocusInDirection"/>: the move is decided now for its answer and again after the write that
    /// follows, for the move, as <see cref="AskToMove"/>'s walk is. One asked while an earlier ask has not landed goes
    /// on from where that one lands, with the history it leaves.
    /// </summary>
    internal bool AskInDirection(FocusNode node, TraversalDirection direction)
    {
        var chained = _request != null;
        var from = chained ? Lands(_request!) : _primary;
        var steps = chained ? StepsAfter(_request!) : CurrentSteps();
        var move = Directed(from, direction, steps).Move;
        Ask(new FocusRequest(FocusRequestKind.Direction, node, FocusNode.NextAsk(), chained, from, direction, steps));
        return move.To != null && !ReferenceEquals(move.To, from);
    }

    /// <summary>The history starts again: something other than a move by direction moved the focus.</summary>
    private void ForgetSteps()
    {
        _steps = _noSteps;
        _stepsEnd = null;
    }

    /// <summary>The history as the focus stands: the steps, while the focus is where the last move by direction put
    /// it, and none once anything else moved it, or when the target refused that landing.</summary>
    private IReadOnlyList<DirectionalStep> CurrentSteps() =>
        _primary != null && ReferenceEquals(_primary, _stepsEnd) ? _steps : _noSteps;

    /// <summary>The history once <paramref name="request"/> lands: the one a move by direction leaves, and for any
    /// other ask none, unless it moves nothing.</summary>
    private IReadOnlyList<DirectionalStep> StepsAfter(FocusRequest request)
    {
        if (request.Kind == FocusRequestKind.Direction) return DirectedBy(request).Steps;
        return MoveOf(request) == null ? CurrentSteps() : _noSteps;
    }

    /// <summary>The move by direction a node asked for: from where the ask before it lands, with the history that one
    /// leaves, when it was chained; from the focus as it stands otherwise.</summary>
    private (FocusMove Move, IReadOnlyList<DirectionalStep> Steps) DirectedBy(FocusRequest request) =>
        request.Chained
            ? Directed(request.From, request.Direction, request.Steps ?? _noSteps)
            : Directed(_primary, request.Direction, CurrentSteps());

    /// <summary>
    /// Where a move by direction from <paramref name="from"/> lands, and the history it leaves, from the history
    /// <paramref name="steps"/> it starts with: Flutter's <c>inDirection</c>. It decides and moves nothing, and a move
    /// that finds nowhere to go lands where it started.
    /// <para>
    /// The scope is the innermost one around the focused stop, or the modal scope when the focus is outside it. With no
    /// stop focused there, the first one that way enters. A move the other way on the same axis than the history's goes
    /// back to the stop the last move left; a move on the other axis forgets the history. Otherwise the search decides,
    /// and the stop the move leaves joins the history; past the scope's last stop that way, its directional edge does.
    /// </para>
    /// </summary>
    private (FocusMove Move, IReadOnlyList<DirectionalStep> Steps) Directed(object? from, TraversalDirection direction,
        IReadOnlyList<DirectionalStep> steps)
    {
        _boxes.Clear();
        var at = IndexOfStop(from);
        FocusScopeNode? scope = at >= 0 ? InnermostScope(_stops[at].Chain) : null;
        if (_modal != null && (at < 0 || !Under(at, _modal)))
        {
            scope = _modal;
            at = -1;
        }
        if (at < 0)
        {
            var first = FirstInDirection(scope, direction);
            return (first >= 0 ? Walked(first) : new FocusMove(from, false, true), _noSteps);
        }
        if (steps.Count > 0 && steps[0].Direction != direction)
        {
            if (Vertical(steps[0].Direction) == Vertical(direction))
            {
                // The way back, unless the stop the last move left is gone, may no longer take the keyboard, or is drawn
                // on the other side now, a list having sorted: then the search decides, as Flutter's does for a node that
                // left the tree, so Up never goes down.
                var back = IndexOfStop(steps[steps.Count - 1].Position);
                if (back >= 0 && back != at && Candidate(back, scope) && Towards(Box(back).Center, Box(at).Center, direction))
                    return (Walked(back), Without(steps));
            }
            steps = _noSteps;
        }
        var found = Search(at, scope, direction, true);
        if (found >= 0) return (Walked(found), With(steps, _stops[at].Position, direction));
        return PastDirectionalEdge(scope, at, direction, from, steps);
    }

    /// <summary>
    /// A move by direction that found no stop of <paramref name="scope"/> that way, from the stop at <paramref name="at"/>:
    /// what the scope's directional edge makes of it, Flutter's <c>_onEdgeForDirection</c>. The page's edge, and a
    /// <see cref="TraversalEdgeBehavior.Stop"/>, keep the focus and the history. A move past the edge starts the history
    /// again, so a wrap is not undone by retracing a path the focus has left, which Flutter's would do.
    /// </summary>
    private (FocusMove Move, IReadOnlyList<DirectionalStep> Steps) PastDirectionalEdge(FocusScopeNode? scope, int at,
        TraversalDirection direction, object? from, IReadOnlyList<DirectionalStep> steps)
    {
        if (scope == null) return (new FocusMove(from, false, true), steps);
        var behavior = scope.DirectionalTraversalEdgeBehavior;
        // A modal scope is the end of the walk: with no scope around it to go on in, a parent-scope edge wraps, as
        // Flutter's falls back to a closed loop where there is no parent.
        if (ReferenceEquals(scope, _modal) && behavior == TraversalEdgeBehavior.ParentScope)
            behavior = TraversalEdgeBehavior.ClosedLoop;
        if (behavior == TraversalEdgeBehavior.Stop) return (new FocusMove(from, false, true), steps);
        if (behavior == TraversalEdgeBehavior.ClosedLoop)
        {
            var wrapped = Search(at, scope, direction, false);
            return wrapped >= 0 ? (Walked(wrapped), _noSteps) : (new FocusMove(from, false, true), steps);
        }
        var outer = ScopeOutside(_stops[at].Chain, scope);
        var found = Search(at, outer, direction, true);
        if (found >= 0) return (Walked(found), _noSteps);
        return PastDirectionalEdge(outer, at, direction, from, steps);
    }

    /// <summary>
    /// The stop a move by direction lands on among the traversable stops under <paramref name="scope"/>, from the stop
    /// at <paramref name="at"/>, or -1: Flutter's <c>_findNextFocusInDirection</c>. Going <paramref name="forward"/>, a
    /// candidate's centre lies past the stop's edge that way and the nearest wins; the other way, a closed loop's wrap,
    /// it lies on this side of that edge and the farthest wins. A stop drawn in the very box of the focused one is no
    /// candidate. The candidates in the stop's band (its column going up or down, its row going left or right) win, by
    /// the centres' distance along the direction and then across it; with none in the band, the one whose nearer edge
    /// is closest across the direction wins, then the nearest along it. Every order is stable, so equal distances keep
    /// the frame's order, as Flutter's merge sort keeps its own.
    /// </summary>
    private int Search(int at, FocusScopeNode? scope, TraversalDirection direction, bool forward)
    {
        var target = Box(at);
        var centre = target.Center;
        var vertical = Vertical(direction);
        var eligible = new List<int>();
        foreach (var stop in Candidates(scope))
            if (stop != at && !SameBox(Box(stop), target) && Past(Box(stop), target, direction, forward)) eligible.Add(stop);
        if (eligible.Count == 0) return -1;
        Sort(eligible, (a, b) => vertical ? Compare(Box(a).Center.Y, Box(b).Center.Y) : Compare(Box(a).Center.X, Box(b).Center.X));
        if (direction == TraversalDirection.Up || direction == TraversalDirection.Left) Reverse(eligible);
        var inBand = new List<int>();
        for (var i = 0; i < eligible.Count; i++)
            if (InBand(Box(eligible[i]), target, vertical)) inBand.Add(eligible[i]);
        if (inBand.Count > 0)
        {
            Sort(inBand, (a, b) => Nearer(Box(a).Center, Box(b).Center, centre, vertical));
            return forward ? inBand[0] : inBand[inBand.Count - 1];
        }
        Sort(eligible, (a, b) => NearerEdge(Box(a), Box(b), centre, vertical));
        return forward ? eligible[0] : eligible[eligible.Count - 1];
    }

    /// <summary>The traversable stop a move by direction enters at when no stop of <paramref name="scope"/> has the
    /// focus, or -1: Flutter's <c>findFirstFocusInDirection</c>, the topmost going down, the bottom-most going up, the
    /// leftmost going right and the rightmost going left, the first in the frame's order of those that tie.</summary>
    private int FirstInDirection(FocusScopeNode? scope, TraversalDirection direction)
    {
        var stops = Candidates(scope);
        if (stops.Count == 0) return -1;
        Sort(stops, (a, b) => Compare(Entry(Box(a), direction), Entry(Box(b), direction)));
        return stops[0];
    }

    /// <summary>How far along <paramref name="direction"/> the edge of <paramref name="box"/> that a move entering that
    /// way meets lies: the least is met first.</summary>
    private static float Entry(Rect box, TraversalDirection direction)
    {
        if (direction == TraversalDirection.Down) return box.Top;
        if (direction == TraversalDirection.Up) return -box.Bottom;
        if (direction == TraversalDirection.Right) return box.Left;
        return -box.Right;
    }

    /// <summary>The stops of <paramref name="scope"/> a move by direction may land on, in the frame's order.</summary>
    private List<int> Candidates(FocusScopeNode? scope)
    {
        var stops = new List<int>();
        for (var i = 0; i < _stops.Count; i++)
            if (Candidate(i, scope)) stops.Add(i);
        return stops;
    }

    /// <summary>Whether a move by direction may land on the stop: one Tab reaches in the scope, drawn in a box. A
    /// control a page hides answers an empty one, at the window's corner, and is nowhere a direction leads.</summary>
    private bool Candidate(int stop, FocusScopeNode? scope) =>
        Under(stop, scope) && InModal(stop) && Traversable(stop) && !Box(stop).IsEmpty;

    /// <summary>The box of the stop at <paramref name="stop"/>, measured once for the decision being made.</summary>
    private Rect Box(int stop)
    {
        if (_boxes.TryGetValue(stop, out var known)) return known;
        var box = _boundsOf(_stops[stop].Position);
        _boxes[stop] = box;
        return box;
    }

    /// <summary>A walk's landing on the stop at <paramref name="stop"/>, which a move by direction brings into view.</summary>
    private FocusMove Walked(int stop) => new(_stops[stop].Position, false, true);

    private static bool Vertical(TraversalDirection direction) =>
        direction == TraversalDirection.Up || direction == TraversalDirection.Down;

    /// <summary>Whether <paramref name="centre"/> lies on the <paramref name="direction"/> side of
    /// <paramref name="from"/>.</summary>
    private static bool Towards(Point centre, Point from, TraversalDirection direction)
    {
        if (direction == TraversalDirection.Up) return centre.Y < from.Y;
        if (direction == TraversalDirection.Down) return centre.Y > from.Y;
        if (direction == TraversalDirection.Left) return centre.X < from.X;
        return centre.X > from.X;
    }

    /// <summary>Whether <paramref name="box"/>'s centre lies past <paramref name="target"/>'s edge in
    /// <paramref name="direction"/> (going forward), or on this side of it (going back): Flutter's
    /// <c>_sortAndFilterVertically</c> and <c>_sortAndFilterHorizontally</c>.</summary>
    private static bool Past(Rect box, Rect target, TraversalDirection direction, bool forward)
    {
        var centre = box.Center;
        if (direction == TraversalDirection.Up) return forward ? centre.Y <= target.Top : centre.Y >= target.Top;
        if (direction == TraversalDirection.Down) return forward ? centre.Y >= target.Bottom : centre.Y <= target.Bottom;
        if (direction == TraversalDirection.Left) return forward ? centre.X <= target.Left : centre.X >= target.Left;
        return forward ? centre.X >= target.Right : centre.X <= target.Right;
    }

    /// <summary>Whether <paramref name="box"/> overlaps <paramref name="target"/>'s band, its column for a vertical
    /// move and its row for a horizontal one: Flutter's <c>!node.rect.intersect(band).isEmpty</c>, the band running
    /// without end along the move.</summary>
    private static bool InBand(Rect box, Rect target, bool vertical) => vertical
        ? Math.Max(box.Left, target.Left) < Math.Min(box.Right, target.Right) && box.Top < box.Bottom
        : Math.Max(box.Top, target.Top) < Math.Min(box.Bottom, target.Bottom) && box.Left < box.Right;

    /// <summary>Which of two centres is nearer <paramref name="centre"/> along the move, then across it: Flutter's
    /// <c>_sortByDistancePreferVertical</c> and <c>_sortByDistancePreferHorizontal</c>.</summary>
    private static int Nearer(Point a, Point b, Point centre, bool vertical)
    {
        var dy = Compare(MathF.Abs(a.Y - centre.Y), MathF.Abs(b.Y - centre.Y));
        var dx = Compare(MathF.Abs(a.X - centre.X), MathF.Abs(b.X - centre.X));
        if (vertical) return dy != 0 ? dy : dx;
        return dx != 0 ? dx : dy;
    }

    /// <summary>Which of two boxes has the edge nearer <paramref name="centre"/> across the move, then the centre nearer
    /// along it: Flutter's <c>_sortClosestEdgesByDistancePreferHorizontal</c> and
    /// <c>_sortClosestEdgesByDistancePreferVertical</c>.</summary>
    private static int NearerEdge(Rect a, Rect b, Point centre, bool vertical)
    {
        if (vertical)
        {
            var across = Compare(EdgeGap(a.Left, a.Right, centre.X), EdgeGap(b.Left, b.Right, centre.X));
            return across != 0 ? across : Compare(MathF.Abs(a.Center.Y - centre.Y), MathF.Abs(b.Center.Y - centre.Y));
        }
        var acrossRows = Compare(EdgeGap(a.Top, a.Bottom, centre.Y), EdgeGap(b.Top, b.Bottom, centre.Y));
        return acrossRows != 0 ? acrossRows : Compare(MathF.Abs(a.Center.X - centre.X), MathF.Abs(b.Center.X - centre.X));
    }

    /// <summary>How far the nearer of two edges, <paramref name="start"/> and <paramref name="end"/>, lies from
    /// <paramref name="at"/>, the end winning a tie as Flutter's does.</summary>
    private static float EdgeGap(float start, float end, float at)
    {
        var edge = MathF.Abs(start - at) < MathF.Abs(end - at) ? start : end;
        return MathF.Abs(edge - at);
    }

    private static int Compare(float a, float b) => a < b ? -1 : a > b ? 1 : 0;

    /// <summary>Whether two boxes are the same box, Flutter's <c>node.rect != target</c>.</summary>
    private static bool SameBox(Rect a, Rect b) => a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height;

    /// <summary>Sorts <paramref name="stops"/> by <paramref name="compare"/>, keeping the order of the ones it finds
    /// equal: an insertion sort, the same on both targets, where a language's own sort need not be stable.</summary>
    private static void Sort(List<int> stops, Func<int, int, int> compare)
    {
        for (var i = 1; i < stops.Count; i++)
        {
            var moving = stops[i];
            var j = i - 1;
            while (j >= 0 && compare(stops[j], moving) > 0)
            {
                stops[j + 1] = stops[j];
                j--;
            }
            stops[j + 1] = moving;
        }
    }

    private static void Reverse(List<int> stops)
    {
        var last = stops.Count - 1;
        for (var i = 0; i < last - i; i++)
        {
            var kept = stops[i];
            stops[i] = stops[last - i];
            stops[last - i] = kept;
        }
    }

    /// <summary>The history with one more step: the stop at <paramref name="position"/>, left going
    /// <paramref name="direction"/>.</summary>
    private static IReadOnlyList<DirectionalStep> With(IReadOnlyList<DirectionalStep> steps, object position,
        TraversalDirection direction)
    {
        var grown = new List<DirectionalStep>();
        for (var i = 0; i < steps.Count; i++) grown.Add(steps[i]);
        grown.Add(new DirectionalStep(position, direction));
        return grown;
    }

    /// <summary>The history without its last step.</summary>
    private static IReadOnlyList<DirectionalStep> Without(IReadOnlyList<DirectionalStep> steps)
    {
        var kept = new List<DirectionalStep>();
        for (var i = 0; i + 1 < steps.Count; i++) kept.Add(steps[i]);
        return kept;
    }

    /// <summary>Whether this manager's frame has put <paramref name="node"/> in its tree: a frame number alone is
    /// another manager's too.</summary>
    private bool ShownThisFrame(FocusNode node) => node.Frame == _frame && ReferenceEquals(node.Manager, this);

    /// <summary>Puts <paramref name="node"/> in the frame's tree, under <paramref name="parent"/>.</summary>
    private void Show(FocusNode node, FocusNode? parent, FocusScopeNode? scope, List<FocusNode> shown)
    {
        node.Frame = _frame;
        node.Manager = this;
        node.Parent = parent;
        node.EnclosingScope = scope;
        node.Children.Clear();
        parent?.Children.Add(node);
        shown.Add(node);
    }

    /// <summary>Whether the focus is inside <paramref name="scope"/>, or, for no scope, anywhere.</summary>
    private bool FocusIsInside(FocusScopeNode? scope) => _primary != null && (scope == null || Contains(_chain, scope));

    /// <summary>
    /// Whether the focus is on a stop that takes text inside <paramref name="scope"/>, or, for no scope, anywhere: what an
    /// <c>autofocus</c> yields to (#1900). Flutter's yields to any focused child of the scope, where a pressed button takes
    /// no focus. Here it does, as in a browser, and the field its press shows is to have the keyboard.
    /// </summary>
    private bool TextIsTakenIn(FocusScopeNode? scope)
    {
        var at = IndexOfStop(_primary);
        return at >= 0 && _stops[at].TakesText && FocusIsInside(scope);
    }

    /// <summary>
    /// The position now holds the focus under <paramref name="next"/>: the scopes above it keep which child has it, and
    /// the nodes are told, unless the manager is suspended, when none is.
    /// </summary>
    private void Settle(IReadOnlyList<FocusAttachment> next)
    {
        var owner = OwnerOf(next);
        if (owner == null && next.Count > 0 && _modalPosition != null && ReferenceEquals(_primary, _modalPosition)) owner = _modal;
        var moved = !SameNodes(_chain, next) || !ReferenceEquals(owner, _primaryNode);
        _chain = next;
        _primaryNode = owner;
        if (moved)
            for (var i = 0; i + 1 < next.Count; i++)
                if (next[i].Node is FocusScopeNode scope) scope.FocusedChild = next[i + 1].Node;
        if (!_suspended) Tell(next, owner);
    }

    /// <summary>
    /// The nodes of <paramref name="next"/> have the focus and <paramref name="owner"/> owns it: every node that lost or
    /// gained it, or the ownership of it, is settled first and only then told, so a handler sees the state the report
    /// left, outermost first, the nodes that lost it before the ones that gained it at each depth. A report that changes
    /// no node tells nobody.
    /// </summary>
    private void Tell(IReadOnlyList<FocusAttachment> next, FocusNode? owner)
    {
        var previous = _told;
        var changed = !SameNodes(previous, next) || !ReferenceEquals(owner, _toldOwner);
        _told = next;
        _toldOwner = owner;
        if (!changed) return;
        var events = new List<FocusEvent>();
        var seen = new List<FocusNode>();
        var depth = Math.Max(previous.Count, next.Count);
        for (var d = 0; d < depth; d++)
        {
            if (d < previous.Count) Observe(previous[d].Node, next, owner, seen, events);
            if (d < next.Count) Observe(next[d].Node, next, owner, seen, events);
        }
        foreach (var heard in events)
        {
            heard.Node.RaiseChanged();
            if (heard.FocusChanged) heard.Node.OnFocusChange?.Invoke(heard.HasFocus);
        }
    }

    /// <summary>One node of a report: what it settles on, and whether that is a change.</summary>
    private static void Observe(FocusNode node, IReadOnlyList<FocusAttachment> next, FocusNode? owner, List<FocusNode> seen,
        List<FocusEvent> events)
    {
        if (seen.Contains(node)) return;
        seen.Add(node);
        var hasFocus = Contains(next, node);
        var hasPrimary = ReferenceEquals(node, owner);
        var focusChanged = node.HasFocus != hasFocus;
        var changed = focusChanged || node.HasPrimaryFocus != hasPrimary;
        node.HasFocus = hasFocus;
        node.HasPrimaryFocus = hasPrimary;
        if (changed) events.Add(new FocusEvent(node, hasFocus, focusChanged));
    }

    /// <summary>The stop <paramref name="node"/> asks the focus to land on, or -1: the stops it owns, in order, then
    /// any stop under it, never one that may not take the focus nor one behind the modal scope. A scope lands on
    /// its focused child, else on its first traversable stop.</summary>
    private int Landing(FocusNode node)
    {
        if (!ReferenceEquals(node.Manager, this) || !node.CanRequestFocus) return -1;
        if (node is FocusScopeNode scope)
        {
            if (scope.FocusedChild is { } child && !ReferenceEquals(child, scope))
            {
                var inChild = Landing(child);
                if (inChild >= 0) return inChild;
            }
            for (var i = 0; i < _stops.Count; i++)
                if (InModal(i) && Under(i, scope) && Traversable(i)) return i;
            return -1;
        }
        for (var i = 0; i < _stops.Count; i++)
            if (InModal(i) && ReferenceEquals(OwnerOf(_stops[i].Chain), node)) return i;
        for (var i = 0; i < _stops.Count; i++)
            if (InModal(i) && Contains(_stops[i].Chain, node) && Requestable(i)) return i;
        return -1;
    }

    /// <summary>Past the edge of <paramref name="scope"/> going <paramref name="forward"/> or back, from
    /// <paramref name="edge"/>, the last (or first) stop under it: what its behaviour makes of it. The root wraps, or
    /// leaves the page. <paramref name="from"/> is where the walk started, the stop at <paramref name="at"/>: the
    /// focus, or where an ask that has not landed lands, which a stop edge keeps and whose chain says the scopes
    /// around.</summary>
    private FocusMove PastEdge(FocusScopeNode? scope, int edge, bool forward, object? from, int at)
    {
        if (scope == null)
        {
            if (_leavesViewAtRoot) return new FocusMove(null, true, true);
            return Wrapped(null, forward, from);
        }
        var behavior = scope.TraversalEdgeBehavior;
        // A modal scope is the end of the walk: nothing beyond it, so it wraps whatever it says. It is the SDK's own
        // scope of a modal layer, which is a closed loop already; the clamp says so rather than trusting it.
        if (ReferenceEquals(scope, _modal)) behavior = TraversalEdgeBehavior.ClosedLoop;
        if (behavior == TraversalEdgeBehavior.Stop) return new FocusMove(from, false, true);
        if (behavior == TraversalEdgeBehavior.ClosedLoop) return Wrapped(scope, forward, from);
        var outer = ScopeOutside(_stops[at].Chain, scope);
        var next = forward ? NextTraversable(outer, edge) : PreviousTraversable(outer, edge);
        if (next >= 0) return new FocusMove(_stops[next].Position, false, true);
        return PastEdge(outer, forward ? LastUnder(outer) : FirstUnder(outer), forward, from, at);
    }

    /// <summary>The first (going forward) or last traversable stop under <paramref name="scope"/>, where a walk that
    /// went past its edge lands when it wraps; where it started (<paramref name="from"/>), when there is none.</summary>
    private FocusMove Wrapped(FocusScopeNode? scope, bool forward, object? from)
    {
        var at = forward ? NextTraversable(scope, -1) : PreviousTraversable(scope, _stops.Count);
        return at >= 0 ? new FocusMove(_stops[at].Position, false, true) : new FocusMove(from, false, true);
    }

    /// <summary>The chain the focus stands under at <paramref name="position"/>: a stop's, the modal scope's when the
    /// position is the layer's own, none for a place the frame does not know.</summary>
    private IReadOnlyList<FocusAttachment> ChainOf(object? position)
    {
        if (position == null) return _none;
        var at = IndexOfStop(position);
        if (at >= 0) return _stops[at].Chain;
        if (_modal != null && IsModalPosition(position))
        {
            var chain = new List<FocusAttachment>();
            chain.Add(new FocusAttachment(_modal, null, false));
            return chain;
        }
        return _none;
    }

    private bool IsModalPosition(object? position) => position != null && _modalPosition != null && ReferenceEquals(position, _modalPosition);

    /// <summary>Where <paramref name="position"/> is among the frame's stops, or -1.</summary>
    private int IndexOfStop(object? position)
    {
        if (position == null) return -1;
        for (var i = 0; i < _stops.Count; i++)
            if (ReferenceEquals(_stops[i].Position, position)) return i;
        return -1;
    }

    /// <summary>Whether the stop at <paramref name="stop"/> stands under <paramref name="scope"/>; every stop is
    /// under no scope.</summary>
    private bool Under(int stop, FocusScopeNode? scope) => scope == null || Contains(_stops[stop].Chain, scope);

    /// <summary>Whether the stop stands under the modal scope, which every stop does when there is none.</summary>
    private bool InModal(int stop) => _modal == null || Contains(_stops[stop].Chain, _modal);

    /// <summary>Whether Tab reaches the stop: neither it nor its owner skips traversal, and the owner may take the
    /// focus.</summary>
    private bool Traversable(int stop)
    {
        if (_stops[stop].SkipTraversal) return false;
        var owner = OwnerOf(_stops[stop].Chain);
        return owner == null || (owner.CanRequestFocus && !owner.SkipTraversal);
    }

    /// <summary>Whether a request may land on the stop: its owner may take the focus, skipping traversal or not.</summary>
    private bool Requestable(int stop)
    {
        var owner = OwnerOf(_stops[stop].Chain);
        return owner == null || owner.CanRequestFocus;
    }

    private int NextTraversable(FocusScopeNode? scope, int after)
    {
        for (var i = after + 1; i < _stops.Count; i++)
            if (Under(i, scope) && Traversable(i)) return i;
        return -1;
    }

    private int PreviousTraversable(FocusScopeNode? scope, int before)
    {
        for (var i = before - 1; i >= 0; i--)
            if (Under(i, scope) && Traversable(i)) return i;
        return -1;
    }

    /// <summary>The last stop under <paramref name="scope"/>, traversable or not: where the scope ends in the frame's order.</summary>
    private int LastUnder(FocusScopeNode? scope)
    {
        for (var i = _stops.Count - 1; i >= 0; i--)
            if (Under(i, scope)) return i;
        return -1;
    }

    /// <summary>The first stop under <paramref name="scope"/>, traversable or not: where the scope begins.</summary>
    private int FirstUnder(FocusScopeNode? scope)
    {
        for (var i = 0; i < _stops.Count; i++)
            if (Under(i, scope)) return i;
        return -1;
    }

    /// <summary>Whether two chains name the same nodes in the same order.</summary>
    private static bool SameNodes(IReadOnlyList<FocusAttachment> a, IReadOnlyList<FocusAttachment> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
            if (!ReferenceEquals(a[i].Node, b[i].Node)) return false;
        return true;
    }

    private static bool Contains(IReadOnlyList<FocusAttachment> chain, FocusNode? node)
    {
        for (var i = 0; i < chain.Count; i++)
            if (ReferenceEquals(chain[i].Node, node)) return true;
        return false;
    }

    /// <summary>The node that owns a stop: the innermost <c>Focus</c> above it, a scope being no owner of its stops.</summary>
    private static FocusNode? OwnerOf(IReadOnlyList<FocusAttachment> chain)
    {
        for (var i = chain.Count - 1; i >= 0; i--)
            if (chain[i].Node is not FocusScopeNode) return chain[i].Node;
        return null;
    }

    /// <summary>The innermost scope a stop stands under, or null for the root.</summary>
    private static FocusScopeNode? InnermostScope(IReadOnlyList<FocusAttachment> chain)
    {
        for (var i = chain.Count - 1; i >= 0; i--)
            if (chain[i].Node is FocusScopeNode scope) return scope;
        return null;
    }

    /// <summary>The scope above <paramref name="scope"/> in a chain, or null for the root.</summary>
    private static FocusScopeNode? ScopeOutside(IReadOnlyList<FocusAttachment> chain, FocusScopeNode scope)
    {
        var at = chain.Count - 1;
        while (at >= 0 && !ReferenceEquals(chain[at].Node, scope)) at--;
        for (var i = at - 1; i >= 0; i--)
            if (chain[i].Node is FocusScopeNode outer) return outer;
        return null;
    }
}
