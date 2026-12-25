# native-accessibility Specification Delta

## MODIFIED Requirements

### Requirement: Every pressable role reaches the native tree as its own role

Every `PressableRole` SHALL reach the native semantics tree as a `SemanticRole` of its own, with its
state where the web puts it: a radio's check as `Checked` (the web's `aria-checked`), a tab's and an
option's selection as `Selected` (`aria-selected`), whether a button that toggles is on as
`Selected` too (`aria-pressed`) and null for one that toggles nothing, a destination's place as
`Current` (`aria-current`), and nothing for a menu item. A pressable that lends itself to the button
it holds SHALL lend it the `Selected` it states, over the button's own. A role appended to
`PressableRole` SHALL fail the build until the walk names it.

#### Scenario: A picked tab

- **WHEN** a `Pressable` with `Role = PressableRole.Tab` and `Selected = true` is laid out on Photon
- **THEN** its semantic node's role is `SemanticRole.Tab` and its `Selected` is true, where the
  node's role was `Button`

#### Scenario: A chosen radio

- **WHEN** a `Pressable` with `Role = PressableRole.Radio` and `Selected = true` is laid out
- **THEN** its role is `SemanticRole.Radio`, its `Checked` is `On`, and its `Selected` is null

#### Scenario: The current destination

- **WHEN** a `Pressable` with `Role = PressableRole.Destination` and `Selected = true` is laid out
- **THEN** its role is `SemanticRole.Destination` and its `Current` is true

#### Scenario: A button that toggles

- **WHEN** a `Pressable` of the role `Button` is laid out with `Selected` true, with it false and with none
- **THEN** its semantic node's `Selected` is true, false and null, and its `Checked` is null in all three

### Requirement: A node's state rides UI Automation's patterns, and acting on one runs the node

The Windows bridge SHALL offer Toggle for a check and for a button that states whether it is selected,
SelectionItem for a radio's check and a pick, ExpandCollapse for an open-or-closed node, RangeValue for a range,
Value for a field's text, Grid and GridItem for a grid's size and a cell's place, and Invoke for an activatable
node no other action pattern carries. A tab SHALL carry no Invoke, and no node SHALL carry both Toggle and
Invoke. Toggling, selecting, expanding, collapsing and invoking SHALL run the node's `Activate`, and setting a
range SHALL step it once toward the value through `Adjust`.

#### Scenario: A checkbox toggled through UI Automation

- **WHEN** a client toggles an unchecked checkbox through its Toggle pattern and the next frame draws
- **THEN** the checkbox's handler ran once and its toggle state reads On

#### Scenario: A tab

- **WHEN** a client asks a tab for its patterns
- **THEN** it has SelectionItem, whose selection is the tab's pick, and no Invoke

#### Scenario: A button that toggles, through UI Automation

- **WHEN** a client asks a button whose node is selected for its patterns
- **THEN** it has Toggle, whose state reads On, and neither Invoke nor SelectionItem
