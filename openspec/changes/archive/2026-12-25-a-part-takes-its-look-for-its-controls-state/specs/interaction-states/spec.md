## MODIFIED Requirements

### Requirement: A hover inside a control is the control's

A box inside an enabled control, a `Pressable` or a `Control`, SHALL apply its `Hover` diff while that control is
hovered, on the web and on Photon, wherever the pointer is over the control, and a box of a control nested in it
SHALL react to its own control. A box inside a disabled control SHALL NOT apply its `Hover` diff, up to an
enabled control nested in it. A box outside every control SHALL apply its `Hover` diff while it is itself
hovered.

#### Scenario: An arrow that nudges when its button is hovered

- **WHEN** a `Pressable` holds a label and an arrow whose box declares
  `Hover = new StyleDiff { Transform = Transform2D.Translate(2, 0) }`, and the pointer is over the
  label
- **THEN** both targets draw the arrow translated two units right

#### Scenario: A control nested in a hovered control

- **WHEN** a hovered row holds a nested control whose box declares a `Hover` diff, and the pointer is
  over the row outside the nested control
- **THEN** neither target applies the nested control's `Hover` diff

#### Scenario: An icon that lights apart from its label

- **WHEN** a `Pressable` over a box with `Foreground = grey` and `Hover = new StyleDiff { Foreground = dark }`
  holds a `Text` and, in a box with `Hover = new StyleDiff { Foreground = brand }`, an `Icon`, and the pointer is
  over the text
- **THEN** both targets draw the text in `dark` and the icon in `brand`, and with the state read from the icon's
  own box the icon would be `dark`

#### Scenario: A box inside a disabled control

- **WHEN** a disabled `Pressable` holds a box that declares a `Hover` diff and the pointer is over that box
- **THEN** neither target applies it, and the web writes it no hover rule

## ADDED Requirements

### Requirement: A control of several nodes is one control

A `Control` SHALL draw nothing, take no focus and add no geometry, and every realizer SHALL realize it. While it
is enabled, every box whose nearest control it is SHALL apply its `Hover` diff while the pointer is over anything
the control holds, its `Focus` diff while a stop the control holds has the focus that stop shows, and its
`Pressed` diff while a press is held on anything the control holds, on the web and on Photon, in the order
pressed over focus over hover. On the web each SHALL be a rule selecting on the control's host, with no handler
and the same markup before and after hydration. A `Simulated` node SHALL picture a `Control` as it pictures a
`Pressable`.

A pointer or a press SHALL be on what it lands on, the frontmost thing under the point that draws or answers: what a
dialog, or a sibling stacked over a control, draws there takes both from the control, and neither is on a control
where it draws nothing. The control a press is in SHALL be the nearest one around what the press lands on. What a
control holds in a layer of its own, an `Overlay`, the panel of an `Anchored` or a floating `Pinned`, SHALL be a
part of it, wherever it is drawn.

#### Scenario: Two fingers on two controls

- **WHEN** two fingers go down on Photon, each on a part of a `Control` of its own, and the first lifts
- **THEN** both controls' parts are drawn pressed while both are down, and the second's alone after the first lifts

#### Scenario: A label that follows its field's focus

- **WHEN** a `Control` holds a box with `Focus = new StyleDiff { Foreground = accent }` over a `Text`, beside a
  `TextEntry`, and the entry takes the focus by a press or by the keyboard
- **THEN** both targets draw the text in `accent`, the web through a rule on the control's host, and nothing is
  built again

#### Scenario: A box that follows its field's hover

- **WHEN** the pointer is over the text of that field
- **THEN** a box in the same `Control` that declares a `Hover` border is drawn with it on both targets

#### Scenario: The pointer between two parts

- **WHEN** the pointer is in the gap a `Column` leaves between the field's label and its entry, where nothing is drawn
- **THEN** neither target draws that border

#### Scenario: A panel of a disabled field

- **WHEN** a `Control` with `disabled: true` holds an `Overlay` whose box declares a `Hover` diff, and the pointer is
  over that box
- **THEN** neither target applies the diff

#### Scenario: A pictured field

- **WHEN** the field is drawn inside `Simulated(SimulatedState.Focused, …)`
- **THEN** both targets draw the text in `accent` with nothing focused

#### Scenario: A dialog over a field

- **WHEN** a modal `Overlay` covers a field in a `Control` and is pressed, on a button of its own or on its scrim
- **THEN** neither target draws the field pressed

#### Scenario: A pressable stacked over a field

- **WHEN** a `Stack` holds the field and, over it, a painted `Pressable`, which is pressed
- **THEN** neither target draws the field pressed

### Requirement: A box follows the nearest control, and a control stops at a control of its own

A box SHALL take its states from the nearest `Pressable` or `Control` around it. A `Pressable` inside a `Control`
SHALL be a part of it: its focus and its press SHALL be the control's too. A `Control` nested in a `Control` SHALL
be a control of its own, enabled or disabled: its focus and its press SHALL NOT be the outer control's, and a
disabled one lends no state while it stops them. A hover SHALL reach every control around the pointer. A `Pressable` nested in a `Pressable` SHALL stay two controls.

#### Scenario: A button inside a field

- **WHEN** a `Control` holds a label box with a `Focus` diff, a `TextEntry` and a `Pressable` whose box declares a
  `Focus` diff of its own, and the pressable takes keyboard focus
- **THEN** both targets apply the pressable's box's diff and the label's

#### Scenario: A control of its own inside a field

- **WHEN** the same pressable is wrapped in a `Control` of its own and takes keyboard focus
- **THEN** both targets apply the pressable's box's diff and not the label's; with the focus on the entry, the
  label's and not the pressable's box's

#### Scenario: A track pressed around a thumb

- **WHEN** a `Control` holds two pressables and, beside them, a box with a `Pressed` diff, and one of the
  pressables is pressed
- **THEN** both targets apply the box's `Pressed` diff

#### Scenario: A disabled control inside a field

- **WHEN** a field's `Control` holds a disabled `Control` with a part and a `TextEntry` in it, and the part is
  pressed or the entry focused
- **THEN** neither target applies the `Pressed` or the `Focus` diff of the field's own boxes

### Requirement: A disabled control shows none of its states

No box inside a disabled `Control` or a disabled `Pressable` SHALL apply a `Hover`, a `Focus` or a `Pressed` diff,
real or pictured, up to an enabled control nested in it, on the web and on Photon.

#### Scenario: A disabled field

- **WHEN** a `Control` with `disabled: true` holds a box with a `Hover` border and the pointer is over it, or the
  control is drawn inside `Simulated(SimulatedState.Hovered | SimulatedState.Focused, …)`
- **THEN** neither target draws the border, and the web writes the box no state rule
