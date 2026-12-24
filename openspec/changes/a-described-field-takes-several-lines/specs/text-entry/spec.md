## ADDED Requirements

### Requirement: A described field takes its lines

`TextInput` and `FormInput` SHALL take `lines`, 1 by default, and hand it to their entry. With more than one, the field's box
SHALL be as tall as a field of one line of the same size and the lines after its first, whatever it holds and whether or not it
has the focus, and what goes past its lines SHALL scroll. Its first line SHALL stand at the height a field of one line has its
text, and `leading`, `prefix`, `suffix` and `trailing` SHALL each be centred on it. A field of one line SHALL be written as it
was before it could take several. On the web Enter SHALL write a line in a field of several.

#### Scenario: A message of four lines

- **WHEN** `TextInput(message, SetMessage, "Message", lines: 4)` is drawn beside a field of one line of the same size
- **THEN** its box is three lines of its text taller, on the web and on Photon

#### Scenario: What stands beside the text

- **WHEN** a field of four lines has a leading glyph, a prefix and a trailing button
- **THEN** the middle of each is the middle of the first line, which is where the middle of a field of one line is

#### Scenario: Typing past its lines

- **WHEN** nine lines are typed, with Enter between them, in a field of four in a browser
- **THEN** it holds the nine, its box has not moved nor grown, and its last line is in view

### Requirement: A field of several lines is refused where it cannot be drawn

`TextInput` SHALL throw when it is made with fewer than one line, and when it is made with several and `obscure`, since no target
hides what is typed in several.

#### Scenario: A password of two lines

- **WHEN** `TextInput(password, SetPassword, "Password", obscure: true, lines: 2)` is made
- **THEN** it throws an `ArgumentException` that names `lines` and says why

### Requirement: The server's page keeps the first line break of a text

The server's HTML of a `textarea` or a `pre` whose content starts with a line break SHALL hold one more, the one a parser drops,
so that what the page shows before any script runs is what the node holds.

#### Scenario: A reply above a quotation

- **WHEN** a field of three lines holds an empty line and then the quoted text, and the page is read with no script
- **THEN** the field's value starts with the empty line
