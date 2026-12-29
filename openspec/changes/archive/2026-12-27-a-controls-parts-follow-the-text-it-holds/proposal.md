# Proposal

Closes #3010, a slice split out of #815 (slice 7 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`),
under feature #2451 of epic #1035. #815's field is written on it.

## Why

A field's label sits where the text will be until the field is focused or holds text, then rises and shrinks. Nothing
in the vocabulary can say that a field holds text, a state cannot change the size of a text, and an entry takes its ink,
its type and its placeholder from itself rather than from the part it is in. Without the three, a field is rebuilt on
every focus and keystroke, and a page served with a value shows its label over it until its scripts run.

## What Changes

- **A control's parts follow whether its entry holds text.** `BoxStyle.Populated` and `PartStyle.Populated`: a diff
  applied while the `Control` around the box holds text in its entry, or says it is populated
  (`Control(child, populated: true)`). No handler and no rebuild, and the server's first paint of a field with a value
  is already populated.
- **A state changes a text's type.** `StyleDiff.Type`, with `PartDiff.Role` and `.Type`, gliding with the geometry.
- **An entry takes its look from the part it is in**: its ink, its type and its caret's colour
  (`ContentStyle.Caret`, `PartStyle.Caret`). `TextEntry`'s `role` becomes nullable: null takes the box's.
- **A field may draw its entry's placeholder itself** (`TextEntry.DrawsPlaceholder = false`), and the entry still
  announces it. **An entry may be read and not changed** (`TextEntry.ReadOnly`).

What changes for a developer: a call an app writes compiles as it did. What reads `TextEntry.Role` reads a `TypeRole?`,
and what constructs or deconstructs a `SemanticNode` by position meets two more members. An entry that states no role inside a box
that states a foreground or a type is now drawn in them, where it was drawn in the theme's primary text colour and in
`BodyL`; `TextEntry(value, role: TypeRole.BodyL)` keeps the type it had.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `interaction-states`: a control's populated state; a state's type; the order of the states.
- `text-entry`: an entry's look is handed down; a field draws its placeholder; read-only.
- `theme-slots`: a part look states a populated diff, a caret and a state's type.

## Impact

- **Public surface** (`eQuantic.UI.Primitives`): arrive `BoxStyle.Populated`, `PartStyle.Populated`, `PartStyle.Caret`,
  `ContentStyle.Caret`, `StyleDiff.Type`, `PartDiff.Role`, `PartDiff.Type`, `Control.Populated`,
  `TextEntry.DrawsPlaceholder`, `TextEntry.ReadOnly`, `SemanticNode.ReadOnly`, `SemanticNode.Placeholder`.
  `TextEntry`'s constructor widens and its `role` becomes `TypeRole?`; `SemanticNode` gains its two members at its end,
  and `EffectiveTypeStyle.Resolve` a fourth argument.
- **Realizers**: the web realizer and its TypeScript twin, Photon's layout, emit and semantics walks. Email has no
  state: a field in an email is drawn at rest.
- **The developer surface outside C#**: nothing.
- **Principles**: `docs/PRINCIPLES.md` section 3.10 (the vocabulary speaks no target's language) and section 6 (Flutter
  first). It bends none.
