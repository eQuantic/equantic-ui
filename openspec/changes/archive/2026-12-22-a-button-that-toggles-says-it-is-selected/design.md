# Design

## Prior art

- **Flutter** has one semantics tree for every target, and a component states its state in it: `RawChip` writes
  `Semantics(button: …, selected: widget.selected)` (`material/chip.dart`) and a toggled `IconButton` writes
  `Semantics(selected: widget.isSelected)` (`material/icon_button.dart`). On the web `RawChip` says `checked` in place of
  `selected`, because its engine writes `aria-current` for a selected button, and `aria-selected` for a tab and a row
  alone. A test reads the tree with
  `tester.getSemantics` and `matchesSemantics(isSelected: …)`, whatever the target.
- **.NET MAUI** has no such state: `SemanticProperties` holds a description, a hint and a heading level, and a toggled
  button is announced only where the platform's own control is one.
- **Blazor** has no layer over the markup. A component writes `aria-pressed` by hand and a test reads the attribute.

We keep Flutter's shape, one state in the vocabulary and one tree a test reads on every target. Where Flutter changes the
state it says by target, inside the component, ours stays `Pressable.Selected` and each realizer writes its target's word:
`aria-pressed` on the web, Toggle in UI Automation, the selected state elsewhere.

## Decisions

- **Only a button says it.** `aria-pressed` counts as `Selected` on a button alone. The web lends an outer pressable's
  state to whatever control it holds, so a checkbox can carry the attribute, and its state is `Checked`. Photon says
  nothing of it there, and the harness agrees.
- **Off is said where the platform has a word for it.** `Selected` is true, false or null in both harnesses, `aria-pressed`
  on the web and Toggle on Windows. VoiceOver and TalkBack hear the selected state, which is there or is not, so an off
  chip is a plain button to them (#2802).

## Principles

The vocabulary speaks no target's language (`docs/PRINCIPLES.md` §5): `aria-pressed` reaches neither a component nor a
test. Written once, realized per target (§4): one state, read from each target's own tree.
