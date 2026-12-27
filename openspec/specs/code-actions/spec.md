# code-actions Specification

## Purpose
What a language service offers to do at the caret, on both targets and with VS Code's keys: when it is asked and
dropped, the bulb that says there is something, how the actions are joined and listed, why one cannot run where it
is asked, and how one is written as a single undo step.

## Requirements

### Requirement: The providers are asked once the caret rests

An editor whose host draws them SHALL ask every `ICodeActionProvider` what it offers for the selection, the caret
when it is empty, 250 ms after the caret moved, the text changed or the problems changed, with the problems that
stand there. A read-only editor, one with no provider and one whose host draws no list SHALL ask nothing. An answer
to a text or a selection that is no longer the editor's SHALL be dropped, and its request cancelled. When the app hands
other providers over, what the ones before offered SHALL be dropped and the new ones asked.

#### Scenario: On a problem

- **WHEN** the caret rests on a problem for 250 ms
- **THEN** each provider is asked once, with that problem, and as asked by the editor

#### Scenario: Typing

- **WHEN** three characters are typed within 250 ms
- **THEN** the providers are asked once, about the text with the three

#### Scenario: Other providers

- **WHEN** a bulb stands and the app hands over no provider
- **THEN** the bulb goes, with the caret where it was

#### Scenario: A diff's side

- **WHEN** the caret rests in a side of a `CodeDiff`
- **THEN** no provider is asked

### Requirement: The answers are joined, the fixes first

The actions of every provider SHALL be listed together: those that fix a problem first, then the preferred ones, then
by kind, then in the order they were answered, the providers in the order the app gave them. A provider that fails
SHALL count as offering nothing and be reported through `Failed`.

#### Scenario: Two services

- **WHEN** one provider answers "Extract method" and the next one "Add using", a fix
- **THEN** "Add using" is listed before "Extract method"

#### Scenario: One fails

- **WHEN** the first provider throws and the second offers one action
- **THEN** that action is offered, and `Failed` is raised once

### Requirement: A bulb says there is something to do

While something that can run is offered at the caret, a light bulb SHALL stand by its line, named for a screen
reader, and a press on it SHALL list what is offered. It SHALL never stand over code: in the line's indent when that
has room, else at the same place on a line beside it where nothing is written, else past the line's end, and nowhere
when none of these is in view. It SHALL leave when the caret goes to another line, when the text changes and when
the keyboard leaves the editor.

#### Scenario: An indented line

- **WHEN** something is offered on a line indented by eight columns
- **THEN** the bulb stands in the indent, before the first character

#### Scenario: Only what cannot run

- **WHEN** every action offered has a reason it cannot run
- **THEN** no bulb stands

#### Scenario: Along the line

- **WHEN** the caret steps along a line whose bulb stands
- **THEN** the bulb stays until the new answer says there is nothing

### Requirement: ⌘. lists the actions

`CodeCommand.ShowActions`, ⌘. on an Apple keyboard and Ctrl+. elsewhere, SHALL ask the providers again, as asked by
the person, and list what they answer at the caret, one action alone too. While the list shows, the arrows
SHALL move over the actions that can run, Enter SHALL run one, Escape and a press outside SHALL close it, and the
keyboard SHALL stay in the code, after a press on one that cannot run too. A key that is not the list's, an edit and a
caret that moves SHALL close it, or drop the question when the list has not come yet, so a list never opens over what
the person went on to. The answer to a question the editor asked by itself SHALL NOT close an open list, and once the
list closes what can be done SHALL be asked again. The key SHALL be claimed only when the editor can be edited, a
provider was given and its host draws the list.

#### Scenario: From the keyboard

- **WHEN** ⌘. is pressed on a problem with two fixes, then ArrowDown, then Enter
- **THEN** the second fix is written, and typing goes on in the code

#### Scenario: Nothing to offer

- **WHEN** ⌘. is pressed where no provider offers anything
- **THEN** a card at the caret says so, and it goes with the next key

#### Scenario: Why one cannot run

- **WHEN** the list has an action whose provider says it needs a selection
- **THEN** it is dimmed with that reason beside it, the arrows skip it, and a screen reader still hears both
- **AND** a press on it runs nothing, and the list stays open with the keyboard in the code

#### Scenario: A slow answer

- **WHEN** ⌘. is pressed, the completion is opened before the provider answers, and then it answers
- **THEN** the completion stays open and has the keys, and no list of actions opens

#### Scenario: Problems that change under the list

- **WHEN** the list shows, a compiler reports other problems, and Escape closes the list
- **THEN** the providers are asked about those, with no key pressed

#### Scenario: A completion the app opens

- **WHEN** the list shows, and the app opens the completion from a button of its own
- **THEN** the list closes, and the arrows and Enter are the completion's

### Requirement: An action is one undo step

Choosing an action SHALL write its edits of the editor's document as one undo step, hand those of other documents to
the app through `OnEditRequested` in one call, and then run what the app gave it to run. An action with neither SHALL
be completed by its provider first, and dropped if the text changed meanwhile. Edits that overlap or fall outside the
document SHALL write nothing and run nothing, in any document, and be reported through `Failed`. After an action that
wrote nothing in the editor's document, what can be done at the caret SHALL be asked again, with no key pressed.

#### Scenario: One undo

- **WHEN** a fix that writes in three places is chosen and ⌘Z is pressed once
- **THEN** the text is as it was before it

#### Scenario: Edits that come later

- **WHEN** an action answered with no edits is chosen
- **THEN** its provider is asked to complete it, and the edits it answers are written

#### Scenario: Two files

- **WHEN** an action edits the editor's document and `Payment.cs`, and carries something to run
- **THEN** the editor's edits are written, `OnEditRequested` receives those of `Payment.cs`, and then it runs

#### Scenario: Nothing written here

- **WHEN** an action that only runs something of the app's is chosen, and the caret stays where it is
- **THEN** the bulb is there again once the providers have answered
