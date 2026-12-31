## MODIFIED Requirements

### Requirement: Keys run commands

Every key an editor claims SHALL run a `CodeCommand`. `CodeEditorController.Execute` SHALL run a command
with no key, as a menu or a palette does, and answer whether it did anything; `CanExecute` SHALL answer
whether it would, so a command it answers true for does something when it runs.

#### Scenario: A command run from code

- **WHEN** an app runs `Execute(CodeCommand.SelectAll)` on an editor holding three lines
- **THEN** the whole document is selected, and `Execute` answers true

#### Scenario: A command with nothing to do

- **WHEN** an app runs `Execute(CodeCommand.CompletionNext)` while no completion list shows
- **THEN** nothing changes, and `Execute` answers false

#### Scenario: A list of one entry

- **WHEN** a completion list shows one entry
- **THEN** `CanExecute` answers false for walking it (`CompletionNext`, `CompletionPrevious` and the page
  commands) and true for accepting it and hiding it

#### Scenario: A language with no line comment

- **WHEN** an editor holds JSON, which has no comment of either kind
- **THEN** `CanExecute(CodeCommand.ToggleLineComment)` answers false, and ⌘/ is not claimed

#### Scenario: A language with a block comment alone

- **WHEN** three lines of a style sheet are selected and `CodeCommand.ToggleLineComment` runs
- **THEN** one `/* … */` goes around them, from the first character of the first that is no space to the end of the last
- **AND** it runs again and takes the marks off, and the same text stays selected both times

#### Scenario: Two comments with a rule between them

- **WHEN** the lines selected start with `/* a */`, end with `/* b */` and hold a rule between the two
- **THEN** they are not one comment, and one goes around them all
- **AND** it runs again and takes that one off, and leaves the two that were there

#### Scenario: A deletion with nothing to take

- **WHEN** the caret stands at the start of the document with nothing selected
- **THEN** `CanExecute` answers false for `DeleteLeft`, `DeleteWordLeft` and `DeleteToLineStart`, and true
  for `DeleteRight`
