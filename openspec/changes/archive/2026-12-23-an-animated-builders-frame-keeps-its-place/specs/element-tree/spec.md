## MODIFIED Requirements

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

### Requirement: A dirty element in the browser lowers its own subtree

In the browser, a render that only the page's element owners asked for (a nested component's state change)
SHALL lower only the components that built, each with what it was lowered with and with what its parents did
to its root done again, and SHALL patch only the DOM those components drew. The DOM it leaves SHALL be the DOM
a whole-page lowering leaves. A component whose lowering a parent read or walked into SHALL be lowered with the
nearest component above it that nothing reached into, and the page SHALL lower whole when none is left, or when a component lowered alone
leaves another label or another control to be named to what stands above it. The
shortcuts the components lowered declared SHALL replace the ones they declared before, and every other
binding SHALL stay.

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
