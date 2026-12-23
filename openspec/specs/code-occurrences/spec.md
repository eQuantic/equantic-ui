# code-occurrences Specification

## Purpose
Where else the name at the caret stands in the document, on both targets: who answers it, a language service or the
text itself; when it is asked and dropped, so what is washed is a reader's and never a writer's; and how a place
that writes the name is told from one that reads it.

## Requirements

### Requirement: The places of the name at the caret are washed

Once the caret has rested on a name for the session's delay, the editor SHALL wash every place its provider
answers for it, on both targets. The names SHALL keep a contrast of 4.5 to 1 through the washes in the SDK's own
theme. A place that writes the name SHALL be washed apart from one that reads it. The
washes SHALL stand under the marks the person asked for: the find's matches, the brackets and the selection.

#### Scenario: Read and written

- **WHEN** the caret rests on `total` in `total = total + 1;` and the provider answers one place written and one read
- **THEN** both are washed, in two colours

#### Scenario: The caret on no name

- **WHEN** the caret moves to a blank line
- **THEN** nothing is washed and no provider is asked

### Requirement: When the places are asked and dropped

The session SHALL ask after the caret moves with no edit and rests for `Delay`, about the document as it is then.
It SHALL drop what it shows as soon as the text changes, and when the selection leaves one line or goes past one
word. A caret that moves inside a place already shown SHALL ask nothing. An answer that comes after the caret
left the name, or after an edit, SHALL be dropped.

#### Scenario: Typing

- **WHEN** a letter is typed in a name whose places are washed
- **THEN** the washes go, and none comes back until the caret moves

#### Scenario: From one place to another of the same name

- **WHEN** the caret moves from one washed place to another
- **THEN** the washes stay and no provider is asked

#### Scenario: A late answer

- **WHEN** a provider answers after the caret went to another name
- **THEN** its answer is not shown

### Requirement: Who answers

The providers SHALL be asked in the order the app gave them, and the first that answers anything but null SHALL be
taken, an empty answer included. One that throws SHALL be reported through `Failed` and counted as null. With no
provider, or when none answers, the places SHALL be those of the same word in the text, whole and in the same
case.

#### Scenario: A provider that is not for this name

- **WHEN** the first provider answers null and the second answers two places
- **THEN** the two places are washed

#### Scenario: With no provider

- **WHEN** the caret rests on `item` in `item items Item (item)` and the app handed no provider
- **THEN** the first word and the one in the parentheses are washed

### Requirement: A host that draws no wash asks nothing

A controller SHALL ask no provider until its host turns the session on. The ready-made `CodeEditor` SHALL turn it
on unless `HighlightOccurrences` is false.

#### Scenario: A diff's side

- **WHEN** the caret rests on a name in a `CodeDiff`
- **THEN** no provider is asked and nothing is washed
