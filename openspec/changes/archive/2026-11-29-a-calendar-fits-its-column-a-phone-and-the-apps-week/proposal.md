# Proposal

Closes #2019, a Bug under the feature #202 (date pickers), and #2020, a User Story under the same feature.

## Why

A pt-PT calendar cut its weekday names to "domi…" and "segu…". `Calendar` headed a day's 44 dp column with
`CalendarNames.DayNamesShort`, which read `DateTimeFormatInfo.AbbreviatedDayNames`, and pt-PT abbreviates with whole
words ("domingo", "segunda"). Its week also started on Sunday, as CLDR says pt-PT's does, with no way for an app whose
readers work Monday to Friday to start it on Monday without changing its culture.

A date picker opened its calendar in a panel anchored under its field at every width. On a phone that panel covers the
page around the field and sits where a thumb reaches last; #202 owed the mobile tier since its first slices.

## What Changes

- **The header reads the short width.** `CalendarNames.DayNamesShort` reads `ShortestDayNames`, CLDR's short width, in
  every culture: pt-PT "dom.", en-US "Su", fr-FR "di", de-DE "So.". The server sends the table in the culture's format
  data (`shortestDayNames`), and the browser's `CalendarNames` reads it verbatim. The rule is written once, in C#.
- **The fallback, said and pinned.** With no catalog, which happens only on a culture switch in the browser while
  `/_equantic/culture/{name}.json` cannot be reached, the twin reads `Intl`'s abbreviated width, since `Intl` has no
  short width. A spec pins it, and the wiki says it.
- **The app names the week's first day.** `Calendar`, `DatePicker` and `DateTimePicker` take
  `DayOfWeek? firstDayOfWeek = null` last, and so do their factories (before `labelHidden`): null is the culture's
  day, as before.
- **A phone's picker opens a sheet.** In a compact window (narrower than 600 dp) the opener raises the calendar in a
  `BottomSheet`, centred; from a medium window up it stays in the anchored panel. The SDK decides by the window's size
  class (`AdaptiveNode`), and the app writes nothing. The browser holds one arm once the page has hydrated (#1783), so
  the sheet and the panel are never open together.
- **A layer that leaves gives the focus back.** The browser's reconciler keeps a modal layer in the document while
  its exit motion plays, and removed it afterwards, outside any render pass. Still marked as a trap while it left, it
  was never reconciled as closed, and the focus it held fell to the body: a date picker's sheet closed with Esc left
  the keyboard nowhere. A leaving layer drops its trap markers, so the pass that closes it gives the focus back. It
  holds for every `Dialog`, `Drawer` and `BottomSheet` with an exit motion.
- **A sheet is named.** `BottomSheet` takes `string? label = null` last, its accessible name: the picker's says
  "Choose date".

For a developer: a header in en-US now reads "Su Mo Tu", in fr-FR "di lu ma", in de-DE "So. Mo. Di.". One migration
line: a test that pinned a calendar header's abbreviated names pins the short ones. A call that compiled still
compiles; the constructors widen, so a reference compiled against the old signature must be rebuilt.

## Impact

- `src/eQuantic.UI.Primitives`: `CalendarNames.DayNamesShort`.
- `src/eQuantic.UI.Web`: `CultureFormatBridge` sends `shortestDayNames`.
- `src/eQuantic.UI.Runtime`: the culture data's `shortestDayNames`, the invariant culture's, the twin, and the
  reconciler's leaving layer.
- `src/eQuantic.UI.Components`: `Calendar`, `DatePicker`, `DateTimePicker`, `BottomSheet` and their factories, and
  the transpiled modules the runtime carries. Photon draws the same components.
- The public surface moves (four constructors, three factories, four properties), declared in the API file; the
  developer surface does not.

Principles followed: the SDK decides from what it knows (the window's size class), not the app; one rule written once
with the twin reading it verbatim; Flutter heads its calendar with a width shorter than the abbreviated one too.
