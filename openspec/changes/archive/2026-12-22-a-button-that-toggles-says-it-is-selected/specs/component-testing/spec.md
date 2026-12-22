# component-testing Specification Delta

## MODIFIED Requirements

### Requirement: A test reads what a screen reader announces, in the vocabulary's words

`ComponentTester.Semantics` SHALL list what a screen reader announces in the current frame, in reading
order, as `Announcement`s carrying a `SemanticRole`, a name, a value and the disabled, checked,
selected, expanded and current states and the heading level. The selected state SHALL be that of a
button that toggles as it is that of a tab or an option, true or false, and null on a stop that states
none. It SHALL be computed from the ARIA the web realizer lowered: the role from the `role` attribute
or the element's own, the name from `aria-labelledby`, `aria-label`, `alt`, or the text of a role
named from its content. A subtree hidden by `aria-hidden="true"`, `hidden`, an inline `display: none`
or `visibility: hidden`, or an adaptive gate that does not show at the tester's width SHALL NOT be
announced. `Find(name)` and `Find(role, name)` SHALL answer the one announcement that matches, and
fail as `Tap` does otherwise. `Html` SHALL be the markup of the current frame.

#### Scenario: A checkbox

- **WHEN** a test pumps `Checkbox(true, null, "Accept")`
- **THEN** `Semantics` holds one announcement with role `Checkbox`, name `Accept` and checked `True`

#### Scenario: The arm a width hides

- **WHEN** a test pumps an adaptive node whose compact arm says `Phone` and whose expanded arm says
  `Desk`, with a tester 1280 dp wide
- **THEN** `Semantics` announces `Desk` and not `Phone`, and `Html` holds both

#### Scenario: A button that toggles

- **WHEN** a test pumps a `Pressable` whose `Selected` is true and which its press turns off, beside a
  `Button` that states no selection, then taps the first and pumps
- **THEN** the first is announced selected before the tap and not selected after it, in its `ToString`
  too, and the `Button` says neither

## ADDED Requirements

### Requirement: A test reads what Photon announces, in the same words

`PhotonTester.Semantics` SHALL list the semantics nodes Photon hands a platform's screen reader in the
last frame, in reading order, each with its role, name, value and states, and SHALL fail before a first
frame is drawn. A stop SHALL say there what `ComponentTester.Semantics` says of it on the web, in the
same words.

#### Scenario: A button that toggles, on Photon

- **WHEN** a test pumps a `Pressable` whose `Selected` is true beside a `Button` that states none, turns
  the first off through its state and pumps
- **THEN** the first node's `Selected` is true and then false, and the `Button`'s is null in both frames
