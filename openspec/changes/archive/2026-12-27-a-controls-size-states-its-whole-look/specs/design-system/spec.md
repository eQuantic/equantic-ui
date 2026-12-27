## ADDED Requirements

### Requirement: The handoff's control ladder has a rung for every size

`docs/design/tokens.json` SHALL publish a row of the control ladder for every value of `SizeVariant`, the extra small
included: its height, padding, gap, label size, icon, radius and hit target, with what a compact target changes of
it, and the avatar's side and initials at that size. `sizeVariants.values` SHALL list the sizes in the order of the
enum's values, and `HandoffTokenPinTests` SHALL hold each number to what `Sizing` answers.

#### Scenario: The extra small's row

- **WHEN** `HandoffTokenPinTests` reads `controlMetrics.xsmall`
- **THEN** each number equals `Sizing`'s for `SizeVariant.XSmall` at that density, and a row left out fails the
  pin, naming `controlMetrics.xsmall` as unpublished

#### Scenario: The order of the sizes

- **WHEN** the handoff lists `XSmall` anywhere but fifth
- **THEN** the pin fails naming the handoff's index and the enum's value, since the enum is appended to and never
  reordered
