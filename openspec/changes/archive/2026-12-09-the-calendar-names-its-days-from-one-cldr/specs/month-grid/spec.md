## MODIFIED Requirements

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
