## MODIFIED Requirements

### Requirement: A typed input is read as the value it means

A cell SHALL hold, beside the input that was written into it, the value the input means, read when it is
written, in the culture the app runs in, by .NET's own rules and as Excel reads it, on every target: a number
written with the culture's digits, sign, decimal separator and exponent, its group separator accepted only where
it separates whole groups as the culture writes them, and a trailing percent sign dividing it by a hundred; a
date, a time or both, in the culture's order and names and in the shapes Excel reads; a boolean, when the input
is the culture's word for true or for false in any case; an error, when the input is one of Excel's seven error
codes; text otherwise. An empty input SHALL hold no value. The value SHALL stay what it was read as when the
culture changes later, as Excel keeps it.

#### Scenario: Numbers in English

- **WHEN** the culture is `en-US` and `1234567`, `1,000`, `7,01`, `-1.5e3` and `50%` are written into cells
- **THEN** they hold the numbers 1234567, 1000 and -1500, the text `7,01`, and the number 0.5

#### Scenario: Numbers in Portuguese

- **WHEN** the culture is `pt-BR` and `7,01`, `7.01`, `1.000,5` and `1.00,5` are written into cells
- **THEN** they hold the number 7.01, the text `7.01`, the number 1000.5 and the text `1.00,5`

#### Scenario: Dates, booleans and errors

- **WHEN** the culture is `pt-BR` and `10/12/2026`, `14:30`, `verdadeiro`, `FALSO` and `#N/A` are written into cells
- **THEN** they hold the date 10 December 2026, the time 14:30, the booleans true and false, and the error `#N/A`

#### Scenario: The same reading on both targets

- **WHEN** the conformance table of inputs runs in `en-US`, `pt-BR`, `de-DE` and `fr-FR`
- **THEN** the engine in .NET and its transpiled twin in the browser read every input as the same value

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

### Requirement: A date or a time is typed in the shapes Excel reads

An input SHALL be a date where it is two or three numbers with a slash, a hyphen or the culture's own mark between each
two, in the culture's order or from the year down, or a day, a month's name and a year, the name in full, in short or by its
first letters where no other month begins so. A year of two digits SHALL be of the years 1930 to 2029, two numbers that are
no day of the current year SHALL be the first of a month, and 29 February 1900 SHALL be the serial 60. It SHALL be a time of
day where it is hours and minutes with a colon, seconds and their fraction after them, or an hour with the word for the
morning or the afternoon after a space; one part of it may be past what it counts to. Both SHALL be read together with a
space between them. A date with a month's name in English's order SHALL need its comma. A month's name and one number after
it SHALL be a year where the culture writes a day before its month and a month before its year, and a day in any other. What the
culture itself writes as a short date, a day and its month, a month and its year or a time SHALL be read back, with its own
characters, marks and clock, and a code that is no date (`A10-12`) SHALL be text. The same reading SHALL serve a criterion, `DATEVALUE`,
`TIMEVALUE` and a text in arithmetic, on both targets.

#### Scenario: Years of two digits

- **WHEN** in `en-US`, `1/31/29` and `1/31/30` are written into cells
- **THEN** they hold the dates 31 January 2029 and 31 January 1930

#### Scenario: A month's name

- **WHEN** in `en-US`, `31 Jan 2024`, `January 31, 2024`, `Sept 5, 2024` and `January 31 2024` are written into cells
- **THEN** the first three hold their dates and the last the text `January 31 2024`

#### Scenario: A month and one number

- **WHEN** `Jan 24` is written in `en-US`, `jan/24` in `pt-BR` and `Ionawr 24` in `cy-GB`, whose short date is `31/01/2024`
  and whose day and month are `Ionawr 31`
- **THEN** the first and the last hold 24 January of the current year and the second 1 January 2024

#### Scenario: A date as its culture writes it

- **WHEN** `2024年1月31日` is written in `ja-JP`, `31 जनवरी 2024` in `hi-IN` and `31.1.2024 13.30` in `fi-FI`
- **THEN** the first two hold 31 January 2024 and the last that day at half past one in the afternoon

#### Scenario: A clock

- **WHEN** in `en-US`, `1:30 PM`, `25:00`, `1:30PM` and `25:61` are written into cells
- **THEN** they hold the time 13:30, the number of days 1.0416666666666667, the text `1:30PM` and the text `25:61`
