## ADDED Requirements

### Requirement: The browser writes the markup the server writes

For the same tree the browser's lowering SHALL write the elements, the attributes and the text nodes the server's writes. In
particular, on both sides:

- a pressable that holds a control SHALL be no `button` of its own, where a control is a `button`, a link, an `input`, a `select`, a
  `textarea` or what states the role `button`;
- `aria-pressed` SHALL be written on a button alone, and not on a control of another role a pressable lends itself to;
- a text with no words SHALL be an element that holds nothing;
- a label with no words SHALL name nothing: no `aria-label` is written, and an icon or a drawing with one is hidden from a reader.

The parity fixture SHALL hold no case the two sides are known to answer differently.

#### Scenario: A field inside a pressable

- **WHEN** a `Pressable` holds a `TextEntry`, on a page reached by a link, and a person types "Rio de Janeiro" in it
- **THEN** the pressable is a `span` with the role `button`, and no space of the words presses it

#### Scenario: A selected pressable around a checkbox

- **WHEN** a `Pressable` with `Selected` holds one pressable of the role `Checkbox`
- **THEN** neither side writes `aria-pressed` on the checkbox, and around one with no role of its own both write it

#### Scenario: A field with no helper line

- **WHEN** a `TextInput` with no helper is served and hydrated
- **THEN** the element of its helper line holds no node on either side

#### Scenario: An icon whose label is empty

- **WHEN** an `Icon` is given the label `""`
- **THEN** both sides write `aria-hidden` and no `role`, as for an icon with no label
