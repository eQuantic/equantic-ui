namespace eQuantic.UI.Primitives;

/// <summary>
/// The position of a vocabulary node: it builds nothing, and holds its children by slot
/// (<see cref="ChildSlots"/>).
/// <para>
/// Which old child a new one is compared with is what the layout's paths said while they named the
/// nodes, so no component's retention moved when positions took over: a fixed slot compares its one
/// occupant, and the members of a list (a <see cref="Row"/>, a <see cref="Column"/>, a
/// <see cref="Stack"/>, a <see cref="Grid"/>, a <see cref="Navigable"/>'s rows) are matched by key
/// when they have one, wherever it moved, and by index when they do not.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class NodeElement : Element
{
    private List<Element?> _children = new();
    private List<Element?>? _spare;

    /// <summary>The slot the realizer shows (an overlay's child, an anchored panel's layer), or -1.</summary>
    private int _deferred = -1;

    /// <summary>The frame the deferred slot was last shown in: one that was not shown in a frame is
    /// taken out when that frame ends, which unmounts a closed layer's components.</summary>
    private int _shownInFrame = -1;

    internal NodeElement(VisualNode configuration) : base(configuration)
    {
    }

    /// <inheritdoc />
    public override Element? ChildAt(int slot) => (uint)slot < (uint)_children.Count ? _children[slot] : null;

    /// <inheritdoc />
    public override void VisitChildren(Action<Element> visitor)
    {
        for (var slot = 0; slot < _children.Count; slot++)
        {
            var child = _children[slot];
            if (child is not null) visitor(child);
        }
    }

    /// <summary>
    /// What the realizer drawing this position keeps for its node between frames: a scroll view's
    /// offset, a drag, a transition's tracks. The engine never reads it. When the position leaves the
    /// tree it is cleared, and disposed when it is an <see cref="IDisposable"/>, after the states below
    /// it: Flutter disposes a <c>State</c> when its element unmounts, in the same order, and a presence
    /// that leaves hands its last paint to whatever fades it out that way.
    /// <para>
    /// One object, typed by each target for itself, because the engine is written once for all of
    /// them (docs/ELEMENT-TREE-PLAN.md, 3.1). On a node's position only: a component's position keeps
    /// its state already, the instance.
    /// </para>
    /// </summary>
    public object? State { get; set; }

    /// <summary>
    /// The id of a part the realizer draws inside this node as a target of its own, which a reader or
    /// the keyboard lands on without a node of its own: the <paramref name="part"/>th linked run of a
    /// paragraph. Taken from the same count as the positions' ids the first time it is asked for, and
    /// kept on this position, so a run keeps its id while its paragraph lives, as a
    /// <c>RenderParagraph</c> keeps the semantics nodes it made for its spans.
    /// </summary>
    public int PartId(int part)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(part);
        var ids = _partIds ??= new List<int>();
        while (ids.Count <= part) ids.Add(Owner.NextId());
        return ids[part];
    }

    private List<int>? _partIds;

    /// <summary>
    /// Builds the deferred slot with what the realizer is about to show in it, and answers its
    /// position: the realizer lays the layer out against it. Called once per frame the layer is
    /// shown; a frame that does not call it takes the slot's subtree out when it ends.
    /// </summary>
    public Element ShowDeferred(VisualNode configuration)
    {
        if (_deferred < 0)
            throw new InvalidOperationException(
                $"A '{Configuration.NodeKind}' node has no slot the realizer shows.");

        Owner.EnterLayer(this);
        try
        {
            var shown = UpdateChild(ChildAt(_deferred), configuration, _deferred, Owner.RebuildingAll)!;
            _children[_deferred] = shown;
            _shownInFrame = Owner.Frame;
            // What a SetState marked under the slot builds now, with the configuration the layer
            // shows, and so does what a value changed in the layer marked; the dirty list left it for
            // this moment (BuildOwner.BuildDeferred).
            Owner.BuildDeferred(this);
            return shown;
        }
        finally
        {
            Owner.ExitLayer();
        }
    }

    private protected override void FirstBuild()
    {
        UpdateChildren(force: false);
        if (_deferred >= 0) Owner.TrackDeferred(this);
    }

    internal override void Update(VisualNode configuration, bool force)
    {
        if (ReferenceEquals(configuration, Configuration) && !force) return;
        Configuration = configuration;
        UpdateChildren(force);
    }

    /// <summary>
    /// Whether <paramref name="child"/> is the position in this node's deferred slot: a layer the
    /// realizer shows over the page and lays out on its own (an overlay's child, an anchored panel's
    /// layer). A host that asks whether one position lies inside another's box stops here, since a
    /// layer is drawn inside none of the boxes above it.
    /// </summary>
    public bool HoldsDeferred(Element child) => _deferred >= 0 && ReferenceEquals(ChildAt(_deferred), child);

    /// <summary>Takes the deferred slot's subtree out when the frame that ends did not show it.</summary>
    internal void SweepDeferred(int frame)
    {
        if (_deferred < 0 || _shownInFrame == frame || ChildAt(_deferred) is not { } hidden) return;
        Owner.Deactivate(hidden);
        _children[_deferred] = null;
    }

    private void UpdateChildren(bool force)
    {
        var slots = ChildSlots.Of(Configuration, Owner.WindowWidth, Owner.HoldsEveryArm);
        _deferred = slots.Deferred;
        if (slots.IsList && AnyKey(slots))
        {
            UpdateKeyed(slots, force);
            return;
        }

        var count = slots.Count;
        while (_children.Count < count) _children.Add(null);
        if (!Owner.HoldsEveryArm && Configuration is AdaptiveNode) CarryTheArmAcross(slots);
        for (var slot = 0; slot < count; slot++)
        {
            // Left as it is: the realizer builds it when it shows it (see ShowDeferred).
            if (slot == _deferred) continue;
            _children[slot] = UpdateChild(_children[slot], slots[slot], slot, force);
        }

        for (var slot = _children.Count - 1; slot >= count; slot--)
        {
            if (_children[slot] is { } gone) Owner.Deactivate(gone);
            _children.RemoveAt(slot);
        }
    }

    /// <summary>
    /// The arm a window crossing a threshold shows, where the realizer holds one: the position of the arm
    /// it showed moves to the new arm's slot when it can take the new arm's node (the same type and key),
    /// as Photon kept it when it held every arm at one slot, and what that arm keeps comes with it. An arm
    /// of another type starts again, unless what it holds carries a <see cref="GlobalKey"/> (#797).
    /// </summary>
    private void CarryTheArmAcross(NodeSlots slots)
    {
        var shown = -1;
        for (var slot = 0; slot < slots.Count; slot++)
            if (slots[slot] is not null) shown = slot;
        if (shown < 0 || _children[shown] is not null) return;

        var from = -1;
        for (var slot = 0; slot < _children.Count; slot++)
        {
            if (_children[slot] is null) continue;
            if (from >= 0) return;
            from = slot;
        }

        if (from >= 0 && Owner.CanUpdate(_children[from]!.Configuration, slots[shown]!))
        {
            _children[shown] = _children[from];
            _children[from] = null;
        }
    }

    /// <summary>Whether a key is in play, on either side: only then can a member have moved.</summary>
    private bool AnyKey(NodeSlots slots)
    {
        for (var i = 0; i < slots.Count; i++)
            if (slots[i]?.Key is { Length: > 0 }) return true;
        for (var i = 0; i < _children.Count; i++)
            if (_children[i]?.Configuration.Key is { Length: > 0 }) return true;
        return false;
    }

    /// <summary>
    /// A list in which a key is in play. The old members are claimed first (a keyed one by its key, an
    /// unkeyed one by its index, either only by a node of its own type), what nobody claimed leaves,
    /// and only then does each member build, so the claiming never runs inside a child's build and the
    /// owner's one scratch table is enough for the whole tree.
    /// </summary>
    private void UpdateKeyed(NodeSlots slots, bool force)
    {
        var stamp = Owner.NextStamp();
        var byKey = Owner.KeyScratch;
        byKey.Clear();
        var repeated = false;
        foreach (var old in _children)
        {
            if (old?.Configuration.Key is { Length: > 0 } key && !byKey.TryAdd(key, old)) repeated = true;
        }

        var next = _spare ??= new List<Element?>();
        next.Clear();
        var count = slots.Count;
        for (var i = 0; i < count; i++)
        {
            var node = slots[i]!;
            Element? claimed = null;
            if (node.Key is { Length: > 0 } key)
            {
                // Only an old member with the same key can be taken (CanUpdate compares the keys), so a
                // key the table does not hold is made below, and the pass over the old list runs only
                // when a key repeats there: a window whose keys, or whose members' types, all changed
                // passed over every old member once per new one (#1505).
                if (byKey.TryGetValue(key, out var keyed))
                {
                    claimed = keyed.MatchStamp != stamp && Owner.CanUpdate(keyed.Configuration, node) ? keyed
                        : repeated ? NextUnclaimed(node, stamp)
                        : null;
                }
            }
            else if (i < _children.Count && _children[i] is { } indexed && indexed.Configuration.Key is not { Length: > 0 }
                     && indexed.MatchStamp != stamp && Owner.CanUpdate(indexed.Configuration, node))
            {
                claimed = indexed;
            }

            if (claimed is not null) claimed.MatchStamp = stamp;
            next.Add(claimed);
        }

        byKey.Clear();
        foreach (var old in _children)
        {
            if (old is not null && old.MatchStamp != stamp) Owner.Deactivate(old);
        }

        (_children, _spare) = (next, _children);
        _spare.Clear();
        for (var i = 0; i < count; i++)
        {
            var node = slots[i]!;
            if (_children[i] is { } kept)
            {
                kept.Slot = i;
                kept.Update(node, force);
            }
            else _children[i] = Inflate(node, i);
        }
    }

    /// <summary>
    /// The first old member <paramref name="node"/> can take that nothing claimed yet, in order: what a
    /// key shared by two siblings falls back to, since the table holds one member per key. Siblings
    /// that repeat a key are matched first to first and second to second, so each keeps its state
    /// across a rebuild instead of the second being made again every time. Only reached for a key the
    /// table holds, when a key repeats in the old list and the table's member was taken or is of
    /// another type, and it answers only a member with that same key, which
    /// <see cref="BuildOwner.CanUpdate"/> compares.
    /// </summary>
    private Element? NextUnclaimed(VisualNode node, int stamp)
    {
        foreach (var old in _children)
        {
            if (old is not null && old.MatchStamp != stamp && Owner.CanUpdate(old.Configuration, node)) return old;
        }

        return null;
    }

    private protected override void OnDeactivated()
    {
        var state = State;
        State = null;
        (state as IDisposable)?.Dispose();
    }

    internal override void ForgetChild(Element child)
    {
        for (var slot = 0; slot < _children.Count; slot++)
        {
            if (ReferenceEquals(_children[slot], child)) _children[slot] = null;
        }
    }

    internal override void FillForgotten()
    {
        var slots = ChildSlots.Of(Configuration, Owner.WindowWidth, Owner.HoldsEveryArm);
        for (var slot = 0; slot < slots.Count && slot < _children.Count; slot++)
        {
            if (slot != _deferred && _children[slot] is null && slots[slot] is { } node) _children[slot] = Inflate(node, slot);
        }
    }

    private protected override void DeactivateChildren()
    {
        for (var i = 0; i < _children.Count; i++)
        {
            _children[i]?.Deactivate();
            _children[i] = null;
        }
    }
}
