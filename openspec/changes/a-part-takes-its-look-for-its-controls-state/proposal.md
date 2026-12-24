# Proposal

Closes #2602, a sub-issue of feature #2451 of epic #1035. It lands after #2569
(`a-state-changes-a-boxs-shape-and-its-own-size`), with which it was designed, and before #2572 and #815, which
wait for it. It is on the 1.0 path.

## Why

The issue asks that a part take its look for its control's state. Measured in the tree, half of that is there
since #1391: a box inside an enabled `Pressable` applies its hover, its focus and its press diffs while that
CONTROL is hovered, focused or pressed, on the web by a selector and on Photon by the control's scope. What is
missing is the rest of the sentence:

- a theme's slot states one part of a button, so it cannot state Fluent 2's subtle button, whose icon turns
  `#0f6cbd` on hover while its label turns `#242424`, nor Material 3's disabled icon, which is `OnSurface` at 0.38
  beside a label in `OnSurfaceVariant` at 0.38 (Fluent UI React v9 and Compose's token files at 41.1.19, read on
  2026-12-22);
- only a `Pressable` is a control. A text field's label, box and line cannot follow the field: `TextInput` keeps
  its focus in its own state and rebuilds on every focus and blur, draws nothing for a hover, and cannot be
  pictured focused;
- and a box inside a disabled control still applies its own hover.

## What Changes

- **A control of several nodes says it is one.** `Control(child, disabled)` is a node that draws nothing and
  takes no focus. The boxes inside it take its states: hovered while the pointer is over anything it holds,
  focused while a stop it holds has the focus, pressed while a press is held on anything it holds.
- **A box follows the nearest control around it**, a `Pressable` or a `Control`. A `Pressable` inside a `Control`
  is a part of it, and a `Control` nested in a `Control` is a control of its own, whose focus and press are not
  the outer one's.
- **A disabled control shows none of its states**, its hover included.
- **A button's icon takes a look of its own.** `ButtonTheme.Icon` is a look per variant for what leads the label,
  and `Button` draws it in a box of that look. `MaterialTheme` states it from Material's tokens.
- **Selected and disabled stay conditions**, laid over when the part is built, by the catalog's components and by
  an app's own alike (`PartStyle`, #2568).
- **What a developer writes**:

  ```csharp
  // A field of the app's own: its label and its box follow the field's hover and focus, with no handler.
  Control(child: Column(children: [
      Box(new BoxStyle { Foreground = muted, Focus = new() { Foreground = accent } }, Text("Email")),
      Box(new BoxStyle { BorderColor = line, BorderWidth = 1, Hover = new() { BorderColor = strong } },
          TextEntry(email, onChanged: Set)),
  ]))

  // A button whose icon lights apart from its label.
  theme.With(button: new ButtonTheme
  {
      Icon = new() { Ghost = new() { Hover = new() { Foreground = brand } } },
  })
  ```

One public signature is removed, on the experimental track: `PhotonRealizer.Realize` gains `heldControlAt`. One
behaviour changes: a box inside a disabled `Pressable` no longer applies its `Hover`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `interaction-states`: which control a box's states are read from, a control of several nodes, a control
  nested in another, and a disabled control.
- `theme-slots`: a button's icon states its own look.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): the `Control` node, `IVisualNodeVisitor.Visit(Control)`,
  `ButtonTheme.Icon`. **`eQuantic.UI.Components`**: the `Control` factory, and `Button` draws its leading part in
  a box of the icon's look. **`eQuantic.UI.Material`**: its buttons' icon.
- **The web realizer and the runtime's twin**: the node's lowering, three state families for a box whose nearest
  control is a `Control`, no hover rule inside a disabled control.
- **Photon**: `ControlStates` (#2569) reads the node; the host keeps the positions under a held pointer. No
  shell changes.
- **The email realizer**: the node lowers to its child.
- **eqc**: nothing new to translate; the node's twin is generated as every node's is.
- **The SDKs and the templates**: untouched.
- **Public surface**: grows, in `eQuantic.UI.Primitives` and `eQuantic.UI.Components` (contract), with
  `PartStyle.StatesNothing` beside the node, and in `eQuantic.UI.Native.Framework` (experimental, what
  `ControlStates` reads of the node and of a held pointer). `PhotonRealizer.Realize` (experimental,
  `eQuantic.UI.Native.Components`) gains `heldControlAt`, so its old signature goes. A realizer
  written outside the SDK implements one more visit. **Developer surface outside C#**: does not move.
- **Principles**: 2 (the issue's case stated as the capability: any control, not the button), 4, 5 (`Control`
  is every platform's word), 6 (`design.md`, "Prior art"), 9 (a node and a selector where a component kept state
  and rebuilt), 14 (the gap closed in the SDK), 15 (a capability is a node around any child). It bends none. It
  corrects the issue's premise and row R14 of #2452's plan, which read the tree before #1391's requirement.
- **Depends on**: #2568 and #2569.
