# element-tree Specification

## Purpose
How a live tree keeps what belongs to a position (a component's instance, a node's state) by the
position itself, when its components build, and in what order they mount and unmount, so state belongs
to where it stands rather than to a string a frame happens to spell the same way.

## Requirements

### Requirement: A position keeps its stateful instance

On Photon each node of the live tree SHALL hold a position, an element, and a `StatefulComponent`
SHALL keep the instance its position first mounted for as long as that position lives. A rebuild that
hands the position a node of the same runtime type and the same `Key` SHALL keep the element and its
instance, and the fresh instance's configuration SHALL reach the kept one through `AdoptConfig`. A
node of another type or another key SHALL replace the element, and its instance SHALL start fresh.
Among the children of a `Row`, a `Column`, a `Stack`, a `Grid` and a `Navigable`, a child with a key
SHALL be matched by its key wherever it moves, and a child without one by its index. A child no old
child can be, because none held its key or the one that held it is of another type, SHALL be made
without being compared with each old child (unless a key repeats among them), so replacing every
member of a list SHALL cost what building the list and letting the old one go cost. The owner SHALL
count every comparison it makes of an old node with a new one (`BuildOwner.Comparisons`), so the
matching's part of that cost, the pass over the old children that a key spares, is read as a number
of comparisons, the same on a quiet machine and a loaded one.

#### Scenario: A parent rebuilds

- **WHEN** a page holds a stateful counter that was pressed three times, and the page rebuilds with a
  fresh counter whose label changed
- **THEN** the counter shows three presses and the new label

#### Scenario: Keyed rows swap

- **WHEN** a column holds two stateful rows keyed `a` and `b`, row `a` was pressed once, and the
  column rebuilds with `b` before `a`
- **THEN** the row keyed `a` still shows one press, now in second place, and `b` shows none

#### Scenario: A key inserted at the front

- **WHEN** a column holds two stateful rows keyed `a` and `b`, pressed once and twice, and the column
  rebuilds with `c` before `a`
- **THEN** the row keyed `c` is a new instance with no presses, and the row keyed `a` is the same
  instance with one press, now in second place

#### Scenario: Every key replaced

- **WHEN** a column of two stateful rows keyed `a` and `b`, both pressed, rebuilds with rows keyed `c`
  and `d`
- **THEN** both rows are new instances with no presses

#### Scenario: Every member of a long list replaced

- **WHEN** a column of 2,000 text cells keyed `a0` to `a1999` rebuilds with text cells keyed `b0` to
  `b1999`, or with rows keyed `a0` to `a1999`
- **THEN** the owner's count of comparisons grows by at most 2,001, the column with the column it
  replaces and each new member with the one old member its key names, and by at least 1, or 2,001
  when the keys are kept, on .NET and on the transpiled engine

#### Scenario: The type at a position changes

- **WHEN** a position held a stateful component of one type and the rebuild puts another type there,
  then the first type back
- **THEN** the first type's state starts from its constructor again

### Requirement: What leaves unmounts before what arrives mounts

A live tree SHALL call `OnMount` once for each stateful instance that enters it, after the frame
that built it, and `OnUnmount` once when its position leaves, and within one frame every
`OnUnmount` SHALL run before any `OnMount`. Taking the tree down (`PhotonHost.Unmount`) SHALL unmount
every instance still in it once, the root's included. A tree laid out once, with no host, SHALL call
neither hook.

#### Scenario: Two components swap places

- **WHEN** a frame replaces a mounted component with a component of another type
- **THEN** the leaving one's `OnUnmount` runs before the arriving one's `OnMount`

#### Scenario: A host that keeps drawing

- **WHEN** a host draws a stateful root for a hundred frames and the root calls `SetState` once
- **THEN** the root mounted once, and the host was asked for one frame

#### Scenario: A layout with no host

- **WHEN** a tree with a stateful component is laid out by `LayoutEngine.Layout` alone
- **THEN** neither `OnMount` nor `OnUnmount` runs

### Requirement: A frame builds before it lays out

A Photon frame SHALL build its components before it lays the tree out, and the layout SHALL measure
what was built and build nothing: a component SHALL build at most once in a frame however many times
its parent measures it, and intrinsic sizing SHALL read the same built subtree, so a stateful child is
measured with its own state.

#### Scenario: A container measures a child twice

- **WHEN** a frame lays out a component inside a box whose minimum width makes it measure its child
  again
- **THEN** the component built once in that frame

#### Scenario: A grid sizes a column to its content

- **WHEN** a grid whose column hugs its content holds a stateful component whose width grew with its
  state
- **THEN** the column is as wide as the component's current state draws it

### Requirement: Only what changed builds

A `SetState` SHALL mark its own position for a build and ask the host for a frame, and that frame
SHALL build the marked positions, ancestors before descendants, and nothing else. A frame the host
draws only because something moves (a glide, a transition, a presence, a loop, a frame ticker's
subscriber) SHALL build nothing. A frame after input SHALL build what the input reached: the
positions the handlers it ran marked. Input the host routes into a field, a code surface or a
spreadsheet SHALL be handed to the app's handler. A frame after a key typed into a field SHALL build
what the field's handler marked and nothing else, because the field keeps what was typed itself. A
frame after a code surface's or a spreadsheet's handler that called no `SetState` SHALL rebuild every
component, because the host cannot see which component shows what the surface's model holds. A frame
the host draws for work posted to its thread SHALL build what the work marked. A frame after an
invalidation the host was told of, a resize, a density change or a hot reload SHALL rebuild every
component.

#### Scenario: A loop runs

- **WHEN** a screen of stateful components with a running loop motion draws frames with no input
- **THEN** no component builds in those frames

#### Scenario: One component changes

- **WHEN** one of several stateful components calls `SetState`
- **THEN** the next frame builds that component and what it builds, and no other component

#### Scenario: A press

- **WHEN** a screen holds several stateful cards and a press on one card's button runs a handler that
  calls that card's `SetState`
- **THEN** the next frame builds that card and no other component

#### Scenario: A key typed into a code editor

- **WHEN** a screen holds a code editor beside other stateful components and a key is typed into the
  editor
- **THEN** the next frame builds the editor's component and no component beside it

#### Scenario: A key typed into a field whose handler sets state

- **WHEN** a stateful form holds a field, directly or through a field component with state of its own,
  and the field's handler calls the form's `SetState` with each key
- **THEN** each next frame builds the form and what it builds, and no component above or beside it

#### Scenario: A key typed into a field whose handler sets no state

- **WHEN** a stateful form keeps its field's value without `SetState`, directly or through a field
  component with state of its own, and keys are typed into the field
- **THEN** no component builds in the frames after the keys, and the field shows every key typed

#### Scenario: Work posted to the thread that draws

- **WHEN** work posted from any thread calls one component's `SetState`
- **THEN** the frame it runs in builds that component and no other

### Requirement: A layer builds when it is shown

An `Overlay`'s child and an `Anchored` panel SHALL be built when their layer is realized in a frame,
and a layer that is not realized in a frame (an overlay closed with motion, a panel closed or no
longer hovered) SHALL unmount what it holds. A frame whose realizer drew only parts of the tree
(`BuildOwner.DrewOnly`) SHALL judge only the layers inside those parts: a layer outside them SHALL keep
what it holds, and a frame whose realizer says nothing SHALL have drawn the whole tree.
A frame SHALL end at `BuildOwner.EndFrame`: what is shown after it, with no build of the tree between, SHALL belong to
the next one.
`BuildOwner.WaitsForALayer` SHALL answer whether a marked position waits for its layer to be shown.

#### Scenario: A menu closes

- **WHEN** an anchored panel holding a stateful component is open for a frame and closed in the next
- **THEN** the component mounted in the first frame and unmounted in the second

#### Scenario: A patch render elsewhere on the page

- **WHEN** a page holds a counter and an open non-modal overlay over another counter, and the first
  counter is pressed twice in the browser, then the second
- **THEN** no counter unmounts, and the second reads `b: 1`

#### Scenario: A panel closed in a patch render

- **WHEN** a component holding an open anchored panel over a counter closes it with its own `SetState`,
  and the browser lowers that component alone
- **THEN** the panel's counter unmounts

#### Scenario: A frame that drew one part

- **WHEN** an owner's frame says it drew only a counter's position, and an open overlay beside it was
  not shown
- **THEN** the overlay keeps what it holds, and a later frame that says nothing takes it out

#### Scenario: Photon draws every frame whole

- **WHEN** a Photon host draws two frames after a `SetState` outside an open overlay and an open
  anchored panel, then one after a `SetState` inside the overlay
- **THEN** neither layer's component unmounts, and the one inside the overlay builds in the third frame

#### Scenario: A part drawn again with no build

- **WHEN** a component's part of the tree is drawn again after a frame ended, with no build, showing its open overlay, and
  then once more without showing it
- **THEN** what the overlay holds stays after the first, and unmounts at the end of the second

### Requirement: A position keeps its node's state

On Photon the state a node keeps across frames (a scroll view's offset, a drag in progress or gliding
back, what an `InView` last reported, a `Presence`'s entrance, a transition's tracks) SHALL belong to
the node's position and SHALL leave the tree with it. A node that takes a position another node held,
because the type or the key there changed or because the component that built it was replaced, SHALL
start with its own state: a scroll view at its own `Offset`, a draggable at its rest, an `InView`
reporting its first sight, a transition mounting at its value and a `Presence` entering. A node that
keeps its position across a rebuild SHALL keep its state. An `InView` SHALL report only in a tree that
is drawn again, which a host's is and a tree laid out once is not.

#### Scenario: A page replaces another

- **WHEN** a host shows a page whose scroll view was scrolled to 120, and a `SetState` replaces the
  page with a page of another type whose scroll view stands at the same place in the tree
- **THEN** the new page's scroll view is at its own offset, 0

#### Scenario: A key changes

- **WHEN** a box holds a scroll view keyed `a` that was scrolled, and a rebuild hands the box a scroll
  view keyed `b`
- **THEN** the scroll view keyed `b` is at its own offset

#### Scenario: A node keeps its position

- **WHEN** a scroll view was scrolled to 120, and its page rebuilds with a scroll view of the same
  type and key at the same place
- **THEN** the scroll view is still at 120

#### Scenario: A drag does not pass to the next node

- **WHEN** a draggable was dragged 60 and released, and before its glide back ends a rebuild puts a
  draggable with another key at its place
- **THEN** the new draggable is drawn at its rest offset

#### Scenario: An InView at another's place

- **WHEN** an `InView` reported that it is visible, and a `SetState` replaces its page with a page of
  another type whose `InView` stands at the same place and is visible too
- **THEN** the new `InView` reports that it is visible

#### Scenario: A transition at another's place

- **WHEN** a box whose width transitions was 100 wide, and a `SetState` replaces its page with a page
  of another type whose box at the same place is 300 wide and transitions too
- **THEN** the new box is 300 wide in the first frame it is drawn

#### Scenario: A tree laid out once

- **WHEN** a tree holding a visible `InView` is realized once with no owner
- **THEN** the `InView` reports nothing

### Requirement: A presence that leaves fades out from the frame it left in

When a `Presence`'s position leaves the tree, its last paint SHALL be replayed as an exit, paint only,
from the frame it left in until the exit ends, and nothing in it SHALL take input. A `Presence` that
takes the place of one that left SHALL enter while the old one's exit fades. A layer that closes in a
frame SHALL show its presences' exit in that same frame. Presences that leave in one frame SHALL fade
in the order they were painted, whatever order their positions leave the tree in.

#### Scenario: A page with a presence replaces another

- **WHEN** a page holding a `Presence` is replaced by a page of another type holding a `Presence` at
  the same place
- **THEN** the frame that replaces it draws the old presence's last paint over the new one's first,
  and the old one fades out while the new one enters

#### Scenario: An overlay closes with motion

- **WHEN** an overlay with motion that holds a `Presence` closes
- **THEN** the frame that closes it draws the presence's last paint at full opacity, and the frames
  after it fade it out

#### Scenario: Two presences leave together

- **WHEN** a stack holds two overlapping presences, the second painted over the first, and a rebuild
  takes both out, or two layers that each hold a presence close in the same frame
- **THEN** the frame they leave in draws the first one's exit under the second one's

### Requirement: The host finds a control by its position

On Photon the press, the keyboard focus, the field being edited and the hover chain SHALL follow the
position of the node they belong to: they SHALL stay on a control for as long as its position holds
it, across rebuilds, and SHALL NOT pass to a node that takes its place, because a page replaced
another or a key changed. A press whose control left before the release SHALL run nothing. Focus
within a subtree SHALL be the focused control's position lying under the subtree's.

#### Scenario: A page replaces another under the focus

- **WHEN** a button has the keyboard focus and a `SetState` replaces its page with a page of another
  type whose button stands at the same place
- **THEN** no button has the focus, no ring is drawn and Enter presses nothing

#### Scenario: A control replaced during a press

- **WHEN** a pointer is down on a button, and a rebuild puts a button with another key at its place
  before the pointer lifts
- **THEN** lifting the pointer runs neither button's handler

#### Scenario: The same node at a new position

- **WHEN** an app hands one button node to two page types, a pointer is down on it, and one page
  replaces the other before the pointer lifts
- **THEN** lifting the pointer runs nothing, because the button's new position was never pressed

#### Scenario: A hover at another's place

- **WHEN** the pointer rests on a box with a hover style, and a rebuild puts a box with another key at
  its place
- **THEN** the new box is drawn without its hover style until the pointer moves over it

#### Scenario: A keyed row keeps its focus

- **WHEN** a row of a keyed list has the keyboard focus and a rebuild inserts a row before it
- **THEN** the same row keeps the focus

### Requirement: A node's accessibility id is its position's

Each node a platform reader can land on SHALL be named by an integer id that its position carries
from the moment it mounts for as long as it lives, and a linked run inside a paragraph by an id of
its own kept by the paragraph's position. Activating or adjusting through a bridge SHALL name the
node by that id. A node at another's place SHALL have a new id.

#### Scenario: A rebuild keeps the ids

- **WHEN** a screen is read by a platform bridge, rebuilt, and read again
- **THEN** every node the rebuild kept has the id it had

#### Scenario: A reader activates a control

- **WHEN** a bridge activates the id of a button
- **THEN** the button's handler runs, as a press would run it

### Requirement: A shipped component carries every setting a parent hands it

Every `StatefulComponent` the SDK ships SHALL carry, through `AdoptConfig`, every public `set` or `init`
property and every constructor argument of the fresh instance a parent's rebuild hands its position, so the
kept instance answers what the fresh one does. An input read once on purpose SHALL be named, with its
reason, in `tests/eQuantic.UI.Web.Tests/Coverage/adopt-config.baseline.txt`, and that list SHALL only shrink.
A component that keeps the fresh instance whole as its configuration SHALL count as carrying every input.

#### Scenario: A form disables its fields while it submits

- **WHEN** a page holds a `DatePicker`, and rebuilds handing it `Disabled = true`
- **THEN** the picker its position keeps is disabled

#### Scenario: A component drops a setting

- **WHEN** a shipped component's `AdoptConfig` does not carry one of its `init` properties
- **THEN** `AdoptConfigCoverageTests` fails, naming the component and the property

#### Scenario: A setting read once on purpose

- **WHEN** a page rebuilds handing a `CodeEditor` another `InitialCode`
- **THEN** the editor keeps the document someone is typing in, and the baseline names `CodeEditor.InitialCode`
  with its reason

### Requirement: The engine is written in what eqc translates

The element engine (`Element`, `ComponentElement`, `NodeElement`, `BuildOwner`, `ChildSlots` and
`NodeSlots` in `eQuantic.UI.Primitives`) SHALL go through eqc with its `[ServerOnly]` marks lifted with
no error and no warning, and SHALL yield a module for every one of its files. A construct eqc cannot
translate, written into the engine, SHALL fail the build's tests naming its file.

#### Scenario: The engine compiles through eqc

- **WHEN** the engine's sources, their `[ServerOnly]` marks removed, are transpiled by eqc
- **THEN** every file yields a module, and no diagnostic is reported

#### Scenario: A construct eqc refuses

- **WHEN** a call eqc has no translation for is written into one of the engine's files
- **THEN** the test fails, naming the file and eqc's diagnostic

### Requirement: Every node kind has its children's slots

The engine SHALL read the children of every concrete node kind the vocabulary declares. A node whose
kind it does not know SHALL fail with an exception that names the kind, never with an empty answer.

#### Scenario: Every kind is mounted

- **WHEN** one instance of every concrete `VisualNode` in Primitives is mounted through an owner
- **THEN** each is mounted without the unknown-kind exception, apart from the kinds a baseline names
  because no instance can be built for them, and that baseline only shrinks

#### Scenario: A kind is forgotten

- **WHEN** the arm for one node kind is removed
- **THEN** mounting that kind fails with an exception that names it

### Requirement: A component builds through its owner

A component's position SHALL build its component through the owner it belongs to, at the depth of
components the tree reads, and the owner SHALL be handed how a component is built by whoever makes
it. On Photon and on the server that is the error boundary they build through, with its report, its
containment and its depth bound unchanged.

#### Scenario: The owner's build is the one used

- **WHEN** an owner made with a build of its own mounts a page that holds two components
- **THEN** that build is asked for the page at depth 0 and for each component at depth 1, and nothing
  else builds them

#### Scenario: A build that throws is contained

- **WHEN** a component's `Build` throws inside a tree an owner from `ComponentBoundary` builds
- **THEN** the exception is contained and reported as it was before this change

### Requirement: A frame of the tree is lowered on the web from its positions

A `MarkupHost` SHALL lower the tree its `BuildOwner` has just built, between its `Build` and its
`EndFrame`. A component SHALL be lowered from what its position built in that frame, by the
instance the position keeps, never built again. A component SHALL be found inside the component
position whose build is being lowered, so a lowering descends the positions the engine built, even
where one instance holds several of them. A layer the web lowers (an overlay's child, an
anchored panel, one kept mounted while closed for its motion included) SHALL be shown in its
position's deferred slot before it lowers; a layer the web does not lower SHALL leave the tree when
the frame ends. Of an adaptive node, the arm its element holds SHALL lower from its positions and the
other arms as a tree drawn once does. A component, or a layer's holder, that the frame has no
position for SHALL be refused with an exception. The host's components SHALL build through the error
boundary with a measurer that has no font, and the host SHALL note which build asked it, so a
component whose build asked is marked for hydration as a tree drawn once marks it. The first frame
SHALL be the markup `WebRealizer.Lower` writes for the same tree, byte for byte, hydration's
unmeasured mark included. The browser's lowering SHALL find a component the same way.

#### Scenario: The second frame of a nested stateful component

- **WHEN** a frame is lowered from a page that builds a counter, the counter's lowered click handler
  is invoked, and the next frame is built and lowered
- **THEN** the second frame reads `Count: 1`

#### Scenario: The first frame is the server's markup

- **WHEN** each case of the component parity fixture is built by a live host at `Compact`, `Medium`
  and `Expanded`, and its first frame lowered
- **THEN** each markup equals `WebRealizer.Lower`'s for the same case, the unmeasured mark included,
  and at least one case carries the mark

#### Scenario: A closed panel leaves

- **WHEN** an anchored panel holding a counter is open in one frame and closed, with no motion, in the
  next
- **THEN** the counter's `OnUnmount` runs when the second frame ends

#### Scenario: A component the frame did not build

- **WHEN** a frame is asked for what a component built that no position of it holds
- **THEN** it throws `InvalidOperationException`

#### Scenario: A discovery round names the kept instance

- **WHEN** the server's expansion scope is armed while a frame is lowered in which a page hands a
  stateful child's position a fresh instance
- **THEN** the scope names the instance the position keeps, not the fresh one

#### Scenario: A component that builds itself, drawn through a host

- **WHEN** a row holding a component whose `Build` returns itself is drawn through
  `MarkupHost.Structural` and through `MarkupHost.ForPage`, and alone, and inside a stack
- **THEN** the row's other children are drawn, the component's place shows the boundary's surface, and
  the boundary reports it once

#### Scenario: A component that builds a box around itself

- **WHEN** a component whose `Build` returns a box holding the component itself is drawn through a host
- **THEN** its place shows the boundary's surface

#### Scenario: The browser lowers the same chain

- **WHEN** the browser's lowering lowers a row holding a component whose build returns itself, and a
  stack holding it and one that builds a box around itself
- **THEN** it returns, the row's other children are drawn, the surface is drawn, and the chain is
  reported once

### Requirement: An element hands its children to a visitor

`Element.VisitChildren(visitor)` SHALL hand the visitor every child position the element keeps, in
slot order, passing over a slot that holds nothing (a layer not shown yet). It SHALL be the only method
of that name on each kind of element, written so eqc transpiles it without a diagnostic.

#### Scenario: The method crosses to the runtime

- **WHEN** the text of `VisitChildren` in `Element.cs`, `NodeElement.cs` and `ComponentElement.cs` is
  run through eqc in a class holding the same fields
- **THEN** eqc reports nothing, and each kind's module holds one `visitChildren`

### Requirement: A host marks a position to build again

`ComponentElement.MarkNeedsBuild()` SHALL be public, so a host that changed what a component reads
without a `SetState` (a prefetch that loaded its fields) asks for that position alone to build again,
with the instance it keeps.

#### Scenario: A prefetch that loaded

- **WHEN** a stateless component a page builds anew on every build loads its data, its position is
  marked, and the owner builds
- **THEN** only that position builds, with the instance that loaded, and draws what it loaded

### Requirement: A component rebuilds when a value it depends on changes, and nothing else does

A component that reads an inherited value through `DependOn<T>()` SHALL build again in the same frame
when a parent's build hands that value's position a new node whose `UpdateShouldNotify` answers true,
and a component that read nothing of it, or read it once through `Find<T>()`, SHALL NOT. A lookup SHALL
answer the nearest value of its type above the component, and a component whose position left the tree
SHALL NOT build when the value changes. A value inside a layer that changes in the frame the realizer
shows the layer SHALL build its dependents in that frame, before the layer is laid out, and SHALL NOT
ask for a frame after it.

#### Scenario: A value changes under a subtree built once

- **WHEN** a stateful holder places a new value over the same child, which holds a reader, a component
  that reads nothing and one that read the value once
- **THEN** only the reader builds again, in that frame, with the new value

#### Scenario: The value says nothing changed

- **WHEN** the new node's `UpdateShouldNotify` answers false
- **THEN** no dependent builds

#### Scenario: Two values of one type

- **WHEN** a reader stands under two values of its type, with a value of another type between them
- **THEN** it reads the nearest of its type

#### Scenario: A value inside a layer changes in the frame the layer is shown

- **WHEN** a stateful holder builds an overlay whose layer places a new value over the same child, which
  holds a reader and a component that reads nothing, and the realizer shows the layer
- **THEN** the reader builds with the new value before the layer is laid out, the other does not, and no
  position waits for the next frame

#### Scenario: A value changes while a layer's marked positions build

- **WHEN** a stateful holder inside a layer, out of reach of the walk that shows the layer, places a new
  value over the same child, which holds a reader, and builds when the layer is shown
- **THEN** the reader builds behind it in that frame, with the new value, and no position waits for the
  next frame

#### Scenario: A value changes over a layer inside the layer

- **WHEN** the value inside a layer changes over a second overlay whose layer holds the reader, and the
  realizer shows the outer layer and then the inner one
- **THEN** the outer layer does not build the reader, and the inner one builds it with the new value in
  that frame

### Requirement: A stateful component hears a dependency change before it builds

A `StatefulComponent` that depends on a value SHALL have `OnDependenciesChanged()` called before the
build that the value's change caused.

#### Scenario: The value changes

- **WHEN** a stateful dependent's value changes
- **THEN** `OnDependenciesChanged` runs, and then its build reads the new value

### Requirement: A position's context reads the frame and the tree

A component built through an element SHALL build with a context of its position. It SHALL read the
frame's theme, density, type scale and request for less motion from its owner, and a frame that
hands a different one SHALL build again the components that read a value of the frame and no other.
It SHALL read the app's mode and the route from the same frame, each with readers of its own.
It SHALL answer `InFlow` from whether an `InFlow` is above its position. A context made with no
position SHALL answer `DependOn` and `Find` with null.

#### Scenario: The density changes

- **WHEN** a frame hands a different density
- **THEN** the component that read the density builds again, and a component that read nothing of the
  frame does not

#### Scenario: The request for less motion changes

- **WHEN** a frame hands the other answer for less motion
- **THEN** the component that read `ReducedMotion` builds again and reads the new answer, a stateful
  one hears `OnDependenciesChanged` first, and a component that read nothing of the frame does not
  build

#### Scenario: InFlow

- **WHEN** one component stands under an `InFlow` and another beside it
- **THEN** the first answers true, the second false, and no ambient channel is armed

#### Scenario: The app's mode changes

- **WHEN** a frame hands the other mode
- **THEN** the component that read `AppMode` builds again, a stateful one hears `OnDependenciesChanged` first, and a
  component that read the theme, the density, the type scale, less motion or the route does not build

### Requirement: A component navigates the host of its tree

`Navigator.Of(context).Go(destination)` SHALL hand a non-empty destination to the navigation handler
of the owner of the component's tree, and SHALL do nothing for an empty destination or a context with
no position.

#### Scenario: A component navigates

- **WHEN** a component of a tree whose owner has a handler navigates to `/orders`, then to an empty
  destination, and a context with no position navigates
- **THEN** the handler receives `/orders` once

### Requirement: A component is a node in the browser too

A component, with or without state, SHALL be a node of the vocabulary in the browser as it is in C#:
its kind SHALL be `component` at run time, and it SHALL carry every member the vocabulary's node
declares, a type check failing when the node gains one the component lacks. The DOM escape hatch
(`HtmlElement`) SHALL NOT be one, as in C#.

#### Scenario: A component without state

- **WHEN** a component without state is made in the browser
- **THEN** its kind is `component`, and it is assignable to the vocabulary's node

#### Scenario: The escape hatch

- **WHEN** an `HtmlElement` is made in the browser
- **THEN** it carries no node kind, and the lowering lets it render itself

#### Scenario: The node gains a member

- **WHEN** the vocabulary's node declares a member the component does not
- **THEN** the runtime's type check fails

### Requirement: The engine runs in the browser as it runs on .NET

The element engine SHALL be transpiled into the runtime, its modules committed and pinned byte for byte,
exported from the served runtime and accepted by the runtime's type check, and no hand-written
TypeScript twin of any of it SHALL exist. Driven by the same components through the same steps, the
transpiled engine SHALL answer every case it is held to as the C# engine does: what a position keeps,
what a frame builds and in which order, and what mounts and unmounts.

#### Scenario: A position keeps its stateful instance in the browser too

- **WHEN** an owner of the transpiled engine mounts a stateful component, its state changes, and the
  next build hands the same position a component of the same type and key with new configuration
- **THEN** the same instance holds the new configuration and the old state, as on .NET

#### Scenario: One instance at two positions

- **WHEN** one stateful instance is placed at two positions and they leave one after the other
- **THEN** it unmounts once, when the last leaves, on both engines

#### Scenario: An app member takes a name the engine calls

- **WHEN** an app's stateful component declares a method named `EnterPosition` or `LeavePosition`
- **THEN** the build refuses it with EQ2011

### Requirement: The server draws a write-once page through an owner for the request

The server SHALL draw a write-once page through a structural `MarkupHost` it keeps for the request,
each prefetch round a frame of that one tree, and a client navigation's discovery of it SHALL run
the same rounds through the same kind of host. A component that loads data SHALL NOT be built before it has
loaded: a frame that reaches one SHALL name it at its position and draw nothing there. After a frame,
`ServerDataRounds` SHALL ask each component that loads data, that the frame reached and that was not asked,
one at a time and in the order the frame named them, and SHALL have their positions, and only those, build in the
next frame, with the instance that loaded. So a component that loads SHALL be built once, from its data, and one the
tree leaves out SHALL be neither asked nor built. A round is a frame that reached a component to ask, and a bound of ten
SHALL stop before the tenth asks: what still waits SHALL then be built with its defaults, in one more frame, its
markup and payload agreeing. The markup SHALL be byte for byte what drawing the tree with its data from the start
writes, and the hydration payload SHALL name each component by its
position (`r{tree}/{type}@{slots}`) and carry every component that loads data or holds a value from the
container, read off the instances that drew, or off those of a navigation's last round, which draws nothing. An escape-hatch page SHALL draw each write-once bridge
through a structural host of its own, drawn once, putting back before a fresh instance builds what an
earlier round loaded at its position, and leaving one that loads data unbuilt until there is something to put back.

#### Scenario: A round draws the instance that loaded

- **WHEN** a page composes a stateless component that loads, and draws whether the instance drawing it
  is the one whose prefetch ran
- **THEN** the markup says it is

#### Scenario: What a round could not put back

- **WHEN** a component's prefetch stores a delegate, and what it builds depends on that delegate and
  loads data of its own
- **THEN** a full load draws what it composed with its data, and a navigation's payload carries it

#### Scenario: A chain deeper than the bound

- **WHEN** each component of a chain exists only once the one above it has loaded, twelve deep
- **THEN** the page is drawn with nine links loaded and the tenth at its defaults, and the payload says the same of each

#### Scenario: A page that keeps a node built from its data

- **WHEN** a page loads a file and keeps the editor it builds from it, `_editor ??= new CodeEditor(_text)`, and a browser asks for the
  page
- **THEN** the served HTML shows the file, and the page hydrates with it

#### Scenario: A page that loads is built once

- **WHEN** a page that loads its own data is requested, or a navigation asks for its data
- **THEN** its prefetch runs first and it is built once

#### Scenario: A layout that loads

- **WHEN** the app's layout loads data too, and keeps a node it builds from it
- **THEN** the layout is asked and built, then the page is, each built once, and both travel

#### Scenario: A page its layout leaves out

- **WHEN** the app's layout draws a sign-in form in place of a page that loads data and says its title, its description and its status
  from it
- **THEN** the page is neither asked nor built, and the title, the description and the status are the ones it says with nothing loaded

#### Scenario: A component the page composes

- **WHEN** a page loads how many cards it composes, and each card loads its title and keeps the text it builds from it
- **THEN** each card is asked after the frame that reached it, and is built once, from its title

#### Scenario: A component in any holder

- **WHEN** a component that loads stands in any node of the vocabulary that takes a node
- **THEN** the page the rounds end with is the one drawn with its data from the start

#### Scenario: A component an animated builder answers

- **WHEN** an `AnimatedBuilder` answers a new stateless component that loads, each time it is asked
- **THEN** the builder is asked once while the rounds run, the component is asked once, and the page draws it with its data

#### Scenario: A stateful section handed what its page loads

- **WHEN** a page whose prefetch loads `675617` builds a stateful section that loads nothing, handing it
  the loaded value through its constructor, and the server renders the page
- **THEN** the served HTML shows `Section: 675617`, not the page's default

#### Scenario: A stateful loader under a page that loads

- **WHEN** a page that loads composes a stateful component that loads too
- **THEN** each is asked once, and the component draws what it loaded

### Requirement: A render's channels are handed to it

The web SHALL hand each render its channels as one `RenderChannels`: the atomic style sink, the
gradient sink, the face sink, the expansion scope, the density and the link policy. The server SHALL
make one for each prefetch round and one for each discovery, and SHALL hand it to `MarkupHost.Lower`
for a write-once page. An escape-hatch page SHALL be rendered with its round's channels armed by
`RenderChannels.BridgeWith`, and a write-once bridge inside it SHALL read them there, the one web
channel read from the async flow. Every `AsyncLocal` the SDK's source declares SHALL be named in a
list with the reason it is one, and the list SHALL fail on a channel it does not name and on a name
the source no longer declares.

#### Scenario: Two requests drawn at once

- **WHEN** two requests at different densities are drawn at the same time, each held in its page's
  build until the other is drawing too, for a write-once page and for an escape-hatch page
- **THEN** each page carries its own density and its own atomic rules, and none of the other's

#### Scenario: A page in a language

- **WHEN** a page lowered through channels whose link policy is a language's links to `/about`
- **THEN** its href is the language's, and the same page lowered outside a render links to `/about`

#### Scenario: A channel nobody named

- **WHEN** the source declares an `AsyncLocal` the list does not name
- **THEN** the list's test fails, naming it

### Requirement: The browser builds through the element engine

The browser SHALL build every component of a page through the element engine's owner, and its lowering
SHALL lower what each position built and keep the instance each position keeps, without building again.
A nested component's state change SHALL build that component's element and no other before the page
lowers again. Hydration SHALL build the element tree before it walks the server's DOM, and the server's
data for a component SHALL reach every fresh instance at its position before that instance builds.

#### Scenario: A nested state change builds only its own element

- **WHEN** a page holds two stateful components side by side and one of them changes its state
- **THEN** that component builds again and neither its sibling nor the page builds

#### Scenario: A page's own state change builds what it composes

- **WHEN** a page changes its own state and hands a nested stateful component new configuration
- **THEN** the nested component keeps its instance and its state, and builds with the new configuration

#### Scenario: Hydration adopts the server's state before the first build

- **WHEN** a page the server drew with a component's loaded data hydrates
- **THEN** the component builds first with that data, under the key of the position the server named it by

#### Scenario: A stateless component handed anew at a kept position

- **WHEN** a stateful component builds again and hands a fresh stateless component the server loaded
  data for to the same position
- **THEN** the fresh instance builds with that data

#### Scenario: A component that throws costs its own subtree

- **WHEN** a nested component's build throws
- **THEN** its position draws the failure and the rest of the page draws as before

### Requirement: Every arm of an adaptive node is a position on the web

An owner the server makes, and an owner of the browser's until the page it draws has hydrated, SHALL hold
every arm an adaptive node declares, compact at slot 0, medium at slot 1 and expanded at slot 2, rather than
the arm a window resolves, since the served page draws every arm behind its own media gate. An owner that
draws one arm (Photon's, and the browser's once the page has hydrated) SHALL resolve it, and hold it at its
own slot. An owner that lays a tree out once and draws it no more SHALL hold every arm.

#### Scenario: The arm on screen is held at any width

- **WHEN** a page with an adaptive node holding a stateful component in each arm is drawn with every arm,
  and the window crosses the node's threshold
- **THEN** the component in the arm now shown keeps its instance and answers a press without a build

### Requirement: Server data is keyed by a component's position

The server and the browser SHALL name a component's server data by where it stands: the tree of the
render it is in (`r0`, `r1`, … in the order the render draws its trees), its type, and the slot of each
position from the tree's root down to it (`Element.SlotsBelow`), as `r{tree}/{type}@{slots}`. The key
SHALL not depend on the order either side builds in, nor on which arm of an adaptive node a window
shows. A page's own component SHALL keep `Type#0`. The server SHALL measure a page's keys below the page,
which the browser builds by itself (`MarkupHost.ForPage`).

#### Scenario: One type in two arms and after them

- **WHEN** a page holds a component type that loads data in the compact and the expanded arm of an
  adaptive node and once after the node, each with its own data
- **THEN** the browser hands each instance its own data, whichever arm the window shows

### Requirement: The route is read from the tree on every target

A component SHALL read the route through its context from the frame its owner was handed, and the
position SHALL be registered as a reader of the route, apart from the readers of the theme, density and
type scale. An owner handed a frame with another route SHALL build again the positions that read the route
and no other. No code inside a tree SHALL read the route from an ambient channel, and a tree built with no
route SHALL answer an empty one.

#### Scenario: A navigation within one page type

- **WHEN** a page whose header reads the route and whose footer does not is drawn again with another route
- **THEN** the header builds again and the footer does not

#### Scenario: A prefetch reads the request's route

- **WHEN** a component's prefetch resolves `RouteValues` from the services it is handed during a request
  for `/docs/getting-started`
- **THEN** its `slug` parameter is `getting-started`

### Requirement: An inherited value is read the same way in the browser

In the browser, `DependOn<T>()` and `Find<T>()` SHALL find the nearest `T` above the component's position,
and a dependent SHALL build again when that value says it changed, as on .NET.

#### Scenario: An app's inherited value in the browser

- **WHEN** a component in the browser depends on an app's inherited value, and its parent hands the value a
  new number
- **THEN** the component builds again with the new number, and a sibling that did not depend on it does not

### Requirement: A theme is the nearest one above

A component's `context.Theme` SHALL be the theme of the nearest `Theme` above its position, or the frame's
when none is, and reading it SHALL register the component as a dependent of whichever answered.

#### Scenario: A subtree under its own theme

- **WHEN** a component stands under a `Theme` holding another theme than the frame's
- **THEN** it builds with that theme, and a component beside the `Theme` builds with the frame's

### Requirement: The browser keeps a node's state on its position

In the browser, what the runtime keeps for a node between renders SHALL belong to the node's position and
SHALL leave the tree with it. This covers a scroll view's applied offset, its last honoured request, its
last reported viewport and its observer; a table viewport's last report; an `InView`'s observer and last
report; a filling canvas's observer; and a code surface's last revealed version. A node that takes a
position another node held SHALL start with its own state, even when the reconciler draws it on the
other node's DOM element. A node that keeps its position across a render SHALL keep its state. A heading whose level
changes is written as another element, and SHALL keep what it holds: the elements in it move into the new one and are
updated there, as in a heading that kept its level. So the focus a person had in it stays where it was, without
scrolling to it, and a modal layer opened from an element in it gives the focus back to that element.

#### Scenario: A scroll view at another's place on the same DOM element

- **WHEN** a scroll view honoured a request of version 1 and was scrolled to 300, and a scroll view at
  another position is drawn on the same DOM element with a request of version 1 to 40
- **THEN** the element is scrolled to 40

#### Scenario: A scroll view at another's place that declares no offset

- **WHEN** a scroll view was scrolled to 300, and a scroll view at another position that declares no
  offset is drawn on the same DOM element
- **THEN** the element is scrolled to 0

#### Scenario: A scroll view keeps its position

- **WHEN** a scroll view was scrolled to 300 and its position draws it again
- **THEN** it is still at 300

#### Scenario: A scroll view leaves the tree

- **WHEN** a scroll view that reports its viewport leaves the tree
- **THEN** the observer watching its element is disconnected

#### Scenario: A title goes one level under with the focus in it

- **WHEN** the focus is on a link in the title of an open item, and the list beside it takes a title, so the open item's
  goes from an `h1` to an `h2`
- **THEN** the link in the `h2` is the element it was and has the focus, and nothing scrolled
- **AND** a title with another key is another title, which takes no focus

#### Scenario: A dialog opened from a title that goes one level under

- **WHEN** a dialog opens while the focus is on a link in the open item's title, the list loads its title and its rows
  behind it, and the dialog closes
- **THEN** the link has the focus again, and not the row now at its place

#### Scenario: A code surface at another's place

- **WHEN** a code surface's model moved its caret since the last render, and a surface with another key
  takes its place over a model whose caret has moved too
- **THEN** the caret of the surface that kept its position is brought into view, and the replacing
  surface's caret is not

### Requirement: The browser names a node by its position's id

The attributes the browser's after-passes and focus requests find a node by (`data-eq-code`,
`data-eq-sheet`, `data-eq-table`, `data-eq-scroll`, `data-eq-canvas-fill`, `data-eq-inview`,
`data-eq-focus-scope`) SHALL carry the integer id of the node's position, and so SHALL the ids and
reconciler keys formed from a node's identity. The id SHALL stay the same while the position lives,
and a node at another's place SHALL carry a new one.

#### Scenario: A code surface keeps its id

- **WHEN** a code surface is lowered, lowered again from the position that keeps it, and then replaced
  by a surface with another key
- **THEN** the first two carry the same `data-eq-code`, which is their position's id, and the third
  carries another

### Requirement: The trees of a document count their ids together

An owner SHALL take its positions' ids, and their parts' ids, from the count it is handed, and from a
count of its own when it is handed none. The browser SHALL hand every owner of a document the same count,
so no two positions of the document share an id.

#### Scenario: Two trees share a count

- **WHEN** a live owner and two structural owners handed one count each build a tree
- **THEN** no two positions or parts of the three trees share an id, and an owner handed no count
  numbers its root 1

### Requirement: A dirty element in the browser lowers its own subtree

In the browser, a render that only the page's element owners asked for (a nested component's state change)
SHALL lower only the components that built, each with what it was lowered with and with what its parents did
to its root done again, and SHALL patch only the DOM those components drew. The DOM it leaves SHALL be the DOM
a whole-page lowering leaves. A component whose lowering a parent read or walked into SHALL be lowered with the
nearest component above it that nothing reached into, and the page SHALL lower whole when none is left, or when a
component lowered alone leaves another label or another control to be named to what stands above it. What a
parent writes on the component's root by a rule that reads that root alone (only where it says nothing itself, or
in the place of what it says) SHALL be decided again on the new root, in its place among what the other parents did,
and SHALL NOT take the component out of what is lowered alone. What a node decides from one thing about all it holds,
however deep (whether a Tab stop is in it, whether a control nobody can use is, whether it holds one control and nothing else),
SHALL be asked of the component again once it is lowered alone: while it answers as it did, and the node writes nothing into
it, it SHALL stay lowered alone, and when it answers another way the page SHALL lower whole. The shortcuts the components lowered declared SHALL replace the ones they declared before,
and every other binding SHALL stay.

#### Scenario: One component changes its state

- **WHEN** a page holds two counters and one of them changes its state
- **THEN** one component is lowered, and the page's DOM is the DOM a whole lowering of the page leaves

#### Scenario: A parent acted on the component's root

- **WHEN** a counter inside a presence changes its state
- **THEN** one component is lowered, its element carries the presence's motion class and exit marker, and
  the DOM is the DOM a whole lowering leaves

#### Scenario: A parent read what the component lowered to

- **WHEN** a counter wrapped by a shortcut changes its state
- **THEN** the page lowers whole, and the DOM is the DOM a whole lowering leaves

#### Scenario: A component and one inside it change their state

- **WHEN** a component and a counter it holds both change their state before the render
- **THEN** the outer component's subtree is lowered once, both show their new state, and the DOM is the DOM
  a whole lowering leaves

#### Scenario: Shortcuts outside the lowered components

- **WHEN** a page declares a shortcut beside a counter, and the counter changes its state
- **THEN** one component is lowered and the shortcut is still live

#### Scenario: A field that appears beside a label

- **WHEN** a component beside a label changes its state and draws a text field for the first time
- **THEN** the field is named by the label

#### Scenario: The component's own direction goes inside a section

- **WHEN** a component inside `Directionality(RightToLeft, …)` whose root said `dir="ltr"` changes its state and says no
  direction any more
- **THEN** one component is lowered, its element says `dir="rtl"`, and the DOM is the DOM a whole lowering leaves

#### Scenario: The component gains a direction of its own inside a section

- **WHEN** a component inside `Directionality(RightToLeft, …)` that said no direction changes its state and reads left to
  right in a subtree of its own at its root
- **THEN** one component is lowered, and its element says `dir="ltr"`

#### Scenario: A sorted item stops being a button

- **WHEN** a component that is the child of a `SortableItem` or of a `DragItem` changes its state, and its root goes from a
  pressable to a row
- **THEN** one component is lowered, and its element is a Tab stop and takes the pointer, with no class that lets the
  pointer through

#### Scenario: A sorted item that is bookmarked

- **WHEN** a component that is the child of a `SortableItem` with a `Bookmark` changes its state
- **THEN** one component is lowered, and the DOM is the DOM a whole lowering leaves, the order of its classes included

#### Scenario: What a named list holds says its own role

- **WHEN** a component that is the child of a `Sortable` or of a `DropZone` with a label changes its state, and its root
  gains a role, or loses the one it had
- **THEN** one component is lowered, and its element carries its own role, or is the group the label names

#### Scenario: The only stop in a scroll view goes

- **WHEN** a component in a scroll view, in a box or not, draws a button, and then a text
- **THEN** the scroll view takes `tabindex="0"`, so the keyboard still reaches it, and gives it back once the button is drawn
  again

#### Scenario: A component that answers as it did

- **WHEN** a component in a scroll view changes from one button to another, or, after a button the scroll view holds already,
  from a text to a button
- **THEN** one component is lowered, and the DOM is the DOM a whole lowering leaves

#### Scenario: A button that comes to stand in a pressable

- **WHEN** a component in a pressable draws a text, and then a button
- **THEN** the pressable is a `button` around the text and a `span` around the button, and no `button` is inside another

#### Scenario: A stop that comes to stand in code

- **WHEN** a component in a code surface draws a text, and then a button
- **THEN** the button is written `tabindex="-1"`, as every stop in the code is

#### Scenario: Every kind of node

- **WHEN** each kind the vocabulary declares that may hold a component is drawn around one that draws, one after another, a
  text, a button, a field, a press around a button, two buttons, a disabled button, a box that fills, a button in a node that
  draws no box, a button as wide as its room and a checkbox, by itself or through a component of its own
- **THEN** after each change the DOM is the DOM a whole lowering leaves, whether the component stood in the last render or not

### Requirement: A tree's error boundary is its own

Each tree SHALL build through an error boundary of its own, and its owner SHALL be made from it. The
boundary's diagnostics, its report and its tally of contained components SHALL be the tree's, never an
async flow's: the server SHALL keep one for a request and hand it to the request's host and to each
round's channels, a Photon host SHALL keep one for its window, and each shell SHALL arm its window's
with the app's report and read its tally beside its frame summary.

#### Scenario: Two windows in one process

- **WHEN** a component throws in one window's tree and the other window's tree builds without a failure
- **THEN** the first window's tally names it and its report hears it, and the second window's tally is
  empty and its report hears nothing

#### Scenario: A failure inside an escape-hatch page

- **WHEN** a write-once bridge inside an escape-hatch page contains a failure while the server renders it
- **THEN** it is reported through the request's boundary, as a failure in a write-once page is

### Requirement: A global key carries its position across parents

A node that carries a `GlobalKey` and is placed, in one build, under another parent than the one its
position stood under SHALL take that position along, with every stateful instance below it, whether the
build reaches the new place before or after the old one; no component below it SHALL unmount or mount for
the move. A component moved under another inherited value SHALL read the value above its new place and
SHALL hear that its dependencies changed. A position of a key that no node takes in the build SHALL leave
at the frame's end. Where one arm is held, a key placed at two positions in one frame SHALL fill both,
SHALL start one of them again, and SHALL tell the developer; where every arm is held, each arm's position of
the key SHALL be its own.

#### Scenario: A screen in both arms of the drawer template

- **WHEN** the drawer shell of `dotnet new equantic-native`, its activity screen keyed, counts to 2 at 400 dp,
  and the window widens to 1000 dp and narrows back to 400 dp
- **THEN** the activity screen is the same instance at each width, and its count is 2

#### Scenario: A key moving to a branch the build reaches first

- **WHEN** a keyed counter pressed once moves from the second of two columns in a row to the first
- **THEN** it keeps its instance and its count, it neither unmounts nor mounts, and the second column holds
  nothing

#### Scenario: A key placed twice

- **WHEN** one frame places two nodes of one key in a row where one arm is held
- **THEN** both slots hold a position, each with its own instance, and the developer is told the key is
  placed at two positions in one frame

#### Scenario: The same on the browser's engine

- **WHEN** the screen case runs on the transpiled engine the served runtime exports
- **THEN** its trace equals the .NET engine's

### Requirement: The server declares a text entry's typing to the parity fixture

The web realizer's lowering of a text entry that takes text SHALL declare its `input` event with nothing to run, as it declares every event only the browser dispatches, so the component parity fixture lists it and its TypeScript twin must wire it.

#### Scenario: A field that takes text

- **WHEN** the parity fixture lowers a `TextInput` with a change callback
- **THEN** its entry's events list `input` on the server's tree and on the twin's

#### Scenario: The twin stops wiring typing

- **WHEN** the twin's lowering of a text entry no longer binds `input`
- **THEN** the component parity spec fails for that field

### Requirement: The browser writes a state change in the task that asked for it

In the browser, a render that a state change asks for outside a render SHALL run in the microtask checkpoint that ends
the task which asked for it, so the DOM holds its result before the browser's next frame, whether or not a frame ever
comes. Every render one task asks for before that checkpoint SHALL run once. A render asked for while a render runs
SHALL wait for the next animation frame, or for a timer when frames stop, as SHALL one asked for after the task has
already run eight renders.

#### Scenario: A page's own state change

- **WHEN** a press on a page root's control changes the page's state, and no animation frame comes
- **THEN** the DOM shows the new state once the press's task has ended

#### Scenario: Three state changes of a nested component in one press

- **WHEN** a press calls a nested stateful component's `SetState` three times, and no animation frame comes
- **THEN** the DOM shows all three once the press's task has ended, and the component built once

#### Scenario: A state change asked for while building

- **WHEN** a component's build asks for another build of itself during the render a press asked for
- **THEN** the press's render is written in its task, and the build it asked for runs only when the next frame comes

#### Scenario: A build that asks again after every write

- **WHEN** a component asks for another build in a microtask after each of its renders
- **THEN** the task runs more than one render and at most eight, and the rest wait for animation frames, each frame
  running at most eight

### Requirement: A key that comes back as another element is replaced once, at its new place

When a rebuild lowers a keyed child of the web to an element of another tag, the browser SHALL replace that child's
element once, and the parent SHALL hold exactly the new list's children, in the new list's order, whatever else the
rebuild moved, inserted or removed. Every other keyed child SHALL keep its element.

#### Scenario: The list reorders in the same rebuild

- **WHEN** a parent of spans keyed A, B, C, D and E is rebuilt as A, C, B, D, E, with C now a `section`
- **THEN** it holds a span, a section, a span, a span and a span, and A, B, D and E are the elements they were

#### Scenario: An item is inserted before the key

- **WHEN** a parent of spans keyed A, C and E is rebuilt as a `b` keyed N, a `section` keyed C and an `i` keyed M
- **THEN** it holds the `b`, the `section` and the `i`, in that order

### Requirement: Siblings that repeat a key are matched one to one

When siblings of the web share a key, a rebuild SHALL match each old one to one new one at most, SHALL remove each old
one left without a new one, and SHALL insert each new one left without an old one, so the parent SHALL hold exactly the
new list's children, in the new list's order. The children the two lists begin with alike, and then those they end with
alike, SHALL be matched by place. Of the rest, those that share a key SHALL be matched in order: the first old one to the
first new one, the second to the second, and so on.

#### Scenario: Two siblings of one key move together

- **WHEN** a parent of children keyed T, T and A is rebuilt as A, T, T
- **THEN** it holds three children, the A it had and then the two T's it had, in the order they had

#### Scenario: One of two siblings of one key goes

- **WHEN** a parent of children keyed T, T and A is rebuilt as B, T, C
- **THEN** it holds three children, and the T is the first of the two it had

#### Scenario: One of two siblings of one key goes, before what both lists end with

- **WHEN** a parent of children keyed T, T and A is rebuilt as B, T, A
- **THEN** it holds three children, the A it had and before it the T that stood before it

### Requirement: A keyed child of a container that wraps it keeps its element across a reorder

Where the web lowers each child of a container inside an element of the container's own, a layer of a `Stack` in its cell
and a `LayoutId` of a custom layout in its wrapper, that element SHALL carry the child's key, on the server and in the
browser alike, so a rebuild that reorders the keyed children SHALL keep each child's element. A `LayoutId`'s wrapper SHALL
carry its bookmark too. The key SHALL be the one the child the container was handed carries: a key that a component's
build gives its own root SHALL stay on that root alone.

#### Scenario: A layer that keys its own root

- **WHEN** a stack's layer is a component of no key whose build returns a node keyed `c`
- **THEN** the layer's cell carries no key, and the element of that node carries `c`

#### Scenario: The layers of a stack rotate

- **WHEN** a stack of three keyed layers is rebuilt with its layers rotated
- **THEN** each layer is the element it was, in the layers' new order

#### Scenario: The children of a custom layout rotate

- **WHEN** a `CustomMultiChildLayout` of three keyed `LayoutId`s is rebuilt with its children rotated
- **THEN** each child is the element it was, in the children's new order

### Requirement: What leaves its section in the browser keeps what the section says

The browser draws two things outside the place they stand in, under the document's body: a layer that plays its exit,
and the copy of a carried item. Each SHALL keep what the sections above its place say until it is gone: the reading
direction, as the `dir` attribute, so a glyph turned by the direction and a shift across follow it too, the faces, the
ink and the steps of the spacing scale. They SHALL be read before the layer leaves its place.

#### Scenario: A dialog closes inside a section that reads right to left

- **WHEN** a dialog inside `Directionality(RightToLeft, …)`, on a page that reads left to right, closes and plays its exit
- **THEN** the layer that plays it says `dir="rtl"`, and it is drawn in the section's faces, ink and spacing until it is
  removed

#### Scenario: An item is carried inside a section that reads right to left

- **WHEN** an item of a sortable list inside `Directionality(RightToLeft, …)` is picked up by a pointer
- **THEN** the copy that follows the pointer says `dir="rtl"`, and a glyph in it that turns with the direction points as
  it did in the item

#### Scenario: An item is carried inside markup that leaves its direction to the browser

- **WHEN** an item inside an `HtmlElement` whose `Dir` is `auto`, and whose text reads right to left, is picked up by a
  pointer
- **THEN** the copy that follows the pointer is laid out right to left

### Requirement: A component nothing built in is not lowered again

In the browser, a render that lowers a page SHALL take the markup a component has, and lower nothing of it, when nothing at
its position or below it built since it was lowered, it is lowered with what it was lowered with, and all it holds says what
it has to say in its element. The DOM the render leaves SHALL be the DOM a render that builds and lowers every position
leaves. What an ancestor writes on that markup SHALL NOT change what the render before it drew. A component whose build
answers the very node it answered before SHALL count as one that did not build, except in a render that builds every
position.

#### Scenario: A page changes one of its rows

- **WHEN** a page of rows that are components hands one of them another configuration and the others the one they hold
- **THEN** one row is lowered, and the page's DOM is the DOM a render of every position leaves

#### Scenario: A row moves

- **WHEN** a page hands keyed rows back in another order
- **THEN** no row is lowered, and each row's element is the one it had, at its new place

#### Scenario: A row that holds a shortcut

- **WHEN** a row holds a `Shortcut` and the page renders again with the same row
- **THEN** the row is lowered again, and the shortcut is still live

#### Scenario: The theme changes

- **WHEN** the page's theme, density or language is another one
- **THEN** every component is lowered

#### Scenario: The theme of a section changes

- **WHEN** a component that reads no theme stands in a section, and the page hands the section a theme of other colours,
  faces or spacing
- **THEN** the component is lowered again, and not when the theme is another object that answers the same ones

### Requirement: A page's own state builds the page

In the browser, a `SetState` of the page SHALL build the page's position and, of what it holds, each component it made anew
or that was marked. A component it hands back as it was SHALL NOT build.

#### Scenario: A page that keeps a child

- **WHEN** a page keeps a component in a field and changes its own state
- **THEN** the page builds and the component does not

### Requirement: A part of a screen is kept while what it is drawn from is the same

`Memo` SHALL ask its builder once for a value and hand back what it answered while the value it is given is equal to the
one before (`object.Equals`), the theme, the density and the type scale it reads are the same, and the frame does not build
every position. Its content SHALL be measured, drawn and hit where the memo stands, on every target.

#### Scenario: One value changes

- **WHEN** a screen of memos over records builds again with one record changed
- **THEN** one builder is asked, and the screen shows the new record beside the others

#### Scenario: Another instance of an equal value

- **WHEN** the screen builds again with new instances of equal records
- **THEN** no builder is asked

#### Scenario: Another theme above it

- **WHEN** a `Theme` above a memo is given another theme
- **THEN** its builder is asked again
