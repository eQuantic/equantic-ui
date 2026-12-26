## ADDED Requirements

### Requirement: The font catalog writes only the names it can hold whole

A font file whose name, or the resource name it is embedded under, holds a control character (U+0085 among them),
U+2028, U+2029, or a backslash that is not the system's own path separator SHALL give its family nothing in
`Fonts`. The build SHALL say so on one line of its error output, and the class SHALL carry the other families and
nothing else, and SHALL not exist where no family is left. A name the SDK's list of fonts cannot hold on one line
SHALL stop the build instead. Every error the build reports against a font file SHALL be one line.

#### Scenario: A font file name with a line separator

- **WHEN** an app ships `Good.ttf` and a face of another family whose file name holds U+2028
- **THEN** `Fonts` declares the member of `Good.ttf`'s family alone, and the build writes one line naming the
  second file

#### Scenario: Every font is left out

- **WHEN** a build leaves out every font of an app whose earlier build wrote `Fonts`
- **THEN** the earlier class is gone, and the app compiles without one

#### Scenario: An error against a file in an oddly named folder

- **WHEN** a file that is not a font lies in a folder whose name holds a line feed
- **THEN** the build's error is one line, the folder's name written with `\u000A` in it
