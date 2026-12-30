# code-server Specification

## Purpose
A page's code editor asks the app's server what the browser cannot know: the lists, the notes and the places of code a provider on
the server has. The app names what it serves, says who may ask, and writes no endpoint.

## Requirements

### Requirement: An app serves a provider of its own by name

`UseCodeServer(code => code.Serve(name, open, rule))` SHALL serve what `open` answers, asked through each of the engine's contracts
it has. `open` SHALL be called once for each editor that asks, and what it answered SHALL be disposed, when it is disposable, once
the editor is let go of. An app that does not call `UseCodeServer` SHALL map no endpoint.

#### Scenario: C# in a page
- **WHEN** an app serves `project.Fork().File("Program.cs")` as `pad`, and a page's editor opened on `pad` has a dot typed after a
  value of the project's own type
- **THEN** the list has the members of that type

#### Scenario: A provider with one contract
- **WHEN** the object served completes and does not explain, and the pointer rests on a name
- **THEN** no note opens, nothing is asked, and it is no failure

#### Scenario: The first character typed
- **WHEN** a page has opened a name whose provider opens its list on a dot, and the first character typed is a dot
- **THEN** the list opens

#### Scenario: Two files of one project
- **WHEN** an app serves `project.File(editor.Path)` of a project it keeps for the person, and two editors of a page are opened on
  two paths
- **THEN** each is answered with what the other was last asked with

#### Scenario: A name nobody serves
- **WHEN** a page opens a name the app does not serve
- **THEN** the editor completes from its words as it does with no provider, and the failure is reported once

### Requirement: Who may ask is stated

A name served SHALL say `AllowAnonymous()` or `RequireAuthorization(…)`, and one that says neither, or both, SHALL stop the app from
starting. The rule SHALL be decided at each question. A question from another site SHALL be refused as a server action's is. A page
refused SHALL ask nothing more until it is loaded again.

#### Scenario: Signed out while typing
- **WHEN** a person signs out in another tab and types on in an editor whose name requires a user
- **THEN** the next question is refused, and the keys after it ask nothing

#### Scenario: Another person's editor
- **WHEN** a question names the editor another user opened
- **THEN** the server answers as for an editor it does not know, and says nothing of its text

### Requirement: An edit sends what changed

A question SHALL carry the lines that differ from the last text the server is known to hold, and not the file. A server that does not
hold that text SHALL say which it holds, and the page SHALL ask again with the difference from it, or with the whole text when there
is none, and the person SHALL see no failure.

#### Scenario: A letter typed in a long file
- **WHEN** a letter is typed in a file of 1,600 lines the server already has
- **THEN** the question is under 1 KB

#### Scenario: The server started again
- **WHEN** the server is started again between two keys
- **THEN** the second key's question is answered, after the text was sent once more

#### Scenario: Two instances
- **WHEN** the questions of one editor reach two instances in turn
- **THEN** each is answered from the text as it stands

#### Scenario: Each instance lost what the other was told from
- **WHEN** a text is lost, told from what the first instance has, and lost by the second
- **THEN** it is told whole, and the question is answered

### Requirement: The next key ends the question before it

A question the editor cancels SHALL be cancelled on the server, and the token the provider was handed SHALL say so.

#### Scenario: Typing on
- **WHEN** a key is typed while the provider is still answering the one before
- **THEN** the provider's token is cancelled, and nothing of its answer reaches the editor

### Requirement: A list is cut where it is made

A list SHALL be matched against the word by the engine's own match before it crosses, and at most `MaxItems` entries SHALL cross. A
list that was cut SHALL be incomplete, and one that was not SHALL be what the provider said it is. An entry resolved SHALL be the one
the provider listed, with every stop of what it writes, and one whose list the server no longer has SHALL resolve to itself, unless
what it writes is only known once it is resolved: then resolving it SHALL fail, and nothing is written.

#### Scenario: The first letter of a word
- **WHEN** one letter matches more entries than `MaxItems`
- **THEN** the best of them cross, the answer is under 25 KB before compression, and the next letter asks again

#### Scenario: The rest of a word
- **WHEN** every entry that matches fits
- **THEN** the letters after it ask nothing

#### Scenario: An entry's documentation
- **WHEN** an entry of a list that was cut is selected
- **THEN** its documentation is the one the provider gives for that entry

#### Scenario: An entry asked of another instance
- **WHEN** an entry is selected and the question reaches an instance that answered other lists of that editor
- **THEN** nothing of another entry is shown or written

#### Scenario: An override
- **WHEN** a member to override is accepted
- **THEN** the method is written whole, with the caret at the place the provider gives

### Requirement: What an editor may cost is bounded

`Eq:CodeServer` SHALL bound the editors kept, how long one rests before it is let go of, the length of a text, the entries of a list,
the time of a question and the questions answered at once, each with a default, and a value the server cannot run with SHALL stop
the app from starting. A question SHALL count among the ones answered at once until it is answered, and no longer.

#### Scenario: A browser that reads slowly
- **WHEN** an answer is written to a connection nobody reads
- **THEN** the questions of other editors are answered meanwhile

#### Scenario: One editor more
- **WHEN** an editor asks and `MaxEditors` are kept
- **THEN** the one that rested longest is let go of, and it is answered at its next key as after a restart

#### Scenario: A text past the limit
- **WHEN** a text is longer than `MaxDocumentLength`
- **THEN** the question is refused, nothing of it is kept, and the page asks nothing more until its text is shorter
