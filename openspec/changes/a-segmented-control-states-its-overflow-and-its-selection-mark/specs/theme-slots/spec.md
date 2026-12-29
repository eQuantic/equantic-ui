## ADDED Requirements

### Requirement: A segmented control's slot states its parts and the looks laid over a segment

`SegmentedTheme` SHALL state the look of the track and of a segment as part looks, `Track` and `Segment`, and the
looks laid over a segment: `First`, `Last` or `Only` by its place among the segments, and then `Selected` when it is
the selected one, each member by member. A part's hover, focus, press and disabled looks SHALL be that part's own
diffs, and a disabled control SHALL draw each part's disabled look and no opacity over the whole.
`SegmentedTheme.Gap` SHALL be the distance between segments, and below zero the segments SHALL overlap by it.
`SegmentedTheme` SHALL state no fill, border, elevation, inset or icon size of its own beside its parts. `Stepper`
SHALL read its container, its buttons and its value from `SegmentedTheme.Stepper`. Every member SHALL cross to the
browser and merge as every slot member does.

What the family's ladder states of a size SHALL reach the control whole. A size's `Container` SHALL be laid over
`Segment`, except its corners, which SHALL be the track's; its `OutlineWidth` SHALL be the width a segment's outline is
drawn at; its `Gap` SHALL be the mark's distance to the content where `SelectedMark` states no padding. A `Stepper`
SHALL lay the size's look over its container, and take the size's type for its value and its icon size for its glyphs.
A layer nearer to the control SHALL win over a farther one whole: an instance's `Segment` over the theme's size, and the
instance's own size over that.

#### Scenario: A size that states its padding and its press

- **WHEN** a theme's `SegmentedTheme.Controls.Container.Large` states a padding of 20 by 4, corners of 16 and a press
  with corners of 12, and the track a padding of 3
- **THEN** a large control's segments have that padding and that press and corners of 13, its track corners of 16, and a
  medium one is drawn as before

#### Scenario: An instance beside the theme's size

- **WHEN** the theme's large size states an opacity and an elevation, and an instance's `Segment` states another opacity
- **THEN** the segment is drawn at the instance's opacity and the theme's elevation

#### Scenario: A thumb over a track

- **WHEN** a theme states `Track` with a fill and a padding of 3, `Segment` with no fill, and `Selected` with a fill
  and an elevation of 1
- **THEN** the selected segment is drawn as a raised box 3 inside the track, on the web and on Photon

#### Scenario: Joined segments

- **WHEN** a theme states `Segment` with a border of 1, `Gap = -1`, and `First` and `Last` with their outer corners
  fully round, and a control has three segments
- **THEN** the first segment's start corners and the last's end corners are round, the middle one's are square, and
  the line between two segments is 1 wide, on the web and on Photon

#### Scenario: A selected look wins over a place

- **WHEN** `First` states round start corners and `Selected` states every corner fully round, and the first segment
  is selected
- **THEN** all four of its corners are round

#### Scenario: A control of one segment

- **WHEN** the control has one segment and the theme states `Only`
- **THEN** it takes `Only`'s look, and neither `First`'s nor `Last`'s

#### Scenario: A disabled control

- **WHEN** `Segment.Disabled` dims the ink to 0.38 and its border to 0.12, and the control is disabled
- **THEN** each is drawn so, and the track's own opacity is 1

#### Scenario: A stepper's parts

- **WHEN** a theme states `Stepper = new StepperParts { Container = new PartStyle { Background = fill } }`
- **THEN** a `Stepper`'s container is drawn in `fill`, and a segmented control's track is not

### Requirement: A segmented control states what it does when its segments do not fit

`SegmentedTheme.Overflow` SHALL be `Truncate`, `Wrap` or `BreakLabel`, and `Truncate` when none is stated. Under `Truncate` the
control SHALL be one row no wider than what holds it, each label one line cut with an ellipsis where it does not fit
its segment. Under `Wrap` every label SHALL be drawn whole on one line, the segments SHALL flow onto as many lines as
they need inside the same track, `RunGap` apart, and the track SHALL grow by lines. Under `BreakLabel` a label that
does not fit its segment SHALL break onto lines inside it, never cut, its segment SHALL grow, and the others SHALL
keep their height, centred against it. A control whose segments fit SHALL be drawn alike under `Truncate` and `Wrap`,
and a control that does not stretch SHALL be no wider than what holds it.

#### Scenario: Five filters on a phone

- **WHEN** a control of "Todos · 7", "Por verificar · 7", "Em verificação · 0", "Verificado · 0" and
  "Não elegível · 0" is drawn 390 wide at the small size under `Overflow = SegmentedOverflow.Wrap`
- **THEN** every label is whole, the segments are on two lines, and the track holds both, on the web and on Photon

#### Scenario: The same control, cut

- **WHEN** it is drawn under `Truncate`
- **THEN** it is one line high and the labels that do not fit end in an ellipsis, as before this change

#### Scenario: Segments that fit

- **WHEN** a control of "Day", "Week" and "Month" is drawn 390 wide under `Truncate` and under `Wrap`
- **THEN** the two are drawn alike

#### Scenario: A label too long for its segment

- **WHEN** the second of three segments of `MaterialTheme` states a label that does not fit a third of 390
- **THEN** it is drawn whole on two lines or more, its segment is taller than 40, and the other two are 40 high,
  centred against it

### Requirement: A selected segment shows the mark its theme states

A segment that is selected SHALL draw `SegmentedTheme.SelectedGlyph` before its content, in `SelectedMark`'s size and
ink and at its gap from the content, centred with it; a segment that is not SHALL draw its content centred alone. The
mark SHALL be left out of the accessibility tree, and SHALL be drawn before the content a `segmentBuilder` draws. A
theme that states no glyph SHALL draw none.

#### Scenario: A check before the label

- **WHEN** a theme states a check of 18 with a gap of 8, and the second of three segments is selected
- **THEN** the second segment draws the check and its label centred as one group, the others their label centred, on
  the web and on Photon, and a screen reader hears three radios, the second selected, and no image

### Requirement: Material's segmented button is drawn from Material's tokens

`MaterialTheme` SHALL state its `Segmented` slot as Material 3's segmented button, each value from the component's
token file at the version the package names, and the distances the token file does not state from Compose's
Material 3.

#### Scenario: Three segments, the middle one selected

- **WHEN** a `SegmentedControl` of three segments is drawn under `MaterialTheme` with the second selected
- **THEN** it is 40 high; each segment has an outline of 1 in `Outline`; the first's start corners and the last's end
  corners are fully round; the second is filled in `SecondaryContainer` with a check of 18 and its label in
  `OnSecondaryContainer`; the others' labels are `OnSurface` in `LabelLarge`

#### Scenario: Disabled

- **WHEN** the control is disabled
- **THEN** its labels are `OnSurface` at 0.38 and its outlines `OnSurface` at 0.12
