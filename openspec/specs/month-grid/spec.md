# month-grid Specification

## Purpose
What the month grid (`Calendar`, and the `DatePicker` that opens it) counts in, and how a day is counted
in the culture's calendar (`CultureCalendar`), so the month a grid shows, titles and pages is the one the
culture's own calendar names, the same on the server, in the browser and on Photon.

## Requirements

### Requirement: A day is counted in the culture's calendar on both sides

`CultureCalendar` SHALL answer a `DateOnly`'s year, month and day, its month's first day and length, and a move by
months or by years in the active format culture's calendar, as .NET's
`CultureInfo.CurrentCulture.DateTimeFormat.Calendar` answers them, in the browser as in .NET. A move SHALL
keep the day of the month and cut it to the last day the target month has.

#### Scenario: A Persian day

- **WHEN** browser-side code in fa-IR asks `CultureCalendar.YearOf`, `MonthOf` and `DayOf` of
  `new DateOnly(2024, 1, 17)`, and `FirstOfMonth` of it
- **THEN** it answers 1402, 10 and 27, and the 22nd of December 2023, as .NET answers

#### Scenario: A move cut to the month's last day

- **WHEN** browser-side code in fa-IR asks `CultureCalendar.AddYears(new DateOnly(2025, 3, 20), 1)`, the
  30th of Esfand 1403
- **THEN** it answers the 20th of March 2026, the 29th of Esfand 1404, as .NET's `Calendar.AddYears` does

#### Scenario: A Gregorian culture

- **WHEN** the same questions are asked in en-US
- **THEN** each answers what `DateOnly` itself answers

### Requirement: The month grid is the culture calendar's month

`Calendar` SHALL lay out, title and page the culture calendar's month: the title names that month with the
culture's month name and that calendar's year, a cell shows that calendar's day and announces it in the
same count, a day outside that month is a hole, and the chevrons and the keyboard's page and section moves
go a month and a year of that calendar. In a Gregorian culture the grid SHALL be what it was.

#### Scenario: January 2024 in fa-IR

- **WHEN** a `Calendar` selecting the 17th of January 2024 is built in fa-IR
- **THEN** its title is `دی 1402`, its first cell of the month is the 22nd of December 2023 showing 1, the
  selected cell shows 27, and the 21st of January 2024 is a hole

#### Scenario: A year that is not the Gregorian count

- **WHEN** the same `Calendar` is built in th-TH
- **THEN** its title names January and the year 2567

#### Scenario: Paging a month

- **WHEN** the next-month chevron is pressed on `دی 1402` in fa-IR
- **THEN** the grid shows `بهمن 1402`, from the 21st of January to the 19th of February 2024

#### Scenario: A bounded calendar's last month

- **WHEN** a `Calendar` showing November 2077 is built in ar-SA, whose Um Al Qura calendar writes up to
  the 16th of November 2077, its last month's last day
- **THEN** it draws that month's 30 days, and its trailing week, past the calendar's range, is holes

### Requirement: A move past the calendar's range is refused in its words

`CultureCalendar.AddMonths` and `AddYears` SHALL refuse a move to a month the culture's calendar does not
count with .NET's `ArgumentOutOfRangeException` in that calendar's words, in the browser as in .NET, and
`CultureCalendar.FirstDay` and `LastDay` SHALL answer the calendar's `MinSupportedDateTime` and
`MaxSupportedDateTime` as days.

#### Scenario: Past Um Al Qura's last year

- **WHEN** browser-side code in ar-SA evaluates `CultureCalendar.AddMonths(CultureCalendar.LastDay, 1)`
- **THEN** it throws "Valid values are between 1318 and 1500, inclusive. (Parameter 'year')", with the actual
  value 1501, as .NET does

#### Scenario: Past the Gregorian calendar's last day

- **WHEN** browser-side code in en-US evaluates `CultureCalendar.AddMonths(CultureCalendar.LastDay, 1)`
- **THEN** it throws "Year, Month, and Day parameters describe an un-representable DateTime.", as .NET does

### Requirement: The month grid stops at its calendar's range

`Calendar` SHALL NOT page past its calendar's first or last month, SHALL keep its keyboard's moves inside the
days the calendar writes, and SHALL draw a day the calendar does not write as a hole.

#### Scenario: The chevron past Um Al Qura's last month

- **WHEN** the next-month chevron is pressed on a `Calendar` counting in Um Al Qura and showing November 2077
- **THEN** the grid still shows that month, and nothing is refused

#### Scenario: December 9999

- **WHEN** a `Calendar` showing December 9999 is built in en-US
- **THEN** it draws the month's 31 days, its last week past them as holes, and its next-month chevron stays

### Requirement: A day's column is headed with the culture's short day names

`Calendar` SHALL head each day's column with `CalendarNames.DayNamesShort`, which SHALL be the active format culture's
short day names in CLDR's short width, Sunday first, read from the table the SDK carries (`CalendarNames.DayNamesShortFor`)
and never from the host's globalization data, so that every host heads a calendar the same way. A culture SHALL be looked
up by its name and then by its name with its last subtag removed; the invariant culture, and a culture the table does not
name, SHALL keep .NET's own `ShortestDayNames`. The server SHALL send that table in the culture's format data, and the
browser's `CalendarNames` SHALL answer it verbatim. With no format data for the culture, the browser SHALL answer
`Intl`'s abbreviated weekday names, the nearest width `Intl` offers.

#### Scenario: A pt-PT header

- **WHEN** a `Calendar` is drawn in pt-PT, on the server, in the browser and on Photon
- **THEN** its columns read "dom.", "seg.", "ter.", "qua.", "qui.", "sex.", "sáb.", each whole in its 44 dp column

#### Scenario: The same header on every host

- **WHEN** `CalendarNames.DayNamesShort` is asked in pt-PT, en-US, de-DE, zh-CN and zh-TW, on Windows and on Linux
- **THEN** both answer "dom. seg. ter. …", "Su Mo Tu …", "So. Mo. Di. …", "周日 周一 …" and "日 一 二 …", and never the
  narrow letters Windows' .NET answers for `ShortestDayNames`

#### Scenario: The browser reads the server's table

- **WHEN** the browser's `CalendarNames.dayNamesShort` is asked in en-US with the culture data the server sent
- **THEN** it answers "Su" for Sunday, the server's short name, and not the abbreviated "Sun"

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
