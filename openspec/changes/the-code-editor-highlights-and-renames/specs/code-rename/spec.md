## ADDED Requirements

### Requirement: F2 opens a field over the name

`CodeCommand.Rename`, F2 in both conventions, SHALL ask the providers where the name at the caret is, and open a
field over it holding the name. A provider with nothing to say SHALL leave it to the word at the caret. The field
SHALL take the keyboard with the name selected, or with the part of it the person had selected.

#### Scenario: Opening

- **WHEN** F2 is pressed with the caret in `_amounts`
- **THEN** a field stands over it with `_amounts` selected, and the keyboard is in it

#### Scenario: The code is left alone

- **WHEN** Escape is pressed in the field
- **THEN** it closes, the text and the caret are as they were, and the keyboard is back in the code

### Requirement: When F2 is not the editor's

The editor SHALL claim F2 only when it can be edited, a provider was given and its host draws the field. Otherwise
the key SHALL go on to the app.

#### Scenario: A read-only editor

- **WHEN** F2 is pressed in a read-only editor with a provider
- **THEN** no field opens and the key is not claimed

#### Scenario: A host with no field

- **WHEN** F2 is pressed in a `CodeDiff`
- **THEN** the key is not claimed

### Requirement: Enter writes what the provider answers, as one undo step

Accepting SHALL ask for the edits of the new name and write those of the editor's document as one undo step, the
caret staying on the name. A name that did not change, or that is blank, SHALL close the field and ask nothing.
The app SHALL be told of the change as it is of a key's.

#### Scenario: One undo

- **WHEN** a name used in five places is renamed and ⌘Z is pressed once
- **THEN** the five places have the old name again

#### Scenario: The same name

- **WHEN** Enter is pressed with the name as it was
- **THEN** the field closes and no provider is asked for edits

### Requirement: The edits of other documents are the app's

The edits a rename answers for other documents SHALL be handed to the app together, in one call, after the
editor's own are written. The editor SHALL open and change no other document.

#### Scenario: A name used in two files

- **WHEN** a provider answers edits in the editor's document and in `Payment.cs`
- **THEN** the editor's are written and `OnEditRequested` receives those of `Payment.cs`

### Requirement: A refusal says why and writes nothing

A provider that refuses, before the field opens or after Enter, SHALL have its reason shown at the caret, and
nothing SHALL be written. The next provider SHALL be asked first when there is one. An answer whose edits overlap or
fall outside the document SHALL write nothing and be reported through `Failed`.

#### Scenario: A keyword

- **WHEN** F2 is pressed on `public` and the provider answers that it cannot be renamed
- **THEN** its reason stands in a card at the caret, and no field opens

#### Scenario: Two edits over one place

- **WHEN** a provider answers two edits that overlap
- **THEN** the text is as it was, and `Failed` is raised

### Requirement: A rename ends when the code moves under it

The caret moving, the text changing or the keyboard leaving the field SHALL end a rename, while it is asked for and
while its field shows, and an answer that comes after SHALL be dropped.

#### Scenario: An edit while the provider works

- **WHEN** Enter was pressed and the app changes the text before the provider answers
- **THEN** the answer is dropped and nothing of it is written
