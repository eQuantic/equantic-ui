## ADDED Requirements

### Requirement: A date's serial is Excel's

A date's value SHALL be Excel's serial: 1 for 1 January 1900, 59 for 28 February, 61 for 1 March, and the days since 30
December 1899 from there. 60, Excel's 29 February 1900, SHALL be a value a formula may hold. A date before 1 January
1900 SHALL be read as text. A formula's date before the calendar's first day or after 31 December 9999 SHALL be shown
as `####`, and a date series filled past that day SHALL go on as numbers. The document SHALL hold the clock its date and time chords and its calculator read.

#### Scenario: The first days

- **WHEN** in `en-US`, `1/1/1900`, `2/28/1900`, `3/1/1900` and `12/31/1899` are written into cells
- **THEN** they hold the serials 1, 59 and 61 and the text `12/31/1899`, and each shows what was typed

#### Scenario: Past the calendar

- **WHEN** in `en-US`, A1 holds `=DATE(9999,12,31)+1` and B1 `=A1-1`
- **THEN** A1 shows `####` and B1 shows `12/31/9999`

#### Scenario: The clock of the chords

- **WHEN** an app sets the document's clock to 31 January 2024 and Ctrl+; is pressed in `en-US`
- **THEN** the entry holds `1/31/2024`
