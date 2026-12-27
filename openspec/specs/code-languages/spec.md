# code-languages Specification

## Purpose
What the code editor's lexers read in each language it ships, the same on the web and on Photon, beginning with the white space a language skips between two tokens.

## Requirements

### Requirement: A language skips its own white space alone

A lexer of the code editor SHALL skip, between two tokens, the white space its own language has and no other character,
the same on the web and on Photon: space, tab, line feed and carriage return in JSON (RFC 8259, section 2) and in XML
(1.0, production S); those and form feed in Python, whose line feed and carriage return end the line; and in C# and
TypeScript what `char.IsWhiteSpace` accepts, which is C#'s white space and its new lines. Any other character SHALL be
read as a character of the line, so a name separated from what follows it by one is not a key, an attribute or a call.

#### Scenario: Every code unit between two numbers

- **WHEN** each UTF-16 code unit is put between `1` and `2` and the line is read by each language, in C# and in the
  browser's twin
- **THEN** the units no token covers are exactly that language's white space

#### Scenario: A no-break space after a JSON string

- **WHEN** a JSON line holds `"name"`, U+00A0 or U+0085, and a colon
- **THEN** `"name"` is coloured as a string and not as a key, and with a space or a tab in their place it is a key

#### Scenario: A no-break space after an XML or a Python name

- **WHEN** an XML line holds a name, U+00A0 and `=`, and a Python line holds a name, U+00A0 and `(`
- **THEN** neither name is coloured as an attribute or as a call

#### Scenario: A no-break space after a C# name

- **WHEN** a C# line holds a name, U+00A0 and `(`
- **THEN** the name is coloured as a call, since C# reads U+00A0 as white space
