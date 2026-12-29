## ADDED Requirements

### Requirement: The segmented controls' looks are all moved by their slot

The census's baseline for the inputs and the pickers SHALL hold no line for `SegmentedControl` or `Stepper`, or for a
member of `SegmentedTheme`, other than a kept entry with its reason. The census SHALL draw a segmented control with
one segment, with three, with each of them selected, disabled, and under each `Overflow`, so a look by place that no
cell draws is not what keeps a line out. For every control the census fills a collection of, it SHALL draw a form with
one element in each, which is both the first and the last.

#### Scenario: A control that writes a colour

- **WHEN** `SegmentedControl` is changed to write `theme.TextSecondary` on a segment where it read the slot
- **THEN** the census fails naming `SegmentedControl`, the look and its value

#### Scenario: A look by place nothing draws

- **WHEN** the census's cells for the control are enumerated
- **THEN** they hold a control of one segment and one of three, and the suite fails when either is missing

#### Scenario: The stepper's lines

- **WHEN** the baseline is read after this change
- **THEN** it holds no line of `Stepper` tagged with an issue
