# Pickers, the calendar and the file upload take every part's look from the theme

Designs #2573 (slice 9 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue
of feature #2452 of epic #1035. It is the whole family's design: measured against what fidelity to the authors
needs, the family is 11 points and not the plan's 5, so it is delivered in three slices (`design.md`, "The slices"),
each with a change of its own that takes over its task group and its requirements.

## Why

After #815 a picker's closed field is the text field's. What it opens is not the theme's: a panel is written three
times (`Select.cs`, `TimePicker.cs`, `DatePicker.cs`) on `theme.Surface` under `theme.Border`, its rows twice, and a
calendar's selected day, today and a day out of range in `Calendar.Cell`. `CalendarTheme` holds 20 loose members,
`InputTheme` keeps three for the panel, and the census lists 45 lines for the family
(`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/inputs-and-pickers.baseline.txt`). A file upload's
drop area is the field's container with a dragged file's look written over it.

So a design language cannot say its own. Read in Google's sources on 2026-12-27, Material 3's day is a mark of 40
in a cell of 48, set in Body large, with today outlined in the primary colour and a selected row of a select on
`SurfaceVariant`. `MaterialTheme` lays its days 40 apart, sets them in the Body medium role and its weekdays, muted,
in Body small. Polaris's and Ant Design's drop areas are dashed, and no theme can say so although the vocabulary
has had a dashed border since #712.

## What Changes

- **A picker's panel and its rows are a record of the field's slot**, `InputTheme.Options`: the panel, an option's
  row, label and check, the option the keys stand on and the chosen one as sets laid over, a group's label, the gap
  to the field, a height the panel scrolls within, and how it enters and leaves. `Select` and `TimePicker` read it.
- **A calendar's day is a mark in a cell**, and today and selected are sets laid over it, in that order. A day out
  of range is the mark's disabled look. `CalendarTheme`'s 20 loose members go; its panel and its opener are parts.
- **A file upload has a record of its own**, `InputTheme.Upload`: the drop area, whose border a theme states dashed,
  the look laid over it while a file is carried over it, and each file's row with its failed look.
- **`MaterialTheme` states Material 3's calendar and select menu** from Google's token files, and three of its
  values that are not Material's are corrected.

## For an app

An app that states neither slot writes nothing, and under `PhotonTheme` is drawn as it was. One that states a
member writes the part: `new CalendarTheme { CellSize = 44 }` is `new CalendarTheme { Rest = new() { Cell = new() {
Width = 44, Height = 44 } } }`. A theme that restyled its fields' fill restyled its drop areas with them, and now
states the drop area's own. None of the five apps measured states a member of `CalendarTheme` (searched on
2026-12-27; Auth forwards a theme's own).

## Capabilities

### Modified Capabilities

- `theme-slots`: a picker's options, the calendar's parts and sets, the upload's record; the slots' defaults;
  Material's calendar and options.
- `catalog-look`: the six components write no look.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `OptionsTheme`, `OptionParts`, `CalendarParts`, `UploadTheme`,
  `UploadParts`; `InputTheme` and `CalendarTheme`; `PhotonTheme`. No new primitive: a dashed border, a part that
  enters and leaves and a part that is not drawn are #712's and #2575's.
- **Components**: `Select`, `TimePicker`, `DatePicker`, `DateTimePicker`, `Calendar`, `FileUpload`;
  `BottomSheet`'s internal `Fill` goes. `CultureSwitcher` writes no look and does not change. The roles, the keys
  and what a screen reader hears do not change.
- **Material**: the two slots, from `DatePickerModalTokens`, `MenuTokens`, `md.comp.date-picker.docked` and
  `md.comp.outlined-select`.
- **Realizers**: none changes. The TypeScript twins of the records and the bridge's JSON follow.
- **Public surface**: moves in `eQuantic.UI.Primitives`, `eQuantic.UI.Components` and `eQuantic.UI.Material`.
  **Developer surface outside C#**: does not move.
- **Principles** (`docs/PRINCIPLES.md`): 2 (a panel, a day and a drop area as every language has them, not one
  app's), 5 (`Cell`, `Day`, `Options`, `DraggedOver`), 6, 13 (the 23 members go, none kept) and 15. It bends none.
