# Tasks

## 1. The header

- [x] 1.1 `CalendarNames.DayNamesShort` reads `ShortestDayNames`; the bridge sends `shortestDayNames`; the twin reads it verbatim
- [x] 1.2 The five cultures' header pinned (pt-PT, pt-BR, en-US, de-DE, zh-CN), and the fallback's divergence pinned in the twin's spec
- [x] 1.3 The tests fail with the header reading the abbreviated table, on both sides

## 2. The week's first day

- [x] 2.1 `firstDayOfWeek` on `Calendar`, `DatePicker`, `DateTimePicker` and their factories, carried by `AdoptConfig`
- [x] 2.2 A pt-PT calendar starting on Monday, on the web and on Photon; the tests fail with the culture's day forced
- [x] 2.3 The day is read by name, not cast: a cast of an enum the twin types `any` fails the runtime's strict `tsc`, which is #2025

## 3. The sheet

- [x] 3.1 `DatePicker` opens a `BottomSheet` in a compact window and the anchored panel from medium up; `BottomSheet` takes a label
- [x] 3.2 At 390, 768 and 1280 on Photon and on the web; a day picked closes the sheet
- [x] 3.3 In Chrome at 390 and 1280 px: the header whole, the sheet at 390 and the panel at 1280
- [x] 3.4 A modal layer that leaves with its exit motion stops being a trap as it starts leaving, so the focus goes back to its opener; the spec fails without it, and Chrome measured the focus on the body before it

## 4. Documentation

- [x] 4.1 The wiki in every language its pages are written in, Upgrading included
- [x] 4.2 The ledger entry, under `docs/ledger/`
