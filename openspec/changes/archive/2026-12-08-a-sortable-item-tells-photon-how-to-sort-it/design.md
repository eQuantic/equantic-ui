## Context

`SemanticNode` is the snapshot every shell reads to build its platform's accessibility tree, and the Photon semantics
walk (`SemanticsVisitor`, one arm per vocabulary node) produces it. #1916 gave it a `Description`, what a reader hears
after a stop's name and state, filled from the `DescriptionPart`s that reach a nameable and a field's own description,
and compared by `SemanticsParityTests` with the web's `aria-describedby`. No shell reads it (#1920).

A `SortableItem` and its `Sortable` are wrappers in that walk: the list is a labelled group, the item says nothing of its
own, and the controls inside it are the stops. The web describes the focused control inside an item with the list's
instructions (`dom/sortable.ts`, `describe`), appending a hidden element's id to the control's `aria-describedby`.

## Goals / Non-Goals

**Goals:**

- On Photon, the keyboard stops inside a sortable item are described by the list's instructions, as on the web.
- Every shell with an accessibility bridge hands a stop's description to its platform, so the instructions, a field's
  helper and a field's error are heard.

**Non-Goals:**

- Windows, whose UI Automation provider does not exist yet (#310).
- Making a sortable item or a block with no control of its own a stop (#1599).

## Decisions

**The description, not a new field.** A first draft of this change appended a `Hint` to `SemanticNode`, after
Flutter's `SemanticsProperties.hint`. #1916 then landed `Description`, and the web already says the instructions
through `aria-describedby`, the very channel `Description` mirrors. Two fields for one channel would leave each shell
to decide which wins and the parity suite comparing only one, so the instructions are a description, and the snapshot
keeps its shape.

**After what describes the stop already.** The web appends the instructions' id to the ids `aria-describedby` already
names, and a reader joins their text in that order. The walk does the same: a checkbox a part describes as "Due today."
inside an item reads "Due today. Press Space to pick it up, …".

**The walk carries the list down, and the item opens the instructions.** `Visit(Sortable)` walks its children with
the list in scope, and `Visit(SortableItem)` walks its own with the instructions in scope, when the item is enabled and
the words say something. It is the shape `Visit(Box)` already has for the content style: the recursion runs inside the
arm, around a field restored after it. A nested list carries its own words to its own items.

**A zone's blocks by the same rule.** `Visit(DropZone)` walks its children with the zone in scope, and
`Visit(DragItem)` opens the zone's instructions when the block and the zone are both enabled, as the web's `describe`
checks both. A block outside every zone wraps its child and opens nothing. Both items go through one helper,
`DescribedBy`, each into its own channel: the web's sortable and zone controllers each append their own instructions
to the focused control, so a block inside a sortable item is described by both, the list's first, and the nearest
item of each kind decides only its own.

**A subtree read on its own stands where it stands.** A merge collects its children's stops with a visitor of its
own, and a table cell reads its content the same way. Both now start from `Within`, which carries the list, the zone
and the instructions in scope, so a list tile merged into one stop or a button in a table's cell inside an item is
described as any other control of the item.

**The stops take it, not the item.** The web describes the element that has the focus, a control inside the item (or
the item itself when it is the stop, which on Photon is #1599). So the pressable, link and adjustable arms, the keyboard
stops, take the instructions in scope, and a field does not: on the web `describe` leaves a field alone, because Space
types a space there.

**Each platform's word for it.** WebKit reports `aria-describedby` as `AXHelp` on macOS, so AppKit's
`accessibilityHelp` is the same channel there. UIKit's `accessibilityHint` is what VoiceOver reads after a pause, and
WebKit maps the description there on iOS. Android has no description: `HintText` is for a node text is typed into,
where TalkBack reads it after the text, and a text field here already uses it for its label, so a text field's
description follows the label in it. Any other node's description, a slider's or a select's included, rides
`TooltipText`, which TalkBack reads after the node, from API 28; the shell's floor
is 26, and below 28 such a node carries none, as it carried none before.

## Risks / Trade-offs

- [A reader hears the instructions on every control of an item, a card with three buttons included] → that is what the
  web says too, since every focused control inside an item is described. A card has one stop in the usual case.
- [The web describes the control only once it has the focus; Photon's tree describes it always] → a reader hears a
  description after a pause, or when it asks for it, so the words are the same where a reader meets them. No parity
  subject holds a sortable list, so the suite compares nothing it would read differently.
- [The iOS and Android bridges cannot be driven by a test on this repository's hosts] → the AppKit bridge is read back
  through the real dispatch, as #2004 proved its state, and the iOS and Android shells build with the description set.
