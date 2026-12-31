# The Element tree, and the theme it carries

> Decided by Edgar on 2026-10-14 for 1.0 ([#898](https://github.com/eQuantic/equantic-ui/issues/898)):
> the Element is built before the release ([#169](https://github.com/eQuantic/equantic-ui/issues/169)),
> and per-component theme slots ship in it ([#186](https://github.com/eQuantic/equantic-ui/issues/186)).
> This plan is the design the code follows, and no code is written before it is read. Section 2 was
> re-measured that day on main (`209a88cd6`) and supersedes the numbers of
> [ARCHITECTURE-AUDIT.md](ARCHITECTURE-AUDIT.md) section 5, which it started from.

## 1. What is decided, and why now

1.0 promises a contract: an app written against it keeps compiling and keeps answering the same
through the 1.x line. Two of the shapes it freezes are the context every `Build` receives and the
theme a component reads. The Element changes the first, from a bag of values into a position; the
slots change the second, from foundation tokens alone into a slot per component. Either change after
the cut costs a major, so both are taken before it.

The two were offered with a cheaper road each, and the road was declined, not the mechanism: the
Element deferred behind a contract with its seams taken out of it, and the slots arriving in 1.x as
default members. Both mechanisms appear below anyway, because the design uses them.

*How does Flutter solve it?* With three trees: the configuration (`Widget`), the persistent instance
(`Element`, which IS the `BuildContext`), and the render tree (`RenderObject`). We have the first
(`VisualNode`) and the third (`LayoutNode`). The middle one exists too, spread across string-keyed
stores and ambient channels, and this plan gathers it into one tree.

The two decisions are one design because of a single line of Flutter: `Theme.of(context)` walks up
from a position. A slot resolved per component needs a theme found per position, and that needs the
Element.

---

## 2. What stands in for the Element today

### Identity is four strings

A component, or the state of a node, is found by a string, and each target spells it its own way.

| Where | The string | Formed by |
|---|---|---|
| Photon | a path, `r/0/2/[key]`, and a component's identity `"{path}#{type}#{key}"` | `LayoutEngine.ChildPath`, `LaidOutChildren.PathOf`, `ComponentInstanceStore.Reconcile` |
| Server (SSR) | `Type#ordinal`, the ordinal counted per type in depth-first order (until #1477, which names a composed component by its position) | `ComponentExpansionScope.Enter`, `ComponentIdentity.Key` |
| Browser | `path#type#key` again, with a new root (`r0`, `r1`…) at every stateless boundary | `ComponentInstanceStore` in `instance-store.ts`, `lowerVisualNode` |
| DOM | `(tag, key, child index)` among siblings | the reconciler |

None of them is parsed; each is compared or looked up. Photon builds a child path at 24 places,
uses a path as a store key at 9 more in layout and 25 at paint, and scans the frame's regions by
string equality on 29 lines of `PhotonHost`, whose one parser (`IsAncestorPath`) decides focus
within. The browser's `lowering/` builds a path at 36 places and keys something by it at 17, of
seven kinds: retention, DOM attributes, module maps read after the commit, the code editor's caret,
element ids, the focus scope and one reconciler key. The server has no path at all: its components
are named by type and order.

A string is only as stable as what produced it. A Photon path renumbers when an earlier sibling
appears; a browser root renumbers when an earlier stateless boundary does; a server ordinal shifts
when an earlier component of the same type is added. The browser says it in its own comment: the
roots are "stable while the page structure is stable".

### State lives in stores, and most of them never forget

Photon keeps per-position state in six stores, twelve dictionaries and one set, lent each frame to
the layout pass: `ComponentInstanceStore`, `TransitionStore`, `ScrollStore`, `PresenceStore`,
`DragStore` and `InViewStore`. Two of them prune what left the tree, the instance store at the end
of a pass and the presence store at the end of a frame. The other four keep an entry for every path
they have seen, and a different node that later takes the same path inherits it: a list's scroll
offset, an animation's tracks, a drag, a visibility. So does the host's map of the code editor's
revealed versions, and the path cache, which nothing clears.

The browser keeps its stateful instances in a store per page and per island, its scroll, canvas and
in-view registries in module maps cleared per commit, and per-element state as expandos on DOM nodes.
The server keeps no instance: each request builds a fresh tree, and between two prefetch rounds it
carries a component's state across by copying its fields by name onto the next round's instance.

### Context is one object per walk, and channels around it

`ComponentContext` is a sealed class with a public constructor, holding the theme, the type scale,
the density and a text measurer. One instance serves a whole walk: a frame on Photon, a lowering on
the server. Its other members read ambients: `Route` reads `RouteValues.Current`, `InFlow` reads
`InFlow.Current`, `GetService<T>` reads `CapabilityScope`.

Those ambients are twelve `AsyncLocal` channels: seven in Primitives (`CapabilityScope`,
`RouteValues`, `InFlow`, `FaceResolution`, and three on `ComponentBoundary`) and five in Web (the
expansion scope, the style sink, the gradient sink, the reported density and the link policy). Two
more are process-wide statics with public setters: `Navigator.Handler`, where "the last host to take
it wins", and `UiDispatcher.Current`. The browser holds the same things as module globals.

### Work is the whole tree, every time

On Photon a `SetState` sets `NeedsRender`, and the next frame re-measures and re-builds the whole
tree from the root: there is no dirty subtree. `Build` runs inside measure, and more than once a
frame wherever a container measures twice (a stack, a box reflowing, a flex slot, a wrapped flex, a
grid probing its columns). Intrinsic sizing builds a component a third time, without reconciling
it, so a stateful child is measured with a fresh instance's state. The frame budget (`PerfHarnessTests`)
is a pooled ceiling of 72 KB, measured on a scene with no stateful component, so it says nothing of
the identity strings and store writes above.

On the server a prefetch round rebuilds the whole tree, up to five rounds. In the browser a nested
component's `SetState` calls its owner's invalidator, and the owner, a page or an island, lowers all
of itself again.

### What it already costs

Each of these is the string model's, and each goes with it:

- A stateful root gains one `StateInvalidated` handler on every Photon frame (#935): the instance
  store fires `InstanceRetained` again for an instance it already holds, and the host subscribes on
  every firing. Measured: 101 handlers after 100 frames.
- A node that takes another's path inherits its scroll offset, its transition tracks and its drag.
- In the browser a shell component is a new instance on every client navigation, mounted before the
  old one is unmounted. The layout survives only as DOM.
- Hot reload in the browser keeps the page root's fields and drops every nested component's.
- On the server, two prefetch rounds agree on a component only through a by-name field copy.

### What the pins say

`FlutterParityPinTests` asserts the gap: no `Element`, `BuildContext` or `ElementTree` type, no
`DependencyScope` or `InheritedScope`, and `GetService` on `UiComponent` as the stand-in for
`InheritedWidget`. Each slice below flips the rows it closes, in the same pull request.

---

## 3. The design

### 3.1 An element per node

An element is a position: a parent, a slot among its siblings, the configuration it holds now (a
`VisualNode`) and its children. Every node gets one, as in Flutter, and not only the components,
because the state that hangs off a position belongs to nodes as much as to components: a scroll
view's offset, a presence's entrance and exit, a draggable's drag, an in-view's visibility, a
transition's tracks, focus and the caret.

Three kinds cover the vocabulary:

- **`ComponentElement`**, for a `StatelessComponent` or a `StatefulComponent`. It builds.
- **`InheritedElement`**, for an `InheritedComponent` (3.4). It holds dependents.
- **`NodeElement`**, for every node of the vocabulary. It holds the node's own state slot, typed per
  node (`ScrollState` on a scroll view's element, `PresenceState` on a presence's, and so on).

A rebuild hands an element a new configuration, and Flutter's rule decides what happens: the same
runtime type and the same `Key` update the element in place; anything else unmounts it with its
subtree and mounts a new one. Keyed siblings are matched by key, unkeyed ones by slot. The state that
was a dictionary entry is a field of the element, so it dies with the element, and no other node can
inherit it.

One state outlives its element on purpose: a `Presence` that leaves animates out. Today the presence
store keeps the departed subtree's last draw commands and replays them until the exit finishes
(`PresenceMotionTests.Realizer_DepartedPresence_ReplaysAsPixelsOnly_ThenSettlesClean` pins it). With
elements the departure is the same, moved off the path: when a presence's element unmounts, its
components unmount at once and it takes no more input, and its last paint is handed to the owner as
a detached, paint-only exit, replayed at the departed position until the animation completes or the
user asked for reduced motion. Nothing in the exit can be built, pressed or focused, which is what
the test already asserts.

A `StatefulComponent` keeps the shape the parity audit calls SAME: one class, not two. Its element
retains the first instance it mounted, and every rebuild's fresh instance hands over its
configuration through `AdoptConfig`, which is what the instance store does today, keyed by element
instead of string. `OnMount` and `OnUnmount` run when the element mounts and unmounts, in that order
across a pass: what leaves unmounts before what arrives mounts.

That holds on a LIVE tree, Photon's and the browser's. A static render, the server's and an email's,
mounts its elements structurally and calls neither hook: both expand `Build` with no lifecycle
today, and a mount hook there would subscribe, set state or start work during a render whose output
is pinned. The browser keeps its hydration timing: a page's hooks run once the server's DOM has
been adopted, as they do now.

### 3.2 Build leaves layout

Today `Build` runs inside measure. With elements it runs in a build phase of its own, before
layout, and only for the elements marked dirty, as Flutter's `BuildOwner.buildScope` does. A
`SetState` marks its own element dirty and asks the host for a frame; the frame rebuilds the dirty
elements, then lays out and paints.

The dirty elements build shallowest first, ancestors before descendants, as `buildScope` sorts them by
depth: a parent that rebuilds hands its children their new configuration (through `AdoptConfig` for a
retained instance) or removes them, so a child built before its parent would be built twice or with
a stale configuration. A child its parent's build already rebuilt is no longer dirty and is skipped,
one that left the tree is dropped, and one marked dirty during the phase joins it in depth order.

Layout measures what the elements already built and builds nothing. A container that measures a
child twice measures one built subtree twice, and intrinsic sizing reads that subtree too, so a
stateful child is measured with its own state. A `NodeElement` owns its `LayoutNode` and updates it
in place, where today a frame produces a new tree of them; whether the pool is still needed
afterwards is measured, not assumed (section 5).

What leaves the host as a frame keeps today's contract. With `RecycleFrames`, which every shell
sets, the published frame is the live tree and the next frame overwrites it, as recycling does now.
Without it, the default that tests and tooling use, the host publishes a detached copy, so a frame
someone retained never changes, and `NodePoolTests.DefaultHost_NeverTouchesARetainedFrame` stays as
it is.

Nothing an app writes asks for constraints during `Build`, so moving it out of layout costs no
author anything. The one consumer that will (`LayoutBuilder`, which the parity audit lists as
blocked) gets a build in layout as an explicit element kind later, as Flutter's `LayoutBuilder`
does, not as the rule for every component.

### 3.3 The context is the element

`Build(ComponentContext context)` keeps its signature. What changes is what the argument is: one
`ComponentContext` per component element, created when the element mounts, a view of that position.

Every member it has today stays and becomes positional. `Theme` is the nearest `Theme` above it, or
the app's; `Route` is the page's route; `InFlow` is whether an interaction wrapper is above;
`Density` and `TypeScale` come from the root; `GetService<T>` resolves through the nearest services
above, which is the root's unless a subtree provides its own; `MeasureText` and `MonoAdvance` keep
the host's measurer.

Two members are added:

- **`DependOn<T>()`**, where `T` is an `InheritedComponent`: the nearest one above, and a
  registration, so this element rebuilds when it changes. `Theme`, `Route` and `InFlow` are read
  through it, so reading the theme makes a component a dependent of it.
- **`Find<T>()`**: the nearest one, with no registration, for a value read once.

The constructor leaves the public surface. A context is a position and only an owner can make one.
A test that needs one mounts a component through the testing harness (#294) instead of calling
`new ComponentContext(theme)`, which about 25 tests do today. So the constructor goes in the slice
that follows the harness, not in E1: until then the owner makes contexts and the tests keep theirs.

### 3.4 Inherited components, and what depends on them

`InheritedComponent` is a vocabulary type: a node with a child that holds a value for its subtree.
It answers `UpdateShouldNotify(old)`; when that is true after an update, every element that called
`DependOn` on it is marked dirty, and nothing else is. A `StatefulComponent` gains
`OnDependenciesChanged()`, called before its next build when one of its dependencies changed, as
Flutter's `didChangeDependencies`.

This is what turns the host-wide invalidation of section 2 into a targeted one. A navigation
changes the route; only what read the route rebuilds. A theme switch changes the theme; only what
read the theme rebuilds, which in practice is everything that draws, and that is correct.

The first inherited components are the SDK's own: `Theme`, the page's route, the interaction
wrapper's `InFlow`, and the services. An app's own come next, and they are what `#289` (shared state
beyond a component) builds on.

### 3.5 From ambient to positional

| Today | Becomes | Why it moves, or why it stays |
|---|---|---|
| `CapabilityScope` (`AsyncLocal`, set per request on the server, once per app on Photon) | the root element's services, overridable by a subtree | a capability is resolved from a position; the server's middleware outside the tree keeps the channel for server actions |
| `RouteValues.Current` (`AsyncLocal`) | the frame's route, read through the owner, which keeps its readers apart (E5b, #1395) | a navigation rebuilds only its dependents |
| `InFlow.Current` (`AsyncLocal`, saved and restored around a child) | an inherited value set by the interaction wrapper's element (#1412; the ambient went in E5b, #1395) | it is a subtree value, which is what an inherited component is |
| `ComponentBoundary` diagnostics, report and tally (three `AsyncLocal`s) | the owner's (3.6) | they belong to one tree, not to an async flow |
| `FaceResolution` (`AsyncLocal`) | stays | it is the text services' diagnostic, outside the tree |
| `Navigator.Handler` (public static, "the last host wins") | `Navigator.Of(context).Go(destination)`, the host found from the root | two windows in one process each navigate their own |
| `UiDispatcher.Current` (public static) | the owner's dispatcher | a `SetState` from a worker posts to the tree it belongs to |
| the five Web channels (expansion scope, style sink, gradient sink, density, link policy) | the server's owner for one request | they are one render's, and the request is the owner |
| the browser's module globals (active pass, ordinals, walk depth, theme, density, in-flow) | the browser owner's | the same, in the browser |

Under SSR the reason for `AsyncLocal` was concurrent requests on shared instances. An owner per
request removes the reason: nothing component-shaped is shared between requests, and nothing is
looked up from a flow.

### 3.6 The owner

Each tree has one owner, after Flutter's `BuildOwner`: the dirty list, the build phase, the
pass's unmount-then-mount order, the error boundary's report and tally, the dispatcher, and the
diagnostics. A Photon host owns one per window, the server one per request, the browser one per
document and one per island (`VisualNodeComponent`), and an email render one per message. The
browser's is the document's and not the page's, so it outlives a client navigation. A component test
owns one per `ComponentTester` (#1245), LIVE like Photon's rather than structural like the server's,
because a test draws one frame after another and drives input the way a browser does.

### 3.7 Per target

- **Photon.** The host keeps one element tree across frames. A frame runs the build phase for the
  dirty elements, then layout and paint over the `LayoutNode`s the elements own. The six stores
  become state slots on elements. The host's path fields (pressed, focused, the text being edited,
  the hover chain, the pan and the drag) point at elements, the hit regions carry an element
  instead of a path, and focus-within walks the parents instead of comparing prefixes. The shells'
  accessibility ids, which are paths today, become the element's id: an integer assigned at mount
  and kept while it lives.
- **Server.** A request mounts a tree structurally (no lifecycle, 3.1), builds it, and lowers it.
  A prefetch that completes marks its element dirty and rebuilds that subtree, with the element's
  own instance, so the by-name field copy between rounds goes.
- **Browser.** The runtime keeps the same element tree. Hydration builds it from the page and walks
  it against the server's DOM in the same order as today. The per-page stores, the module maps and
  the path attributes become element state and element ids.

  A client navigation changes the page's type, and by the rule of 3.1 that replaces the page's
  element with everything the page built. The dashboard built its frame inside each page until E3
  (every screen's `Build` called the frame, and the sidebar's open state was a field of each page),
  so a navigation patched its DOM position by position, and no instance survived. What survives a
  navigation is what sits ABOVE the page. *How does Flutter solve it?* go_router's `ShellRoute`: the
  shell is a route of its own, and the pages are its child. Here the app declares its shell once, in
  `Program.cs`, as a component with a slot the router fills with the page; the shell's element and its
  instance stay mounted across navigations, the page's element is replaced under it, and the old page
  unmounts before the new one mounts. E3 moved the dashboard sample's frame there, `ConsoleLayout`
  (#1129), which is its proof.
- **Email.** A message mounts a tree once, structurally, lowers it and discards it.

### 3.8 The strings that stay, at the seams

Some identities cross a boundary, and a boundary needs a string. They stay, computed from the
element when crossing and never used as an address inside a tree:

- the hydration payload's key, which was `Type#ordinal` while both sides counted in the order their
  lowering met a component. Once the browser builds through the engine it has to hand the data over
  before a component builds, and the build order and the lowering order part at an adaptive node's arms
  and at a deferred layer, so a component the page composes is named by its position (#1477):
  `r{tree}/{type}@{slots}`, the slots read off the element (`Element.SlotsBelow`), the same chain the
  capture below keys by. A page's own component keeps `Type#0`;
- hot reload's capture, which can now carry every stateful element's fields instead of the page
  root's alone. Not under the hydration key: its bare slots hold because the server and the browser
  render the same tree, and an edit is exactly what changes the tree between a capture and its
  replay, so an inserted component or two keyed siblings that swapped would hand one component
  another's fields. The capture keys each element by its position as a chain from the root, every
  step its component type and its key or, unkeyed, its slot among siblings of that type. The replay
  restores an element only when its chain and its type match exactly, and an element with no match,
  or with more than one, starts fresh;
- the shells' accessibility ids, as the element's integer id;
- the visual editor's `VisualNode.Origin`, which identifies source, not position, and is unchanged.

### 3.9 Written once, transpiled

The instance store exists twice today, in C# and in TypeScript, and the two already differ: one
store per host against one per page and island, a root `r` against `r0`, `r1`…, an event against a
hook. The element engine is written once, in C# in `eQuantic.UI.Primitives`, and transpiled into the
runtime like the code editor's engine (`eQuantic.UI.Code`). The realizers drive it through a narrow
interface, as they drive the code editor through `ICodeSurfaceModel`, and none of them reimplements
it. The first slice measures what stops eqc from transpiling it, and closes that before anything
else depends on it.

### 3.10 The theme slots

Measured: of the 58 components, 51 read the theme. What they read is foundation: colours by role,
`Colors(variant)`, `Shape`, `Type` and `Elevation`. What makes each one look like itself is written
in the component, as constants and literals (the button's minimum width of 64, the tab bar's height
of 48 and its indicator of 3, the dialog's maximum width of 480 and its paddings, the chip's label at
13 over 16 in weight 600), and in `Sizing`, a static ladder of control sizes no theme reaches.
`MaterialTheme` repaints every colour and every radius and cannot change a control's height. No
component takes a style of its own: an author's knobs are selectors (`Variant`, `SizeVariant`, a
kind), not values.

**What a slot is.** One record per component family (`ButtonTheme`, `InputTheme`…), every member
nullable, meaning "the component's own default", and every member data: numbers, tokens, enums, and
tables keyed by `SizeVariant`, `Variant` or `Density` where the component varies by them. No
delegate, because a slot crosses to the browser as JSON (below).

`Density` is not optional where the component reads it today: the ladder's height, padding, label
size and hit target vary by size AND density (a medium control is 40 comfortable and 32 compact), and
so do the switch and the selection box. A slot entry for such a value holds both densities, the
component picks with `context.Density` as it does now, and the browser's JSON carries both, because
the density is the browser's to report and can change after the server wrote the shell.

**What it carries.** What the component hard-codes that is LOOK: heights, paddings, gaps, minimum
and maximum sizes, border widths, the shape, the colours per state, the label's type and the
elevation. What is BEHAVIOUR stays the component's: thresholds, durations, counts and windows
(`PullToRefresh.Threshold`, `Pagination.Window`).

**Where it lives.** On `IAppTheme`, as a default member per slot that answers null
(`ButtonTheme? Button => null`), which is how `MonoFamily`, `Data` and `Code` arrived: every theme an
app wrote keeps compiling, and eqc carries a default of `IAppTheme` into a theme's twin (EQ1008). The
SDK's two themes fill them: `PhotonTheme` with today's constants, which become the design system's
instead of each component's, and `MaterialTheme` with Material 3's component specifications. One
slot is shared rather than per family: `Controls`, the ladder `Sizing` holds today (height, padding,
label size, gap, icon and radius per `SizeVariant`, and per `Density` where `Sizing` varies by it),
so a theme that changes how tall a control is changes every control of that size at once, which is
the rule `Sizing` states.

**A part's whole look, and a colour that names a role (#2568).** A slot states a part of a component as one
`PartStyle`: its padding, fill, ink, outline, shape, elevation, opacity, content type and icon size, transition,
and a `PartDiff` for each of hover, focus, pressed and disabled. A colour in it is a `ThemeColor`, which names a role
of the theme (`ColorRole`) or states a token, and is resolved where the component builds. So a recipe that means a
role names it, where a single colour member of a slot is left null for the component to read. A component lays the
look over the box it built with `PartStyle.ApplyTo`. A slot record's fallback is a static `Default` of the record,
stated in roles, and never literals in the component. `ButtonTheme` is the first to take this shape: `Container` is a
look per `Variant` (`VariantStyles`), and `Button` decides nothing by the variant. A nearer layer wins over a farther
one, its `All` included: the button's own style (its variant's member, then its `All`), then the theme's slot (the
same two), then `ButtonTheme.Default` (the same two). A recipe that names a `Role` and no `Type` takes the role's
weight and tracking and the size of the button's ladder, and `BorderColor = ThemeColor.None` erases the outline.

**A state's shape and size, and the control a part follows (#2569, #2602).** A state's diff states the box's
corners (`StyleDiff.CornerRadius`) and the box's own width and height, on a box that states both of its sides as
numbers. A part's look mirrors them (`PartDiff.CornerRadius`, `.Shape`, `.Width`, `.Height`) and states the size a
state replaces (`PartStyle.Width`, `.Height`). The box is resized about its centre, what it holds is laid out in it,
nothing around it moves, and both glide on the geometry channel (`StyleChannels.Size`). A box takes its hover, its
focus and its press from the nearest control around it, a `Pressable` or a `Control`, the node by which a control of
several nodes (a field, a slider) says it is one; a disabled control's boxes show no state. A part with a look of its
own is a member of the slot beside the container (`ButtonTheme.Icon`), drawn in a box of its own. What a control IS
(selected, disabled, in error) stays a look laid over when the part is built.

**The order.** A component resolves each value, and the first that answers wins:

1. the instance's own argument, where the component has one;
2. its family's slot in the nearest `Theme` above it (`context.Theme` is positional, E5);
3. for a sized control, the `Controls` slot of that theme;
4. the component's default, today's constant or `Sizing` rung.

At every step a value that varies by density is read at `context.Density`, so a slot never bypasses
the compact layout the fallback would have given.

The precedent was already in the tree three times: `Text.StyleOverride ?? theme.Type(role)`, a code
decoration's colour or its kind's, and a Markdown's own `Style` ahead of its defaults, which E6d made
the `Markdown` slot's first step.

**A subtree.** `Theme(theme, child)` overrides the theme below it, and `theme.With(button: …)` builds
the override from the current theme with a slot laid over its own, member by member, so naming one
value keeps every other the design system set. `With` is the SDK's, a member that forwards every
other member, defaults included. The decorators apps write today forward the
abstract members and leave the defaults to the interface: one wrapped around `MaterialTheme` would
lose its slots.

**Crossing to the browser.** The browser builds its theme from the JSON the server writes into the
shell, not from the app's theme class. The slots cross in it, and so must everything a theme
answers. Today `Code` does not: a code palette an app overrides reaches the server and Photon and not
the browser (#936). E6 holds the rule for every member of `IAppTheme`, and the bridge's pinned JSON
proves it.

**The families for 1.0**, from what the components hard-code today:

| Slot | Components it styles |
|---|---|
| `Controls` | every sized control (the `Sizing` ladder) |
| `Button` | Button, and the Buttons that Dialog, Banner, Pagination and the forms build |
| `IconButton` | IconButton |
| `Input` | TextInput, SearchField, Select, TimePicker |
| `SelectionControls` | Checkbox, RadioGroup, Switch, Slider (not `Selection`, which is the colour of selected text) |
| `Segmented` | SegmentedControl, Stepper |
| `Chip` | Chip |
| `Navigation` | Tabs, BottomNavigation, NavigationRail, AppBar, Breadcrumb, Pagination, PageIndicator |
| `Modal` | Dialog, BottomSheet, Drawer (not `Surface`, which `IAppTheme` already names as a colour and the theme's JSON already writes as `surfaces`) |
| `Menu` | Popover, Menu, Tooltip |
| `Notice` | Toast, Banner, CookieConsent |
| `Progress` | ProgressBar, PullToRefresh, Skeleton |
| `Card` | Card |
| `List` | ListItem, List, Divider, Accordion, SwipeableRow |
| `Table` | Table, DataTable |
| `Badge` | Badge, Avatar, EmptyState |
| `Calendar` | Calendar, DatePicker |
| `Markdown` | Markdown |

The code editor, the document and the charts already had theirs (`Code`, `MarkdownStyle`, `Data`),
and E6 brings them under the same rules: `MarkdownStyle` became the `Markdown` slot, a
`MarkdownTheme` that a document's own `Style` still comes ahead of, and all three cross.

### 3.11 What an app sees

- **Unchanged:** `Build(ComponentContext context)`, `SetState`, `OnMount`, `OnUnmount`,
  `AdoptConfig`, `Key`, the factories, and every member `ComponentContext` has today.
- **New:** `InheritedComponent`, `ComponentContext.DependOn<T>()` and `Find<T>()`,
  `StatefulComponent.OnDependenciesChanged()`, `Theme(theme, child)`, the slots on `IAppTheme`,
  `Navigator.Of(context)`, and a shell declared once in `Program.cs` (3.7).
- **Gone from the public surface:** `ComponentInstanceStore`, `NotifyMounted`, `NotifyUnmounted`
  and `StateInvalidated` (the host's, never the app's), the constructor of `ComponentContext`,
  `Navigator.Handler` and the static `Navigator.Go`, the setter of `UiDispatcher.Current`, and
  `RouteValues.Current` and `InFlow.Current` (E5b, #1395). Nothing in `samples/` calls any of them.

The preview's rule applies: each goes in the pull request that replaces it, and each is a
`*REMOVED*` line in the release's notes.

---

## 4. Slices

Each slice is its own OpenSpec change and pull request, and each proves itself the same way: the
outputs already pinned stay byte-identical (the SSR fixtures, the goldens, the transpiled pins and
the hydration contract), the slice's new behaviour has tests that fail on the code before it, and
the parity rows it closes flip.

1. **E1, the engine and Photon's instances.** `Element`, the three kinds, the owner and the build
   phase, written once in C# and transpiled; Photon mounts its tree through it, and
   `ComponentInstanceStore` goes. Closes #935 by construction. Proof: the native suites and goldens
   unchanged, retention by element across rebuilds and keyed moves, the unmount-then-mount order,
   and the frame budget measured on a scene that has stateful components.

   **Landed** (#950, `openspec/changes/archive/2026-10-17-one-element-per-position`), with four
   deviations, each for a reason found while building it:
   - Two kinds, not three. `InheritedElement` arrives with `InheritedComponent` in E5: a kind with no
     node to hold is code no test can reach.
   - The engine is `[ServerOnly]` until E3, because no browser code drives it yet. Run through eqc as
     an app's code, it is refused in three places, which E3 starts from: the visitor that names a
     node's children (`ChildSlots`), whose forty-one `Visit` overloads lower to one `visit()`
     (EQ1007); `GetType()` in Flutter's `canUpdate` (EQ2004); and `GetType().Name` in a message.
   - Only what a `SetState` marked builds, but every request for a frame other than a `SetState` and
     motion still rebuilds every component: the host routes input into models a build reads without
     a `SetState` (a code editor's controller, a spreadsheet's) and addresses them by path. E2, which
     points the regions at elements, can narrow it, and did (#976).
   - An overlay's child and an anchored panel are DEFERRED slots, built when the realizer shows their
     layer, because the realizer decides whether it shows (`Open` with motion, the hover it reads at
     paint). A slot not shown in a frame leaves the tree when the frame ends.

   Measured with recycled frames, main against the change: the dense scene 64.2 KB to 38.3 KB a
   frame (its 24 buttons were built on every frame), a stateful dashboard 98,480 to 28,742 bytes.
   Building it also found that the host's end of frame wrote a request made after the build over
   with "nothing moves", so a list's first window waited for the next input; the request survives
   now.
2. **E2, Photon's node state.** The five other stores become state slots, the presence exits move
   to the owner as detached, paint-only replays, the host's path fields become element references,
   the shells' accessibility ids become element ids, and the path cache goes. Proof: a node that
   takes another's position starts with its own state, and the presence tests pass unchanged.

   **First half landed** (#975, `openspec/changes/archive/2026-10-18-node-state-lives-on-its-element`):
   what a node keeps between frames lives on its element (`NodeElement.State`, released when the
   position leaves), what was left of each store is the host's clock for it (`ScrollClock`,
   `DragClock`, `TransitionClock`, `PresenceClock`), and the scroll and drag regions carry the
   element. Two deviations, each for a reason found while building it:
   - The exits are held by the host's presence clock, not the owner: they are Photon draw commands,
     and the owner is written for every target. A presence's state hands its last paint to the clock
     when its element leaves, and the realizer ends the frame on the owner before it draws the
     exits, so a layer that closes fades from the frame it closed in.
   - `InViewStore` goes with nothing left of it: an `InView` reports in a tree that is drawn again,
     a frame realized with a live owner, as the lifecycle hooks run.

   The scroll region keeps its path beside the element until the second half (#976), for the
   containment questions the host still asks by path. Measured with recycled frames, main against
   the change: a new scene, the dense scene's cards gliding everything inside a scroll view, 73,669
   to 39,133 bytes a frame, because its tracks were found by strings formed every frame; the dense
   scene 38.3 to 38.1 KB, the stateful dashboard 28,742 to 28,534 bytes, a layer 498 to 482.
   Unpooled, the dense scene is 88.7 KB a frame, so the layout node pool still saves about 50 KB a
   frame and keeps its place.

   **Second half landed** (#976, `openspec/changes/archive/2026-10-18-the-host-addresses-elements`):
   the host finds a control by its position. The regions and the focus stops carry the element; the
   press, the focus, the field being edited and the hover chain hold it; containment walks the
   parents and stops at a layer, as a path's prefix did; and the shells name a node by
   `SemanticNode.Id`, an integer each position takes from its owner when it mounts (`Element.Id`),
   with a linked run named by an id its paragraph's position keeps (`NodeElement.PartId`). The path
   is gone from the layout, the realizer and the host. A frame after input builds what its handlers
   marked with `SetState`. A field's or a surface's handler that calls none gets a frame that
   rebuilds every component, because a Photon field draws the app's value and the host cannot see
   where it lives (`BuildOwner.Marks` counts every `SetState`, and #996 would have the field keep
   what was typed, as a browser's input does). An invalidation, a resize, a density change and a hot
   reload still rebuild every component. Two defects it found:
   - A press, the focus and the hover passed to whatever node took their control's place, because a
     path is a place: a page replaced under the focus handed it to the new page's button, and a key
     changed on a slot that holds one child left a press on the newcomer, so a release ran a handler
     nobody pressed. A focus whose position leaves is now forgotten, as a browser's is.
   - The dispatcher woke a host with `Invalidate`, so every result a worker posted rebuilt every
     component. It asks for a frame now, and the work marks what it changes.

   Measured with recycled frames, main against the change: a frame after a press on one card of the
   stateful dashboard 94,190 to 31,246 bytes; the dashboard at rest 28,534 to 28,718, its 24 focus
   stops carrying an id beside the element where they carried a path; unpooled, the dense scene 88.7
   to 86.8 KB. Two non-goals stay open. Matching a list's unkeyed children from both ends, as Flutter
   does, belongs to E3: a write-once component has to keep its state the same way on both targets,
   and the browser matches by index until E3 drives it with the same engine. And Android's virtual
   view id stays the node's index in the frame's semantic list, which leads to its id, until the
   provider makes it stable.

   **The field followed** (#996, `openspec/changes/archive/2026-11-09-a-photon-field-keeps-what-was-typed`): a field's
   position keeps what was typed (`FieldText`), and the field shows it until the page builds it again,
   when it shows what the page holds, whether or not that value changed. That is the rule the web
   settled in #1026, not "take the app's value only when it differs", which left typed digits over a
   field its page had reset. A key now builds what the field's handler marked and nothing else; the
   rebuild of every component stays for a code surface's or a spreadsheet's handler that calls no
   `SetState`. Measured with recycled frames: a frame after a key typed into a field whose form keeps
   the value without `SetState`, above the stateful dashboard, 96,992 to 30,864 bytes.
3. **E3, the browser.** The runtime's stores, module maps and path attributes move onto the
   transpiled engine; hydration builds the element tree; the shell an app declares in `Program.cs`
   stays mounted across client navigations, and the dashboard sample moves its frame into it. Proof:
   the runtime's own suites, the hydration contract, the sidebar's state across a navigation, and a
   page that still builds its own frame patching as it does today.

   **E3a, the engine into the runtime (#1127), split in two.** Its first part landed
   (`openspec/changes/archive/2026-11-09-the-element-engine-is-written-in-what-eqc-translates`): the
   engine is written in what eqc translates, and a test holds it there.
   - `ChildSlots` is one switch over `NodeKind` with a typed read per arm, not a visitor. The
     guarantee the visitor gave moved to a test that mounts one instance of every concrete
     `VisualNode` through an owner, so a kind with no arm fails by name.
   - The owner is handed how a component builds, as Flutter's is handed `onBuildScheduled`, and
     `ComponentBoundary.Owner()` hands it the boundary every .NET target builds through: the first
     step of 3.6, and the engine no longer names a host-only class. It is the one signature an app
     meets, against section 4's promise: a test that mounted a component through `new BuildOwner()`
     makes the owner with `ComponentBoundary.Owner()`, because an owner with no build is not one a
     test can be handed.
   - With the visitor gone a fifth refusal showed, `Array.Empty<T>()`, and the arm is written
     without it.

   Then the modules eqc wrote failed the runtime's `tsc`, which no slice had foreseen: six emission
   defects of eqc's, one silent (a member named `Component` read bare was written `this._component`,
   so a read from outside the class saw its default), filed under the bug sweep (#1299, #1303 to
   #1307); and a browser component model that differs from the one the engine drives (a component is
   no `VisualNode` there, and its stateful component has no `MountedAt`, `Place` or `Leave`). The
   engine stays `[ServerOnly]` until E3a-3 (#1301) brings the browser's component to it, and
   `ElementEngineTranspilesTests` passes the engine through eqc meanwhile, so nothing written into
   it can go unseen. Photon's frame, main against the change: allocation identical to the byte in
   every scene of the perf harness, the dense scene's realize p50 within noise.

   E3a-3 starts with a slice of its own, because it changes how the browser builds every component
   without state: **a component is a node in the browser too**
   (`openspec/changes/archive/2026-11-10-a-component-is-a-node-in-the-browser`). The engine's position
   for a component is a node, and in the browser only a stateful component carried
   `nodeKind = 'component'`; a stateless one carried none on purpose and rendered itself through the
   lowering's mixing seam. The runtime gains `UiComponent` between the web `Component` and the two
   kinds, its kind at run time and the node's members held to `VisualNode` by a type test, and a
   stateless component takes the `component` arm a stateful one takes. `HtmlElement` stays outside,
   as in C#. No server-data ordinal moves, measured on a mixed page and on a client navigation with
   the old routing put back, and the boundary contains what it contained.

   Then **the engine runs in the browser**
   (`openspec/changes/archive/2026-11-11-the-element-engine-runs-in-the-browser`), which closes E3a. The
   engine leaves `[ServerOnly]`, its modules are pinned beside the other engines' and accepted by the
   runtime's `tsc`, and twelve of `ElementTreeTests`' cases run on .NET and on the transpiled engine with
   equal traces. They found what the browser's components lacked: C#'s empty `AdoptConfig` default, and
   the position a stateful instance is mounted at, whose `Place` and `Leave` became `EnterPosition` and
   `LeavePosition` because a JavaScript class has one namespace and two library components already had a
   private `Place`. A library module that extends a sibling now imports the base from its module, since
   the runtime's aggregator defines a re-export only once the barrel has loaded. eqc met one more
   emission defect on the way (#1396, a downcast to a type whose member is inherited), fixed by the bug
   sweep. The inherited value (#1412) landed first, so its position crosses with the rest, and the
   runtime's context gained what C#'s did there: a context made for a position reads the theme, density
   and type scale from its owner's frame and registers the position as their reader, and answers InFlow
   from the tree. The twelfth case holds it: a frame with another density builds what read it and nothing
   else. A construction of the context met #1475 in eqc's imports, fixed by the bug sweep. The served
   runtime grows by the engine's modules, recorded in its budget.

   **E3b, the browser builds through the engine (#1128), split in three.** Its first slice, **the browser
   builds through the element engine** (#1453,
   `openspec/changes/archive/2026-11-12-the-browser-builds-through-the-element-engine`), replaces the browser's
   `ComponentInstanceStore` with the engine's owners, one per root a render lowers, kept by the page:
   the lowering lowers what each position built, a nested `SetState` marks its own element and the owner
   builds that element alone, mounting and unmounting come from each owner's `EndFrame`, and hydration
   builds the element tree before it walks the server's DOM. It met what the plan had not foreseen
   about server data, and took it in the same pull request (#1477): once the browser builds through the
   engine it has to hand a component its data before it builds, so it could only count `Type#ordinal`
   in build order while the server counted as its lowering met a component, and the two orders part at
   an adaptive node's arms and at a deferred layer. So every arm of an adaptive node is a position on
   the web, which draws them all behind its gates (`BuildOwner(…, holdsEveryArm)`, and no window size
   class or width decides an arm there; since #1783 the browser holds every arm only until the page has
   hydrated, then the one its window resolves, at the same slot), and a composed component's data is keyed by where it stands,
   `r{tree}/{type}@{slots}`, read off the element on both sides (`Element.Slot`, `SlotsBelow`,
   `BuildOwner.Building`); 3.8 says why. eqc met one more emission defect on the way (#1483, a `for`
   head's declared type), fixed by the bug sweep. E3b-2 (#1454) moves the path attributes and the
   per-commit maps onto elements, and E3b-3 (#1455) relowers a dirty element's subtree alone.

   **E3b-2, the browser keeps a node's state on its position** (#1454,
   `openspec/changes/archive/2026-11-13-the-browser-keys-its-state-by-element`). The seven attributes
   that carried a node's lowering path, and the ids and keys formed from one, carry the integer id of
   the node's position. What the after-passes remembered between passes lives on the position's state,
   as Photon keeps it (`node-states.ts`, the twin of `NodeStates`): the scroll, table, in-view and
   canvas passes, and the code editor's last reveal, which a module map nobody cleared held before. The
   state records the DOM element it adopted, since the reconciler matches a DOM element by tag and
   place and can hand it to another node, and a node handed one starts at its own offset. It lets go of
   its observers when its position leaves the tree. The engine takes its ids from a count it can be
   handed (`ElementIds`), and the browser hands one to every owner of the document, so two roots never
   give one id twice. The path the lowering threads stays for one reader, the cell ids of a table and a
   grid, which cross to the server as a string (3.8). eqc met one more emission defect on the way (#1464,
   an interface tested as a null check), fixed by the bug sweep. The served runtime stays inside its
   budget.

   **E3b-3, a dirty element in the browser lowers its own subtree** (#1455,
   `openspec/changes/archive/2026-11-13-a-dirty-element-relowers-its-own-subtree`). After E3b-1 a nested
   `SetState` built its own element alone, but the page then lowered all of itself and the reconciler
   read the whole page. Now each component's position keeps what it lowered to and what it lowered with
   (`lowered-records.ts`): its root as its own lowering left it, the same root as the page drew it, its
   inputs and the record above it. A render the page's owners asked for builds the marked positions,
   lowers each component that built alone, does again what its parents did to its root, and patches only
   the DOM that root drew (`RenderManager.patch`). What a parent did is read off the two roots and
   replayed only where the replay gives back the drawn root exactly. A component a parent read or walked
   into (a shortcut's marker, a box sized from its child, an anchored menu's numbered rows) is lowered with
   the nearest record above it that nothing reached into, the page in the end, which lowers whole as
   before. A parent that decides by one thing about all its child holds (whether a Tab stop is in it, whether it
   is one control) asks through `ask`, which keeps the question and the answer with each component it was
   answered through: the component answers again when it is lowered alone, and the page lowers whole only when
   the answer changed (#3383). `patched-as-whole.spec.ts` puts every kind of node around a component that
   changes what it draws. The shortcuts a patch lowered again give way to the ones they declare now, and every
   other binding stays. The DOM a patch leaves is the DOM a whole lowering leaves, which every spec of the slice
   compares. The served runtime grows by the records and the replay, recorded in its budget.
4. **E4, the server.** An owner per request; a prefetch rebuilds its subtree; the five Web channels
   and the Primitives ones the tree owns move to the owner. Proof: the SSR fixtures unchanged, and a
   prefetch round that keeps a component's instance.

   **Started by the component tester** (#1245), which needed the realizer half first:
   - `WebRealizer.LowerFrame` lowers a frame of a live tree from its positions: a component from what
     its position built, a layer shown in its deferred slot before it lowers, an adaptive arm the
     element does not hold lowered as a tree drawn once. Its first frame is `Lower`'s markup byte for
     byte on every component parity case at every size class, save hydration's unmeasured mark,
     which counts what each component's build asked the measurer and so belongs to the owner: E4
     attributes it from a measurer the request owner keeps. The frame is a field of the lowering,
     not a channel. Its public form is provisional, and E4 decides it.
   - In a frame, the expansion scope is handed the instance a position keeps, so a discovery round
     asks the instance the next frame draws.
   - `Element.VisitChildren` walks a tree from outside the engine, and `ComponentElement.MarkNeedsBuild`
     is public: the tester's prefetch marks the position that loaded and only that subtree builds,
     this section's rule. Rebuilding everything instead loses a stateless component's data, and a
     test fails on it.

   What remained E4's: the owner per request, the channels moving onto it, and the mark's
   attribution. It is split in two, E4a (#1403) and E4b (#1404).

   **E4a, the server draws a write-once page through an owner for the request**
   (`openspec/changes/archive/2026-11-11-the-server-draws-a-page-through-an-owner-for-the-request`):
   - The server keeps a structural `MarkupHost` for the request, and each prefetch round is a frame
     of one tree: a component that loaded has its position marked, only that subtree builds again,
     and the instance that loaded is the one drawn. The rounds are `ServerDataRounds`, which the
     component tester runs too, so the two cannot drift. Since #3117 a component that loads is
     not built before that: the frame that finds it leaves its position empty.
   - `MarkupHost` replaces the provisional `WebRealizer.LowerFrame`. Its components build through
     the boundary with a fontless measurer that notes which build asked
     (`ComponentBoundary.BuildAtDepth` is public for it), so a frame writes hydration's unmeasured
     mark on the elements a tree drawn once does, and the parity fixture compares the first frame
     whole.
   - A client navigation's discovery runs the same rounds through the same kind of host, so E5b
     can take the route off the async flow without leaving a navigation behind it.
   - An escape-hatch page makes its write-once bridges anew on every render, so they have no
     position to keep an owner at, and stay trees drawn once with what loaded put back by name.
     E5b owes them a route of their own (noted on #1395).
   - The server cannot see the window, so its tree resolves an adaptive node for `Expanded`: the
     markup is the same for every class, and the class decides only which arm keeps its instances
     between rounds.

   **E4b, a request's render channels live on its owner** (#1404,
   `openspec/changes/archive/2026-11-11-a-requests-render-channels-live-on-its-owner`):
   - The web's five channels and the reported density are one `RenderChannels` a render is handed:
     the server makes one for each prefetch round and each discovery, and `MarkupHost.Lower` hands it
     to the lowering visitor. The six `AsyncLocal`s go.
   - The escape hatch's bridge is the one reader of an ambient: an `HtmlElement`'s `Render()` takes
     no parameter, so the server arms the round's channels around such a page
     (`RenderChannels.BridgeWith`) and the bridge reads them there.
   - `AmbientChannelsTests` names every `AsyncLocal` the source keeps with its reason, and the list
     may only shrink.

   **E4c, a tree's error boundary is its own** (#1452,
   `openspec/changes/archive/2026-11-12-a-trees-error-boundary-lives-on-its-owner`):
   - `ComponentBoundary` is an instance, one per tree, and the tree's owner is made from it: its
     diagnostics, report and tally are the tree's. The expansion walk keeps its thread-static depth,
     and the email's walk keeps `Enter`, which has no boundary.
   - The server keeps one for a request and hands it to the request's `MarkupHost` and each round's
     `RenderChannels`. A Photon host keeps its window's (`PhotonHost.Boundary`), which every shell
     arms with the app's report (`PhotonApplication.ArmBoundary`) and reads beside its frame summary.
5. **E5, inherited components.** `InheritedComponent`, `DependOn`, `Find`,
   `OnDependenciesChanged`, dependency-driven rebuild, `Theme`, the route and `InFlow` as inherited
   components, `Navigator.Of`. Proof: a change rebuilds its dependents and nothing else, on both
   targets.

   **E5b, the web and the server inherit the theme, the route and InFlow** (#1395,
   `openspec/changes/the-web-and-the-server-inherit-the-theme-route-and-inflow`):
   - `DependOn<T>()` and `Find<T>()` cross to the browser with `T`'s twin as their argument, and the
     runtime's position looks the type up with `instanceof`.
   - The route is the frame's: `ComponentContext` takes it, a position reads it through its owner,
     which keeps the route's readers apart from the frame's, and a navigation within one page type
     rebuilds what read the route and nothing else, on .NET and in the browser.
     `RouteValues.Current` goes: the server registers the request's route in its services
     (`AddRequestRoute`) for code outside the tree, a prefetch among it, and an escape-hatch page's
     bridges are drawn with the round's route (`RenderChannels.Route`), which E4a left owed.
   - `InFlow.Current` goes: a position answers from the tree, and the web visitor hands a component
     it expands without a position the wrapper's flag in a context of its own.
   - `new Theme(value, child)` is the vocabulary's inherited theme, and `context.Theme` reads the nearest
     one above, or the frame's. A message draws a `Theme`'s child in the theme it holds, in both its
     alternatives, since the email walk has no positions to look it up from. A colour a realizer
     picks for a node by itself (a field's text, a caret, an elevation's shadow) still reads the
     frame's theme on the web, the server and Photon, so the server's markup and the browser's
     lowering agree; following the nearest `Theme` there is owed (noted on #1395).
6. **E6, the theme slots.** Section 3.10, on the inherited theme of E5.

E1 to E5 are [#937](https://github.com/eQuantic/equantic-ui/issues/937), and E6 is
[#938](https://github.com/eQuantic/equantic-ui/issues/938), both under the 1.0 epic.

E1 to E4 change no public signature an app calls; E5 and E6 add to it.

---

## 5. Measured before each slice

- **What stops eqc from transpiling the engine** (E1), before the engine is written against it.
- **Allocation per frame** with a stateful scene added to `PerfHarnessTests` (E1 and E2), before and
  after, and whether the `LayoutNode` pool still earns its place once nodes are updated in place.
- **Allocation per request** on the server, before and after (E4).
- **The served runtime's size**, which its budget fails (E3).
- **Hydration on a real browser.** `tests/e2e` proves it, in the merge queue's `browser` job (#286); E3
  asks for that job on its branch before and after, and says so in its pull request.

---

## 6. Not in this plan

- ~~`GlobalKey`, the element that moves between parents.~~ Landed outside the plan (#797), when an
  adaptive node's two arms needed one screen: a keyed position that leaves is parked for the build, and
  one that still stands elsewhere is taken from its parent, as Flutter's `_retakeInactiveElement` does.
- `InheritedModel`'s aspects, a dependency on part of a value. The first inherited components are
  small enough that rebuilding all their dependents costs nothing worth the API.
- `FocusManager` and the rest of `PhotonHost`'s split (the audit's step 11): the element tree makes
  it easier, and it stays its own work.
- `LayoutBuilder` (3.2), after E2.
