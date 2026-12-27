## ADDED Requirements

### Requirement: Gaps, paddings, insets and offsets take a spacing

Every member of the layout vocabulary that places content apart from other content (the gap, run gap and row gap of
a row, a column and a grid, the four sides of an inset, a fixed spacer's length, a positioned child's four offsets,
a pinned child's offset, an anchored panel's gap, a safe area's extra inset and a sortable list's indent) SHALL take
a spacing value, a step or a literal, resolved on each target against the scale of the subtree it is drawn in.
Sizes (a width, a height, a track, a fraction, the window less an inset) SHALL stay numbers.

#### Scenario: A screen written with numbers and steps compiles unchanged

- **WHEN** a screen written before this change passes `Column(gap: Space.S4, padding: EdgeInsets.All(16))`,
  `Gap(12)` and `Positioned(child, top: Space.S2)`
- **THEN** it compiles without an edit

#### Scenario: A sum of two sides is asked of the resolved insets

- **WHEN** a layout author needs the horizontal total of an `EdgeInsets`
- **THEN** it resolves the insets against the theme's scale first and reads the total from the answer, since the
  insets alone no longer offer one
