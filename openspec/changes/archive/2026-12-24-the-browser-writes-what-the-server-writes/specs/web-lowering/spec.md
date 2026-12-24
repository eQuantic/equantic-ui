## ADDED Requirements

### Requirement: The browser writes the markup the server writes

For the same tree the browser's lowering SHALL write the elements, the attributes and the text nodes the server's writes. In
particular, on both sides:

- a pressable that holds a control SHALL be no `button` of its own, where a control is a `button`, a link, an `input`, a `select`, a
  `textarea` or what states the role `button`;
- a pressable SHALL lend itself to the one control it holds through elements that say no role, no name and no words of their own;
- `aria-pressed` SHALL be written on a button alone, and not on a control of another role a pressable lends itself to, and
  `aria-expanded` SHALL be written on no radio and no option;
- a text with no words SHALL be an element that holds nothing;
- a label with no words SHALL name nothing: no `aria-label` is written, and an icon or a drawing with one is hidden from a reader.

The parity fixture SHALL hold no case the two sides are known to answer differently.

#### Scenario: A field inside a pressable

- **WHEN** a `Pressable` holds a `TextEntry`, on a page reached by a link, and a person types "Rio de Janeiro" in it
- **THEN** the pressable is a `span` with the role `button`, and no space of the words presses it

#### Scenario: A selected pressable around a checkbox

- **WHEN** a `Pressable` with `Selected` holds one pressable of the role `Checkbox`
- **THEN** neither side writes `aria-pressed` on the checkbox, and around one with no role of its own both write it

#### Scenario: A pressable around a group that holds a button

- **WHEN** a `Pressable` labelled "Open" holds a `Group` labelled "Trip" that holds one pressable
- **THEN** both sides write a `span` with the role `button` and the name "Open" around the group, and the button inside keeps its own

#### Scenario: A field with no helper line

- **WHEN** a `TextInput` with no helper is served and hydrated
- **THEN** the element of its helper line holds no node on either side

#### Scenario: An icon whose label is empty

- **WHEN** an `Icon` is given the label `""`
- **THEN** both sides write `aria-hidden` and no `role`, as for an icon with no label

### Requirement: Enter and Space press a pressable that yielded its button

In a browser an enabled pressable written on another element than `button`, because it holds a control, SHALL be pressed by the keys
that press a `button`, while it has the keyboard: Enter on the way down and at each repeat, Space on the way up when it went down on
it, with no scroll of the page. A key whose target is a control or a field inside it SHALL be that control's and press nothing around
it. A key something on the page took SHALL press nothing. The keys of a tree's item stay the tree's.

#### Scenario: A row with a link in it

- **WHEN** Tab brings the keyboard to a `Pressable` that holds a text and a `Link`, and Enter is pressed, then Space
- **THEN** its `OnPressed` runs once for each, and the page does not scroll

#### Scenario: A space typed in the field inside

- **WHEN** a person types "Rio de Janeiro" in a field a `Pressable` holds
- **THEN** no press of the pressable runs

#### Scenario: A list that runs its row at Enter

- **WHEN** something around the pressable takes Enter by preventing its default
- **THEN** the pressable is not pressed
