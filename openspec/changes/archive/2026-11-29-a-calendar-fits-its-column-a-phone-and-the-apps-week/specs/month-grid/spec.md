## ADDED Requirements

### Requirement: A day's column is headed with the culture's short day names

`Calendar` SHALL head each day's column with `CalendarNames.DayNamesShort`, which SHALL be the active format culture's
`DateTimeFormatInfo.ShortestDayNames`, Sunday first. The server SHALL send that table in the culture's format data, and
the browser's `CalendarNames` SHALL answer it verbatim. With no format data for the culture, the browser SHALL answer
`Intl`'s abbreviated weekday names, the nearest width `Intl` offers.

#### Scenario: A pt-PT header

- **WHEN** a `Calendar` is drawn in pt-PT, on the server, in the browser and on Photon
- **THEN** its columns read "dom.", "seg.", "ter.", "qua.", "qui.", "sex.", "sáb.", each whole in its 44 dp column

#### Scenario: The browser reads the server's table

- **WHEN** the browser's `CalendarNames.dayNamesShort` is asked in en-US with the culture data the server sent
- **THEN** it answers "Su" for Sunday, the server's `ShortestDayNames`, and not the abbreviated "Sun"

#### Scenario: A switch whose data could not be fetched

- **WHEN** the browser switches to en-US and no format data arrives for it
- **THEN** `CalendarNames.dayNamesShort` answers `Intl`'s "Sun" for Sunday

### Requirement: An app names the day a calendar's week starts on

`Calendar`, `DatePicker` and `DateTimePicker` SHALL take `DayOfWeek? firstDayOfWeek`. A day SHALL start the grid's
weeks, head its first column and bound the keyboard's row start and row end; null SHALL be the culture's
`CalendarNames.FirstDayOfWeek`.

#### Scenario: A pt-PT calendar starting on Monday

- **WHEN** a `Calendar` is drawn in pt-PT with `firstDayOfWeek: DayOfWeek.Monday`
- **THEN** its first column reads "seg." and the 1st of December 2026, a Tuesday, sits in its second column

#### Scenario: The culture's day when the app names none

- **WHEN** a `Calendar` is drawn in pt-PT with no `firstDayOfWeek`
- **THEN** its first column reads "dom.", as CLDR starts pt-PT's week

### Requirement: A date picker opens its calendar in a sheet in a compact window

`DatePicker` SHALL open its calendar in a `BottomSheet` named "Choose date" in a window narrower than the medium size
class (600 dp), and in a panel anchored under its field from that width up. A day picked, the scrim and Esc SHALL close
the sheet, and the focus SHALL go back to the button that opened it. The browser SHALL hold one of the two once the
page has hydrated.

#### Scenario: A phone

- **WHEN** a date picker's opener is pressed in a window 390 dp wide
- **THEN** the calendar rises in a sheet at the bottom of the window, and no anchored panel opens

#### Scenario: A desktop

- **WHEN** the opener is pressed in a window 768 or 1280 dp wide
- **THEN** the calendar opens in the anchored panel under the end of the field, and no sheet opens

#### Scenario: A day picked in the sheet

- **WHEN** a day is pressed in the sheet
- **THEN** the picker reports it and the sheet closes

#### Scenario: Esc closes the sheet

- **WHEN** the opener is focused in a window 390 dp wide, Enter opens the sheet and Esc is pressed
- **THEN** the sheet closes and the focus is on the opener, on the web while the sheet's exit still plays, and on Photon
