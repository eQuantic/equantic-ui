## Why

Closes #1898, slice 2 of #1565 (a component holds a focus object and moves the focus with it), a sub-issue of
#194 (pointer, gestures and focus), itself under the block catalog #190. Slice 1 (#1897) delivered the focus
object, its tree and one traversal both targets run; slices 3 and 4 are #1899 and #1900.

Nothing moves the focus by direction. `docs/FLUTTER-PARITY.md` §5 closes the `FocusNode` row with "Still owed:
`FocusInDirection` (#1898)". A component that lays its controls out in two dimensions (a keypad, a board of
cards, a toolbar beside a list) can only walk them in the order Tab takes, so Down from the 7 of a keypad goes
to the 8, never to the 0 under it, and a grid of cards has no way to say "the one below".

The general capability: **the focus moves to the nearest stop in a direction, decided by the one
`FocusManager` from where the stops are drawn**, as Flutter's `DirectionalFocusTraversalPolicyMixin` decides it.

## What Changes

- **`FocusNode.FocusInDirection(TraversalDirection direction)`**, Flutter's `focusInDirection`: the keyboard
  moves to the nearest traversable stop above, to the right of, below or to the left of the one that has it,
  inside its scope, after the next write. It answers whether the keyboard has somewhere to go.
- **`TraversalDirection`** (`Up`, `Right`, `Down`, `Left`, Flutter's names and order), a new vocabulary enum,
  append-only like every other.
- **`FocusScopeNode.DirectionalTraversalEdgeBehavior`**, Flutter's `directionalTraversalEdgeBehavior`: what a
  move by direction does past the scope's last stop that way. `Stop` by default, as Flutter's; `ClosedLoop`
  wraps to the farthest stop the other way, `ParentScope` goes on in the scope around. The `FocusScope` node
  and its factory take `directionalTraversalEdgeBehavior` beside `traversalEdgeBehavior`.
- **The decision is the manager's, from the stops' rectangles.** Each realizer hands the `FocusManager` how to
  measure a stop when it is made: Photon reads the box a stop is drawn in, which the frame already holds, and
  the web reads the element's box only when a move by direction is decided, so Tab and a focus report still
  read no geometry (`dom/focusables.ts` says why).
- **A move undone takes the same path back.** Down, Down, Up returns to the stop the second Down left, as
  Flutter's policy keeps a history per scope. The history holds only while the keyboard stays where the last
  move by direction put it, and a move past a scope's edge starts it again, which Flutter does not do (design.md).
- **`new FocusManager(leavesViewAtRoot)` becomes `new FocusManager(leavesViewAtRoot, boundsOf)`.** Not a break:
  the manager arrived with #1897 and no release has shipped it yet (its declaration is still unshipped), and a
  realizer makes it, never an app. The two realizers and the tests are every caller in the tree.
- **`KeyChord.ArrowRight` and `KeyChord.ArrowLeft`** join `ArrowUp` and `ArrowDown`, so a component binds its four
  arrows by name (`Shortcut(…, KeyChord.ArrowRight, …)`) and types no key's string.
- **The dashboard's Focus screen** gains a keypad whose arrows move the keyboard by direction, proved in
  Chromium and through the Photon host.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `focus-traversal`: a node moves the focus by direction, a scope says what such a move does at its edge, and
  the manager is made with the stops' geometry.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives/Focus/`): `TraversalDirection`, `FocusNode.FocusInDirection`,
  `FocusScopeNode.DirectionalTraversalEdgeBehavior`, the manager's constructor and its directional decision;
  `FocusScope` (`Nodes/`) and `UI.FocusScope` gain the knob. Public surface moves (`PublicAPI.Unshipped.txt`
  of Primitives and Components); the developer surface does not.
- **Runtime**: the transpiled twins follow; `shared/focus-nodes.ts` and `shared/lowering/focus.ts` carry the
  knob; the driver (`dom/focus-manager.ts`) makes the manager with a function that reads an element's box.
- **Photon** (`eQuantic.UI.Native.Components`): the host's stop places keep their boxes, and the scope's knob is
  written by `EmitVisitor.Focus`.
- **eqc, the SDKs, the templates, the shells**: untouched.
- **Docs**: `docs/FLUTTER-PARITY.md` §5, the wiki's `Interaction` page in five languages, the focus line of
  `Upgrading` (en, pt-BR) under 0.3.0-preview.2, and a ledger entry.

Principles followed (`docs/PRINCIPLES.md`): written once and run by both targets (the decision is C#, transpiled
for the browser); Flutter's names (`TraversalDirection`, `FocusInDirection`, `directionalTraversalEdgeBehavior`);
a capability around any child (the knob is the `FocusScope` node's, as its Tab edge is); no member kept for an
old shape (the constructor widens and its one-argument form goes). None is bent.
