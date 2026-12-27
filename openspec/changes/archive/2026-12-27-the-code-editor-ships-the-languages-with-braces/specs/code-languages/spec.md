## ADDED Requirements

### Requirement: The code editor ships the languages written with braces

`CodeLanguages.For` SHALL answer a language of its own for Java, Kotlin, Go, Rust, C, C++, Swift and PHP, by name and by the
extensions their files have. Each SHALL colour its own words, strings, numbers, comments and attributes, the same on the web and on
Photon, and SHALL carry what closes a construct over the lines the construct takes. Each SHALL declare its comments, its brackets and
its indentation, which the editor's commands follow.

#### Scenario: A comment inside a comment

- **WHEN** a line of Kotlin, Rust or Swift opens a block comment inside another, and the next line closes one
- **THEN** what follows is still a comment, and after the second close it is code
- **AND** in Java, Go, C and C++ the first close ends it

#### Scenario: A raw string with a delimiter of its own

- **WHEN** a raw string of Rust, C++ or Swift holds a quote, or a close with another delimiter
- **THEN** it goes on, over as many lines as it takes, to the close its own delimiter makes

#### Scenario: A quote in an expression of a string

- **WHEN** a string of Swift, Kotlin, PHP or a template of TypeScript holds an expression, and the expression a string of its own
- **THEN** the string around it goes on to its own closing quote
- **AND** a line that nests them past what is read is coloured as text, with no failure

#### Scenario: An expression that closes nowhere on its line

- **WHEN** a template of TypeScript holds an expression that goes on over lines, or one with a regular expression a quote is written in
- **THEN** the template ends at its own closing mark, as if it held no expression, and the lines after it are code
- **AND** a line of any number of them is read a fixed number of times

#### Scenario: A lifetime

- **WHEN** a line of Rust holds `&'a str` and `'a'`
- **THEN** the first is a word and the second a character

#### Scenario: A page of PHP

- **WHEN** a file opens with markup and holds `<?php … ?>`
- **THEN** the markup is coloured as markup, the tags as marks and what is between them as PHP
- **AND** a snippet that starts with code and has no tag is coloured as PHP

### Requirement: An app's own language over the shared scan says only its shapes

A language that derives from `CurlyBraceLanguage` SHALL give its tables of words, and MAY say how a string opens and ends, what a word
and an attribute are, whether block comments nest and what separates digits. The scan SHALL ask for the end of a string in one place,
for the line it opens on and for the ones it goes on over. A language that says no rules SHALL comment with `//` and `/* … */`, and
one that says no constants SHALL have `true`, `false` and `null`.

#### Scenario: A language that says only its words

- **WHEN** an app's language gives its reserved words and its types, and an editor in it toggles the comment of a line
- **THEN** the line starts with `//`, and `null` is coloured as a constant

#### Scenario: An attribute of C# whose string holds a bracket

- **WHEN** a line holds `[Page("/a]b")]`
- **THEN** the whole of it is one attribute

#### Scenario: Marks that open and never close

- **WHEN** a line holds any number of `[[` in C, of `#[` in Rust or PHP, of `<<<` in PHP or of `#` in Swift, and none of them closes
- **THEN** the line is read a fixed number of times, and is not copied at each

#### Scenario: Marks that never close in many tags of PHP

- **WHEN** a line holds any number of `<?=#[?>`
- **THEN** the line is read a fixed number of times, because what one tag looked for to the end of the line no other one does

#### Scenario: A list of C# at the start of a line

- **WHEN** a line starts with `[new Row(1), rows[0]]` or `[.. rows]`
- **THEN** none of it is an attribute, and `[return: NotNull]` is one

#### Scenario: A quote in a template of TypeScript

- **WHEN** a template literal goes on over lines and one of them holds `class="card"`
- **THEN** the line is a string to its end, and the template ends at its closing backtick
