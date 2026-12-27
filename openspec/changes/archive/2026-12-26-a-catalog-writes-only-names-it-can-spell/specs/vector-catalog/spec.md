## ADDED Requirements

### Requirement: The catalog writes only the names it can hold whole

A file whose path under the assets folder holds a control character (U+0085 among them), U+2028, U+2029, or a
backslash that is not the system's own path separator SHALL get no member of `Vectors`. The build SHALL say so on
one line of its error output, the name written with each such character as its code, and the class SHALL carry the
other drawings and nothing else.

#### Scenario: A file name with a line separator

- **WHEN** an app's assets folder holds `good.svg` and a second drawing whose name holds U+2028
- **THEN** `Vectors` declares `Good` alone, and the build writes one line naming the second file with `\u2028` in it

#### Scenario: A backslash in a name on a system whose separator is `/`

- **WHEN** an app built on macOS or Linux has a drawing whose file name holds a backslash
- **THEN** it gets no member, and the build says so
