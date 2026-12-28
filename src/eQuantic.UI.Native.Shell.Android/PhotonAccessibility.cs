using NodeAction = global::Android.Views.Accessibility.AccessibilityNodeInfo.AccessibilityAction;
using Android.OS;
using Android.Views;
using Android.Views.Accessibility;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using AndroidRect = Android.Graphics.Rect;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// The TalkBack face of the semantics tree — the Android twin of the iOS and macOS bridges, over the
/// SAME target-neutral tree (<see cref="PhotonHost.Semantics"/>). Photon draws its own pixels, so the
/// platform sees ONE SurfaceView and nothing in it; this answers for a VIRTUAL hierarchy underneath
/// it, which is how Android has always let a custom-drawn view describe what it painted.
/// <para>
/// A virtual child is identified by its INDEX in the tree, and the tree itself is refreshed from the
/// render loop rather than from the queries: assistive tech asks for one node at a time, and walking
/// the whole layout per question would cost a full pass for every word spoken. What the queries see
/// is therefore a snapshot — which is also what keeps ids stable while TalkBack reads down a screen.
/// </para>
/// <para>
/// Identity for ACTING is the node's ID, its position's, like every other cross-frame target: the index
/// says which node was asked about, the id says which control that is in the frame happening now.
/// </para>
/// </summary>
internal sealed class PhotonAccessibility : AccessibilityNodeProvider
{
    /// <summary>The host view itself, in the platform's own numbering.</summary>
    private const int Host = HostViewId;

    /// <summary>The two steps of a zoom (#1663), as actions of this app's own: past the platform's, which are flags, and out
    /// of the range its resources are numbered in, as Flutter numbers its own.</summary>
    private const int ZoomIn = 0x0FF00001;
    private const int ZoomOut = 0x0FF00002;

    private readonly View _view;
    private readonly AccessibilityManager? _manager;
    private readonly Func<IReadOnlyList<SemanticNode>> _semantics;
    private readonly Func<int, bool> _activate;
    private readonly Func<int, int, bool> _adjust;

    /// <summary>The id of the node that holds the keyboard, which is the one a person types into.</summary>
    private readonly Func<int?> _keyboard;

    /// <summary>What a live region holds now, by its node's id, which its node reads to TalkBack.</summary>
    private readonly Func<int, string?> _liveText;

    private IReadOnlyList<SemanticNode> _tree = [];

    private int _focused = Host;
    private int _hovered = Host;

    internal PhotonAccessibility(View view,
        Func<IReadOnlyList<SemanticNode>> semantics,
        Func<int, bool> activate,
        Func<int, int, bool> adjust,
        Func<int?> keyboard,
        Func<int, string?> liveText)
    {
        _view = view;
        _manager = view.Context?.GetSystemService(global::Android.Content.Context.AccessibilityService)
            as AccessibilityManager;
        _semantics = semantics;
        _activate = activate;
        _adjust = adjust;
        _keyboard = keyboard;
        _liveText = liveText;
    }

    /// <summary>
    /// Called once a frame was presented: when the screen's semantics actually changed, the system
    /// is told the subtree is stale and re-reads it. The walk happens only while an assistive
    /// technology is listening — a phone with TalkBack off pays nothing for any of this.
    /// </summary>
    internal void FrameRendered(IReadOnlyList<LiveAnnouncement> said)
    {
        if (_manager?.IsEnabled != true) return;
        var tree = _semantics();
        if (!Same(_tree, tree))
        {
            var before = _tree;
            _tree = tree;
            _view.SendAccessibilityEvent(EventTypes.WindowContentChanged);
            TellFields(before, tree);
        }
        for (var i = 0; i < said.Count; i++) Announce(said[i]);
    }

    /// <summary>
    /// What each field's text and caret did since the last frame (#2180), told as Android's own edit field tells it,
    /// which is what TalkBack speaks from: the characters typed or deleted (<see cref="EventTypes.ViewTextChanged"/>,
    /// with where the change starts and how much went and came), and where the caret or the selection moved
    /// (<see cref="EventTypes.ViewTextSelectionChanged"/>, with its two ends and the text's length), from which it reads
    /// the character, word or line the caret moved over. Which fields and what of them is <see cref="FieldReading.Told"/>'s
    /// to say, over the whole of a code field's text and not over the lines around its caret, which are other lines after
    /// every move (#2262).
    /// </summary>
    private void TellFields(IReadOnlyList<SemanticNode> before, IReadOnlyList<SemanticNode> now)
    {
        foreach (var (index, change) in FieldReading.Told(before, now, _keyboard(), FieldReading.AndroidLimit))
        {
            var node = now[index];
            if (change.Edit is { } edit)
                SendVirtual(index, EventTypes.ViewTextChanged, told =>
                {
                    told.BeforeText = edit.Before;
                    told.FromIndex = edit.From;
                    told.RemovedCount = edit.Removed;
                    told.AddedCount = edit.Added;
                    told.Text?.Add(new Java.Lang.String(change.Text));
                    told.Password = node.Obscured;
                });
            // The text around the caret is another part of a text longer than a reader is handed: where the caret stood
            // is told again, counted in this part, over a text that holds nothing to read at that place.
            if (change.Carried is { } carried)
                SendSelection(index, carried, NothingToRead, change.Text.Length, node.Obscured);
            if (change.Selection is { } selection)
                SendSelection(index, selection, change.Heard ?? change.Text, change.Text.Length, node.Obscured);
        }
    }

    /// <summary>The text of an event that only says where the caret is counted now: TalkBack speaks what the caret moved over
    /// out of the event's own text, and remembers the place whether or not the text reaches it.</summary>
    private const string NothingToRead = " ";

    private void SendSelection(int index, TextSelection selection, string text, int length, bool obscured) =>
        SendVirtual(index, EventTypes.ViewTextSelectionChanged, told =>
        {
            told.FromIndex = selection.Anchor;
            told.ToIndex = selection.Focus;
            told.ItemCount = length;
            told.Text?.Add(new Java.Lang.String(text));
            told.Password = obscured;
        });

    /// <summary>
    /// What a live region just said, the way Android keeps after deprecating announcement events (#1081),
    /// which Flutter's engine follows too: the region's node is a live region (<see cref="CreateAccessibilityNodeInfo"/>)
    /// carrying the words it holds now, and the change of its content is reported from it when the host
    /// announces, so TalkBack reads it politely or at once as the region asks, wherever the user is.
    /// </summary>
    private void Announce(LiveAnnouncement announcement)
    {
        if (announcement.Text.Length == 0) return;
        var index = -1;
        for (var i = 0; i < _tree.Count; i++)
            if (_tree[i].Id == announcement.Id) index = i;
        if (index < 0 || _view.Parent is not { } parent) return;
        if (Event(EventTypes.WindowContentChanged) is not { } changed) return;
        changed.ContentChangeTypes = ContentChangeTypes.Text;
        changed.PackageName = _view.Context?.PackageName;
        changed.SetSource(_view, index);
        parent.RequestSendAccessibilityEvent(_view, changed);
    }

    public override AccessibilityNodeInfo? CreateAccessibilityNodeInfo(int virtualViewId)
    {
        if (virtualViewId == Host)
        {
            var host = OperatingSystem.IsAndroidVersionAtLeast(30)
                ? new AccessibilityNodeInfo(_view)
                : AccessibilityNodeInfo.Obtain(_view);
            if (host is null) return null;
            _view.OnInitializeAccessibilityNodeInfo(host);
            // The children are declared even before a frame filled the snapshot: an empty screen
            // and an unasked one look the same from here, and the render loop fills it either way.
            for (var index = 0; index < Tree().Count; index++) host.AddChild(_view, index);
            return host;
        }

        var tree = Tree();
        if (virtualViewId < 0 || virtualViewId >= tree.Count) return null;
        var node = tree[virtualViewId];
        // The constructors arrived in API 30, and 33 obsoleted the Obtain factories older systems still need.
        var info = OperatingSystem.IsAndroidVersionAtLeast(30)
            ? new AccessibilityNodeInfo(_view, virtualViewId)
            : AccessibilityNodeInfo.Obtain(_view, virtualViewId);
        if (info is null) return null;

        var native = NativeRole.Of(node.Role);

        info.PackageName = _view.Context?.PackageName;
        info.ClassName = native.Android;
        info.SetParent(_view);
        info.SetBoundsInScreen(ScreenBounds(node));
        info.Enabled = !node.Disabled;
        info.VisibleToUser = true;

        // A field's TEXT is what it holds and its HINT is what it is for; everything else says what
        // it is through the description. A field with both would lose its text, since the description
        // wins, and a screen reader would read the label instead of the answer.
        //
        // What DESCRIBES it (#1920), a field's helper or error or how to sort the item it stands in (#1596), is read
        // after the name: a text field's rides its hint, after the label it already carries, since Android gives a hint
        // to a node text is typed into, and any other node's rides its tooltip, which TalkBack reads after the node and
        // which Android has from API 28. Below 28 only a text field carries what describes it.
        var described = string.IsNullOrEmpty(node.Description) ? null : node.Description;
        var typedInto = FieldReading.TypedInto(node);
        // A field that holds nothing yet (a sheet's surface before it has anything to say) still says what describes it.
        var named = !typedInto || described is null ? node.Label
            : node.Label.Length == 0 ? described : $"{node.Label}, {described}";
        var (part, stands) = FieldReading.PartOf(node, FieldReading.AndroidLimit);
        if (typedInto && node.Value is not null)
        {
            info.Text = part.Text;
            info.HintText = named;
        }
        else if (node.Value is { Length: > 0 } value)
        {
            // A slider or a select nobody types into (#2892): its name is the description, which a reader speaks in place of
            // the text, and its value is its state, which it speaks beside it. Android has the state from API 30, and below
            // it the description says both.
            info.Text = value;
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                info.ContentDescription = named;
                info.StateDescription = value;
            }
            else
            {
                info.ContentDescription = named.Length == 0 ? value : $"{named}, {value}";
            }
        }
        else
        {
            info.ContentDescription = named;
        }
        // A password's field (#2256): TalkBack names it so, and speaks what is typed only where the user's settings say.
        if (node.Obscured) info.Password = true;
        // A field is edited, and where its caret stands is said (#2180): TalkBack reads the caret from the selection,
        // and moves it by character, word and line only in a field that says it is editable.
        if (typedInto && !node.Disabled) info.Editable = true;
        if (stands is { } caret) info.SetTextSelection(caret.Anchor, caret.Focus);
        if (!typedInto && OperatingSystem.IsAndroidVersionAtLeast(28)) info.TooltipText = described;

        // A LIVE REGION is read when its content changes, wherever the user is (#1081): marked live with its
        // urgency, and carrying the words it holds NOW, which is what TalkBack reads when the change is
        // reported, and what it reads exploring it: a region that empties reads empty, not what it said.
        if (node.Live is { } urgency)
        {
            info.LiveRegion = urgency == LiveRegionUrgency.Assertive
                ? AccessibilityLiveRegion.Assertive
                : AccessibilityLiveRegion.Polite;
            // A field's value already is what it says (a spreadsheet's surface); a region's words are not
            // otherwise on its node.
            if (node.Value is null && _liveText(node.Id) is { Length: > 0 } words)
                info.ContentDescription = node.Label.Length == 0 ? words : $"{node.Label}: {words}";
        }

        // THE NUMBERS BEHIND THE WORDS (#243). TalkBack treats a node with RangeInfo as a real
        // indicator — it announces the position within the range and, on a SeekBar, offers the
        // adjust gestures. Without it a progress bar mapped to android.widget.ProgressBar by role
        // and then carried only a formatted string, so the platform had the class and none of the
        // numbers: the role said "indicator" and nothing said how far.
        //
        // The cause was upstream of this bridge rather than in it. `SemanticNode.Value` is a
        // string, so the numbers were formatted away before ANY shell saw them — the web was the
        // only target that got the real trio, because it reads the node rather than the snapshot.
        //
        // An INDETERMINATE bar reaches here with no Range, and gets no RangeInfo — which is the
        // honest mapping: Android's own indeterminate ProgressBar reports no position either.
        if (node.Range is { } range)
        {
            // `SetRangeInfo` is a METHOD, not a property: `RangeInfo` names the nested TYPE, so
            // `info.RangeInfo = …` is a type reference through an expression (CS0572/CS0118). And
            // the type comes from the `RangeType` enum rather than the obsolete
            // `RangeInfo.RangeTypeFloat` constant.
            info.SetRangeInfo(OperatingSystem.IsAndroidVersionAtLeast(30)
                ? new AccessibilityNodeInfo.RangeInfo((int)RangeType.Float, range.Min, range.Max, range.Now)
                : AccessibilityNodeInfo.RangeInfo.Obtain(RangeType.Float, range.Min, range.Max, range.Now));
        }

        // The check's state, in the platform's own words — announced in the USER's language, which
        // is the whole reason this framework ships neither "checked" nor "on". A mixed check is
        // announced without a state rather than claiming to be off: Android 16 named a third state,
        // and the node carries it there, but TalkBack 16 reads a CHECKABLE partial node as "not
        // checked" (measured on its 16.0), so the node stays uncheckable while the check is mixed.
        info.Checkable = node.Checked is SemanticCheck.On or SemanticCheck.Off;
        if (OperatingSystem.IsAndroidVersionAtLeast(36))
            info.CheckedState = node.Checked switch
            {
                SemanticCheck.On => CheckedState.True,
                SemanticCheck.Mixed => CheckedState.Partial,
                _ => CheckedState.False,
            };
        else
            info.Checked = node.Checked == SemanticCheck.On;

        // The destination the user is ON, or the one of a set that is PICKED (a tab, an option, a
        // calendar day). TalkBack reads both as "selected" after the name — the platform has one
        // word where the web has two, and a bar whose active stop is only a tint colour is a bar a
        // screen-reader user walks blind.
        info.Selected = node.Current || node.Selected == true;

        // A field whose value fails its validation (#1967), the platform's content-invalid flag, as the web's
        // aria-invalid. The error's words are the component's own, announced by its live region; the node
        // carries no description yet, so setError has nothing to say.
        info.ContentInvalid = node.Invalid;

        // What TalkBack's heading swipe walks. Like UIKit, the platform records THAT an element is
        // a heading and not how deep — the level is the document's shape, and the gesture only
        // needs the stops.
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
            info.Heading = node.HeadingLevel > 0;

        // WHERE A CELL STANDS, and how large its table is (#1081): CollectionItemInfo on a cell and a
        // header, CollectionInfo on a table or a grid, which TalkBack reads as a row and a column once the
        // cell is a child of its table. The tree is flat here (#1105), so the numbers are set for the day
        // it is not, and the heading flag tells a header from a cell.
        // The constructors arrived in API 33, which obsoleted the Obtain factories older systems still need.
        if (node.Place is { } place)
        {
            var heading = node.Role is SemanticRole.ColumnHeader or SemanticRole.RowHeader;
            var selected = node.Selected == true;
            info.SetCollectionItemInfo(OperatingSystem.IsAndroidVersionAtLeast(33)
                ? new AccessibilityNodeInfo.CollectionItemInfo(place.Row, place.Rows, place.Column, place.Columns, heading, selected)
                : AccessibilityNodeInfo.CollectionItemInfo.Obtain(place.Row, place.Rows, place.Column, place.Columns, heading, selected));
        }
        if (node.Extent is { } extent)
            info.SetCollectionInfo(OperatingSystem.IsAndroidVersionAtLeast(33)
                ? new AccessibilityNodeInfo.CollectionInfo(extent.Rows, extent.Columns, false)
                : AccessibilityNodeInfo.CollectionInfo.Obtain(extent.Rows, extent.Columns, false));

        info.Focusable = true;
        info.AccessibilityFocused = _focused == virtualViewId;
        info.AddAction(_focused == virtualViewId
            ? NodeAction.ActionClearAccessibilityFocus
            : NodeAction.ActionAccessibilityFocus);

        // Only what can actually be ACTED on says so. Marking every node clickable — which a
        // blanket rule does, static text included — makes a screen reader offer "double tap to
        // activate" over a paragraph and do nothing when the user takes it up.
        if (!node.Disabled && native.Activatable)
        {
            info.Clickable = true;
            info.AddAction(NodeAction.ActionClick);
            // Disclosure is an ACTION here, not a flag: offering expand is how a node says it is
            // closed on Android, and offering collapse is how it says it is open. Performing either
            // is the same toggle a tap does.
            if (node.Expanded is { } open)
                info.AddAction(open ? NodeAction.ActionCollapse : NodeAction.ActionExpand);
        }

        // An Adjustable takes the swipe up and down, which is where the platform routes them for a
        // node that has no numeric range to set. Its OWN gate, beside the click and not inside it:
        // these two lines used to sit under the clickable branch, whose predicate answered false for
        // the one role that reaches them — so PerformAction's ScrollForward/Backward arms were
        // wired to _adjust and never offered, and a slider was unreachable to TalkBack.
        if (!node.Disabled && native.Adjustable)
        {
            info.AddAction(NodeAction.ActionScrollForward);
            info.AddAction(NodeAction.ActionScrollBackward);
        }

        // What zooms (#1663) lists its two steps by name in TalkBack's menu, as Google Maps does: the platform has no action
        // for a zoom.
        if (node.Zoom is { ZoomIn.Length: > 0, ZoomOut.Length: > 0 } zoom)
        {
            info.AddAction(new NodeAction(ZoomIn, zoom.ZoomIn));
            info.AddAction(new NodeAction(ZoomOut, zoom.ZoomOut));
        }

        return info;
    }

    public override bool PerformAction(int virtualViewId, global::Android.Views.Accessibility.Action action,
        Bundle? arguments)
    {
        var tree = Tree();
        if (virtualViewId < 0 || virtualViewId >= tree.Count) return false;
        var id = tree[virtualViewId].Id;

        switch (action)
        {
            case global::Android.Views.Accessibility.Action.AccessibilityFocus:
                if (_focused == virtualViewId) return false;
                _focused = virtualViewId;
                SendVirtual(virtualViewId, EventTypes.ViewAccessibilityFocused);
                return true;

            case global::Android.Views.Accessibility.Action.ClearAccessibilityFocus:
                if (_focused != virtualViewId) return false;
                _focused = Host;
                SendVirtual(virtualViewId, EventTypes.ViewAccessibilityFocusCleared);
                return true;

            // The double tap, and the two gestures that stand for it on a disclosure.
            case global::Android.Views.Accessibility.Action.Click:
            case global::Android.Views.Accessibility.Action.Expand:
            case global::Android.Views.Accessibility.Action.Collapse:
                return _activate(id);

            case global::Android.Views.Accessibility.Action.ScrollForward:
            case (global::Android.Views.Accessibility.Action)ZoomIn:
                return _adjust(id, +1);

            case global::Android.Views.Accessibility.Action.ScrollBackward:
            case (global::Android.Views.Accessibility.Action)ZoomOut:
                return _adjust(id, -1);

            default:
                return false;
        }
    }

    /// <summary>
    /// Explore by touch: a finger moving over the screen is a QUESTION about what is under it, and
    /// the answer is a hover event naming the virtual child. Without this the surface would only be
    /// reachable by swiping through it in order — the whole point of a touch screen, lost.
    /// </summary>
    internal bool DispatchHover(MotionEvent hover)
    {
        if (_manager?.IsTouchExplorationEnabled != true) return false;
        switch (hover.ActionMasked)
        {
            case MotionEventActions.HoverEnter:
            case MotionEventActions.HoverMove:
                Hover(HitTest(hover.GetX(), hover.GetY()));
                return _hovered != Host;
            case MotionEventActions.HoverExit:
                Hover(Host);
                return true;
            default:
                return false;
        }
    }

    private void Hover(int virtualViewId)
    {
        if (_hovered == virtualViewId) return;
        var left = _hovered;
        _hovered = virtualViewId;
        // Enter first, then exit — the order the platform's own helper uses, so a reader never has
        // a moment where nothing is under the finger.
        if (virtualViewId != Host) SendVirtual(virtualViewId, EventTypes.ViewHoverEnter);
        if (left != Host) SendVirtual(left, EventTypes.ViewHoverExit);
    }

    /// <summary>The topmost node under a point in the view's own pixels — paint order, so the last
    /// one drawn (a dialog over a page) wins, exactly as it does for a finger.</summary>
    private int HitTest(float x, float y)
    {
        var tree = Tree();
        var density = Density();
        for (var index = tree.Count - 1; index >= 0; index--)
        {
            var bounds = tree[index].Bounds;
            if (x >= bounds.Left * density && x < bounds.Right * density
                && y >= bounds.Top * density && y < bounds.Bottom * density)
                return index;
        }
        return Host;
    }

    private void SendVirtual(int virtualViewId, EventTypes type, Action<AccessibilityEvent>? fill = null)
    {
        if (_manager?.IsEnabled != true || _view.Parent is not { } parent) return;
        var tree = Tree();
        if (virtualViewId < 0 || virtualViewId >= tree.Count) return;
        var node = tree[virtualViewId];

        if (Event(type) is not { } accessibilityEvent) return;
        accessibilityEvent.PackageName = _view.Context?.PackageName;
        accessibilityEvent.ClassName = NativeRole.Of(node.Role).Android;
        accessibilityEvent.SetSource(_view, virtualViewId);
        fill?.Invoke(accessibilityEvent);
        parent.RequestSendAccessibilityEvent(_view, accessibilityEvent);
    }

    /// <summary>An event of the given type: the constructor arrived in API 30, and 33 obsoleted the
    /// factory older systems still need.</summary>
    private static AccessibilityEvent? Event(EventTypes type) => OperatingSystem.IsAndroidVersionAtLeast(30)
        ? new AccessibilityEvent { EventType = type }
        : AccessibilityEvent.Obtain(type);

    /// <summary>The snapshot the queries answer from, filled on first use when no frame has yet.</summary>
    private IReadOnlyList<SemanticNode> Tree() => _tree.Count > 0 ? _tree : _tree = _semantics();

    private float Density() => _view.Resources?.DisplayMetrics?.Density ?? 1f;

    private AndroidRect ScreenBounds(SemanticNode node)
    {
        var density = Density();
        var origin = new int[2];
        _view.GetLocationOnScreen(origin);
        return new AndroidRect(
            origin[0] + (int)(node.Bounds.Left * density),
            origin[1] + (int)(node.Bounds.Top * density),
            origin[0] + (int)(node.Bounds.Right * density),
            origin[1] + (int)(node.Bounds.Bottom * density));
    }

    /// <summary>Two trees are the same when every node is — the record struct's own equality, which
    /// covers role, id, bounds, label, value and state.</summary>
    private static bool Same(IReadOnlyList<SemanticNode> a, IReadOnlyList<SemanticNode> b)
    {
        if (a.Count != b.Count) return false;
        for (var index = 0; index < a.Count; index++)
            if (!a[index].Equals(b[index])) return false;
        return true;
    }
}
