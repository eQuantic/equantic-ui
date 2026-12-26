# code-rename Specification

## Purpose
Renaming the name at the caret, on both targets and with VS Code's keys: when F2 is the editor's, the field that
opens under the name, the edits a language service answers written as one undo step, the ones in other documents
handed to the app, and what a refusal says.

## Requirements

### Requirement: F2 opens a field at the name

`CodeCommand.Rename`, F2 in both conventions, SHALL ask the providers where the name at the caret is, and open a
field under it holding the name, or over it where the view has no room below, inside the editor. When no provider
has anything to say, the word at the caret SHALL be the name. The field SHALL take the keyboard with the whole name
selected, from a menu or a palette that asked for the rename too. A composition an input method has in flight SHALL
end before the providers are asked.

#### Scenario: Opening

- **WHEN** F2 is pressed with the caret in `_amounts`
- **THEN** a field stands under it with `_amounts` selected, and the keyboard is in it

#### Scenario: From a command palette

- **WHEN** an app's palette, a modal dialog over the editor, closes as its entry runs `CodeCommand.Rename`
- **THEN** the field stands at the name with the keyboard, though the dialog gave it back to the code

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

Accepting SHALL ask for the edits of the new name, the provider that said where the name is first, and write those
of the editor's document as one undo step, the caret staying on the name. A name that did not change, or that is blank, SHALL close the field and ask nothing.
The app SHALL be told of the change as it is of a key's.

#### Scenario: One undo

- **WHEN** a name used in five places is renamed and ⌘Z is pressed once
- **THEN** the five places have the old name again

#### Scenario: The same name

- **WHEN** Enter is pressed with the name as it was
- **THEN** the field closes and no provider is asked for edits

### Requirement: The edits of other documents are the app's

The edits a rename answers for other documents SHALL be handed to the app together, in one call, after the
editor's own are written and the app was told of them. The editor SHALL open and change no other document.

#### Scenario: A name used in two files

- **WHEN** a provider answers edits in the editor's document and in `Payment.cs`
- **THEN** the editor's are written and `OnEditRequested` receives those of `Payment.cs`

### Requirement: A refusal says why and writes nothing

A provider that refuses, before the field opens or after Enter, SHALL have its reason shown at the caret, and
nothing SHALL be written. The next provider SHALL be asked first when there is one. The reason SHALL stand until
a key is pressed, the caret moves, the text changes or the keyboard leaves. An answer whose edits overlap or
fall outside the document SHALL write nothing and be reported through `Failed`.

#### Scenario: A keyword

- **WHEN** F2 is pressed on `public` and the provider answers that it cannot be renamed
- **THEN** its reason stands in a card at the caret, and no field opens

#### Scenario: Two edits over one place

- **WHEN** a provider answers two edits that overlap
- **THEN** the text is as it was, and `Failed` is raised

### Requirement: A rename ends when the code moves under it

The text changing or the caret leaving the name SHALL end a rename, while it is asked for and while its field shows,
and an answer that comes after SHALL be dropped. The code taking the keyboard back from the field, by a press on the name
itself too, SHALL close it, whoever had the keyboard when the rename was asked for. The keyboard going anywhere else SHALL
leave it open, and a rename that ends there SHALL take the keyboard from nobody: the code gets it back only from the field.

#### Scenario: An edit while the provider works

- **WHEN** Enter was pressed and the app changes the text before the provider answers
- **THEN** the answer is dropped and nothing of it is written

#### Scenario: Another window

- **WHEN** the person goes to another window with the field open and comes back
- **THEN** the field is still there with what was typed

#### Scenario: The find bar beside it

- **WHEN** the person goes from the field to the find bar, and its Enter takes the caret to a match elsewhere
- **THEN** the field closes and the keyboard stays in the find bar
