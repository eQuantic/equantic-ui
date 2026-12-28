using System.Runtime.Versioning;
using CoreGraphics;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using Foundation;
using UIKit;

namespace eQuantic.UI.Native.Shell.iOS;

/// <summary>
/// The UIAccessibility face of the semantics tree — the iOS twin of the macOS bridge, reading the
/// SAME target-neutral tree (<see cref="PhotonHost.Semantics"/>). Photon draws its own pixels, so
/// UIKit sees ONE view with nothing inside it; this makes that view an accessibility CONTAINER
/// whose elements are built from the tree, in reading order, and whose gestures reach the very
/// handlers a finger does.
/// <para>
/// Elements are rebuilt when the tree CHANGES rather than on every query: VoiceOver asks for the
/// element list while it walks it, and a fresh batch mid-walk would move the cursor under the
/// user's finger. Identity is the id of the node's position, as for every other cross-frame target
/// (press, focus, scroll) — the tree is a per-frame artifact and a reference into it is stale by the
/// time assistive tech acts on it.
/// </para>
/// </summary>
internal sealed class PhotonAccessibility
{
    private readonly UIView _view;
    private readonly Func<IReadOnlyList<SemanticNode>> _semantics;
    private readonly Func<int, bool> _activate;
    private readonly Func<int, int, bool> _adjust;

    private IReadOnlyList<SemanticNode> _tree = [];
    private NSObject[] _elements = [];

    internal PhotonAccessibility(UIView view,
        Func<IReadOnlyList<SemanticNode>> semantics,
        Func<int, bool> activate,
        Func<int, int, bool> adjust)
    {
        _view = view;
        _semantics = semantics;
        _activate = activate;
        _adjust = adjust;
    }

    /// <summary>The view's accessibility children — what VoiceOver navigates the screen through.</summary>
    internal NSObject[] Elements()
    {
        Refresh();
        return _elements;
    }

    /// <summary>
    /// Called once a frame was presented: when the screen's semantics actually changed, VoiceOver
    /// is told, otherwise it keeps announcing the layout it read on arrival. The check runs only
    /// while an assistive technology is on — a phone with VoiceOver off pays nothing for this.
    /// <para>
    /// The announcement is a LAYOUT change, not a screen change: a Photon frame is a repaint of the
    /// same screen, and the screen-change notification would throw the cursor back to the top on
    /// every state flip.
    /// </para>
    /// </summary>
    internal void FrameRendered()
    {
        if (!UIAccessibility.IsVoiceOverRunning) return;
        if (Refresh())
            UIAccessibility.PostNotification(UIAccessibilityPostNotification.LayoutChanged, null);
    }

    /// <summary>Rebuilds the elements when the tree differs. Answers whether it did.</summary>
    private bool Refresh()
    {
        var tree = _semantics();
        if (Same(_tree, tree)) return false;
        _tree = tree;
        _elements = Build(tree);
        return true;
    }

    private NSObject[] Build(IReadOnlyList<SemanticNode> tree)
    {
        var elements = new NSObject[tree.Count];
        for (var index = 0; index < tree.Count; index++)
        {
            var node = tree[index];
            elements[index] = new PhotonAccessibilityElement(_view, node, _activate, _adjust)
            {
                AccessibilityLabel = node.Label,
                AccessibilityValue = ValueOf(node),
                // What describes it, which VoiceOver reads after a pause, as WebKit reads aria-describedby on iOS: a
                // field's helper or error, or how to sort the item it stands in (#1920, #1596).
                AccessibilityHint = node.Description,
                // The binding types this as the raw NSUInteger the selector takes; the enum is
                // still where the meaning is written.
                AccessibilityTraits = (ulong)TraitsOf(node) | ZoomOf(node),
                // The tree speaks the view's coordinates and UIKit wants the screen's. Converting
                // through the view is also what keeps the frame honest when the window is not the
                // whole screen — a split view, a Slide Over, a Stage Manager pane.
                AccessibilityFrame = UIAccessibility.ConvertFrameToScreenCoordinates(
                    new CGRect(node.Bounds.Left, node.Bounds.Top, node.Bounds.Width, node.Bounds.Height),
                    _view),
                // Visible in the Accessibility Inspector: the same identity every press, focus and
                // scroll uses, its position's id, which is what makes an accessibility report
                // debuggable.
                AccessibilityIdentifier = node.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            };
        }
        return elements;
    }

    /// <summary>
    /// What VoiceOver says the element IS. A check does not get the Selected trait: its state is
    /// its VALUE here (see <see cref="ValueOf"/>), and setting both would announce the state twice —
    /// except where the role's row says UIKit hears its check as Selected, which is a radio's (#338).
    /// </summary>
    private static UIAccessibilityTrait TraitsOf(SemanticNode node)
    {
        var native = NativeRole.Of(node.Role);
        var traits = Trait(native.UIKit);
        if (node.Disabled) traits |= UIAccessibilityTrait.NotEnabled;
        // The destination the user is ON, or the one of a set that is PICKED (a tab, an option, a
        // calendar day) — UIKit has one trait for both. A check never gets it (its state is its
        // VALUE), which is why the flag is separate from Checked rather than another value of it.
        if (node.Current || node.Selected == true
            || (native.UIKitCheckAsSelected && node.Checked == SemanticCheck.On))
            traits |= UIAccessibilityTrait.Selected;
        // A heading is still static text with a trait ON TOP, which is what the rotor's "Headings"
        // setting walks. UIKit carries no LEVEL, so the depth is the outline's business and this
        // reports only that the element is one.
        if (node.HeadingLevel > 0) traits |= UIAccessibilityTrait.Header;
        // Fence: a field that fails its validation (node.Invalid, #1967) has no trait or property in
        // UIKit's public API (read in the iPhoneOS 27.2 SDK's UIAccessibility headers). WebKit answers
        // VoiceOver's private accessibilityInvalidStatus, which an app's own element does not, and
        // wording the state into the value would ship a word this framework leaves to the platform. So
        // VoiceOver hears the message the component announces when the error appears, and not the state.
        //
        // Fence: a password's field (node.Obscured, #2256) has no trait either. UIKit's public traits have no secure
        // text field among them (UIAccessibilityConstants.h, iPhoneOS 27.2 SDK), and its one public word for it is
        // UITextInputTraits' secureTextEntry, which VoiceOver reads from an element that is a UITextInput: Flutter's
        // text field element is one (TextInputSemanticsObject), and this element is not. The field's value is
        // already its dots, so the secret is never read out; VoiceOver names the field as a text field. Making the
        // element a UITextInput, as Flutter's is, is #2419.
        return traits;
    }

    /// <summary>What says that an element zooms (#1663): VoiceOver offers its own gesture for it, from iOS 17. Before that it is
    /// what a swipe up and down adjusts. The binding keeps this trait in another type than the rest.</summary>
    private static ulong ZoomOf(SemanticNode node) => node.Zoom is null ? 0
        : OperatingSystem.IsIOSVersionAtLeast(17) ? UIAccessibilityTraits.SupportsZoom.GetConstantValue() ?? 0
        : (ulong)UIAccessibilityTrait.Adjustable;

    /// <summary>
    /// UIKit's own constant for the trait <see cref="NativeRole"/> named. The set is CLOSED and
    /// grows only when somebody decides to speak a new trait, which is why the last arm throws
    /// instead of falling back to static text: a default here would reopen, one assembly along,
    /// exactly the hole that table was written to close (#249).
    /// </summary>
    private static UIAccessibilityTrait Trait(UIKitTrait trait) => trait switch
    {
        UIKitTrait.None => UIAccessibilityTrait.None,
        UIKitTrait.Button => UIAccessibilityTrait.Button,
        UIKitTrait.Link => UIAccessibilityTrait.Link,
        UIKitTrait.Image => UIAccessibilityTrait.Image,
        UIKitTrait.Adjustable => UIAccessibilityTrait.Adjustable,
        UIKitTrait.UpdatesFrequently => UIAccessibilityTrait.UpdatesFrequently,
        UIKitTrait.StaticText => UIAccessibilityTrait.StaticText,
        UIKitTrait.Header => UIAccessibilityTrait.Header,
        _ => throw new ArgumentOutOfRangeException(nameof(trait), trait,
            "A named UIKit trait with no UIKit constant beside it. Add the arm — an element that "
            + "announces itself as something it is not is the failure this refuses to make quietly."),
    };

    /// <summary>
    /// What VoiceOver reads after the name. A field's value is its text; a check's is "1" or "0" —
    /// UIKit's OWN contract for a toggle, which is why the announcement comes out as "on"/"off" in
    /// the user's language without this framework shipping either word.
    /// <para>
    /// Fence: iOS has no third state. A mixed checkbox announces its name and role and stops,
    /// rather than claiming to be on or off.
    /// </para>
    /// <para>
    /// A radio's check is no value: beside the button trait a "1" is read out as a number, and UIKit
    /// says which choice of a set is chosen with the Selected trait (<see cref="TraitsOf"/>).
    /// </para>
    /// </summary>
    private static string? ValueOf(SemanticNode node) =>
        node.Value ?? (NativeRole.Of(node.Role).UIKitCheckAsSelected ? null : node.Checked switch
        {
            SemanticCheck.On => "1",
            SemanticCheck.Off => "0",
            _ => null,
        });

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

/// <summary>
/// One element VoiceOver can land on — and ACT on: the double-tap runs the same handler a tap does,
/// and the swipe up/down on an Adjustable drives the same OnAdjust the desktop's arrow keys do.
/// Both resolve by the node's id against the CURRENT frame, so an element read a second ago still
/// acts on the control it named, while that control stands there, and never on one that took its
/// place.
/// </summary>
internal sealed class PhotonAccessibilityElement : UIAccessibilityElement
{
    private readonly int _id;
    private readonly bool? _expanded;
    private readonly Func<int, bool> _activate;
    private readonly Func<int, int, bool> _adjust;

    internal PhotonAccessibilityElement(NSObject container, SemanticNode node,
        Func<int, bool> activate, Func<int, int, bool> adjust)
        : base(container)
    {
        _id = node.Id;
        _expanded = node.Expanded;
        _activate = activate;
        _adjust = adjust;
    }

    /// <summary>
    /// Whether this element OPENS something, and whether it currently is open — iOS 18's own
    /// vocabulary, the twin of the web's aria-expanded and of AppKit's accessibilityExpanded. A
    /// control that discloses nothing answers Unsupported, which is a different answer from
    /// "closed" and the reason the node carries a nullable.
    /// <para>
    /// An older system simply never asks: the selector is the whole feature, so there is nothing
    /// to guard by version.
    /// </para>
    /// </summary>
    [Export("accessibilityExpandedStatus")]
    [SupportedOSPlatform("ios18.0")]
    public UIAccessibilityExpandedStatus ExpandedStatus() => _expanded switch
    {
        true => UIAccessibilityExpandedStatus.Expanded,
        false => UIAccessibilityExpandedStatus.Collapsed,
        null => UIAccessibilityExpandedStatus.Unsupported,
    };

    // The three gestures arrive as selectors on an informal protocol — UIKit has no managed
    // virtual to override here, so they are exported by name, which is what the runtime dispatches
    // on anyway.
    [Export("accessibilityActivate")]
    public bool Activate() => _activate(_id);

    [Export("accessibilityIncrement")]
    public void Increment() => _adjust(_id, +1);

    [Export("accessibilityDecrement")]
    public void Decrement() => _adjust(_id, -1);

    /// <summary>VoiceOver's zoom, which it offers on what has the trait of what zooms (#1663).</summary>
    [Export("accessibilityZoomInAtPoint:")]
    public bool ZoomIn(CGPoint at) => _adjust(_id, +1);

    [Export("accessibilityZoomOutAtPoint:")]
    public bool ZoomOut(CGPoint at) => _adjust(_id, -1);
}
