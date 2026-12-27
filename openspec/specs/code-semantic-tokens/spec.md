# code-semantic-tokens Specification

## Purpose
What a language service says the names of a document are, on both targets: when it is asked, how its answer is drawn
over the grammar's colours, how the colours follow the text as a person types until the next answer, and what a
theme says of a parameter.

## Requirements

### Requirement: What a service says is drawn over the grammar

An editor given `ICodeSemanticTokenProvider`s SHALL draw each token the first that answers gives in the colour the theme
has for its kind, and everything else in the grammar's. A token over lines SHALL colour each of them. A token of
`CodeTokenKind.Plain` SHALL be drawn in the text's colour, whatever the grammar took it for. Of tokens over one place
the one that starts first SHALL be drawn, and what stands outside the document SHALL be left out. What a token colours
SHALL NOT change where the completion opens.

#### Scenario: A property the grammar took for a type

- **WHEN** a provider answers that `Total`, which the grammar draws as a type, is a property
- **THEN** it is drawn in a property's colour, on the web and on Photon

#### Scenario: Neither one nor the other

- **WHEN** a provider answers `Plain` for a name the grammar draws as a type
- **THEN** the name is drawn in the text's colour

#### Scenario: A name inside a comment

- **WHEN** a provider answers a parameter inside a documentation comment
- **THEN** the name is drawn as a parameter, the comment goes on around it, and the completion does not open there

### Requirement: The service is asked when a document opens and after an edit

The providers SHALL be asked about a document when it opens and 300 ms after an edit, however much more is typed in
between, one question at a time. They SHALL be asked in the order the app gave them until one answers other than null,
an empty answer included. Handing other providers over SHALL ask the new ones at once, and handing none SHALL give the
grammar its colours back.

#### Scenario: Typing without a stop

- **WHEN** a word is typed within 300 ms
- **THEN** the provider is asked once, about the text with the whole word

#### Scenario: Not its document

- **WHEN** the first provider answers null and the second answers tokens
- **THEN** the second's are drawn

#### Scenario: Another document

- **WHEN** a question is out and the editor is given another document
- **THEN** the question is cancelled, the colours go and the new document is asked about

### Requirement: The colours are kept until the next answer

What was answered SHALL move with the text through every edit, those of several carets included, and be drawn until the
next answer comes. A name typed in, or on at either end, SHALL keep its colour whole. What is typed beside an operator,
a bracket, a string or a comment SHALL NOT take their colour. A change of language SHALL drop the colours and ask the
providers again. An answer about a text edited since
SHALL be moved through those edits and drawn, and the text asked about again.

#### Scenario: A line put in above

- **WHEN** a line is inserted above a coloured name
- **THEN** the name keeps its colour on the line under

#### Scenario: A name typed after a bracket

- **WHEN** a provider coloured the bracket of `Add(` and a name is typed after it
- **THEN** the bracket's colour stays on the bracket alone

#### Scenario: A slow service

- **WHEN** three characters are typed on the line while a question is out, and then the answer comes
- **THEN** the names are coloured where they stand now, and the provider is asked again

### Requirement: A service that fails changes nothing

A provider that throws SHALL be reported through `Failed` and the next one asked. When none answers and one of them
failed, the colours SHALL stay as they were. When every provider answers null, they SHALL go.

#### Scenario: A server that stopped

- **WHEN** a document is coloured, a character is typed and the only provider throws
- **THEN** `Failed` is raised once and the names keep their colours

### Requirement: A theme colours a parameter apart

`IAppTheme.Code` SHALL answer a colour for `CodeTokenKind.Parameter` out of the theme's palette when the theme does not
answer its own, the same on both targets. In the SDK's themes a parameter, a function, a type and a property SHALL be
told apart in light and in dark, and each SHALL read at 4.5:1 or more on the code's surface, at either contrast.

#### Scenario: A theme of the app's own

- **WHEN** a theme that implements no `Code` is asked for a parameter's colour
- **THEN** it answers the text of its primary colour's subtle ground

#### Scenario: Photon's theme

- **WHEN** a type and a function are drawn under `PhotonTheme`
- **THEN** their colours differ
