## MODIFIED Requirements

### Requirement: A parameter is found in its signature's label

A parameter whose provider says where it stands in its signature's label SHALL be marked there. The label of any other SHALL be
found in its signature's label in order, each after the one before it and after the label's first opening parenthesis, and only as
a whole word; the found span SHALL be the one marked when the parameter is active. A label not found SHALL mark nothing.

#### Scenario: Two parameters that begin alike

- **WHEN** a signature `f(int x, int xy)` has the parameters `int x` and `int xy`, and the second is active
- **THEN** the marked span is `int xy`, at columns 9 to 15

#### Scenario: A parameter named like its function

- **WHEN** a signature `x(int x)` has the parameter `x`
- **THEN** the marked span is the parameter's `x`, at column 6, not the function's name

#### Scenario: A method that returns a tuple

- **WHEN** a signature `(int A, int B) Size(int B)` has the parameter `int B`, whose provider says it stands at column 20
- **THEN** the marked span is the one at column 20, and not the tuple's element

### Requirement: A trigger character opens the panel

Typing a character that a signature provider declares in `SignatureTriggerCharacters` (`(` by default) SHALL ask
every provider, with the trigger `Character` and that character, as VS Code's `provideSignatureHelp` asks
every provider it holds, and SHALL show the first answer, in the order of `Providers`, that holds a
signature. ⌘⇧Space (Ctrl+Shift+Space) SHALL ask every
provider at the caret, with the trigger `Invoked`. An editor with no signature provider SHALL claim none
of these keys and ask nothing.

#### Scenario: An opening parenthesis

- **WHEN** a provider explains `Column(float gap, MainAlign main)` and `Column(` is typed
- **THEN** the provider was asked once, with the trigger `Character` and `(`, and the panel shows
  `Column(float gap, MainAlign main)` with `float gap` active

#### Scenario: No provider

- **WHEN** an editor with no signature provider is typed `Column(` into, and ⌘⇧Space is pressed
- **THEN** no panel opens and the key is the host's

### Requirement: The panel follows the arguments

While the panel shows, every edit and every move of the caret SHALL ask the providers again, with the
trigger `ContentChange` as a retrigger carrying what shows, after `Delay` (120 ms) without a newer one,
and a provider's `SignatureRetriggerCharacters` (`,` by default) SHALL ask at once with the trigger
`Character`. At most one request SHALL be out: a newer one cancels it, and an answer that arrives after a
newer request SHALL be dropped. The panel SHALL show the newest answer's active signature and parameter.

#### Scenario: Walking Column's arguments

- **WHEN** a provider answers the argument the caret is on, and `Column(` then `1, ` then `gap: ` are typed
- **THEN** the active parameter is `float gap`, then `MainAlign main`, then `float gap`

#### Scenario: A burst of keystrokes

- **WHEN** the panel shows and three characters are typed, each within the delay of the one before
- **THEN** one request is made after them, about the text they left

## ADDED Requirements

### Requirement: One class answers every question about a language

A class SHALL be able to answer every provider contract of the editor at once, on every target, with each contract's members its own.
No two of them SHALL declare a member of the same name.

#### Scenario: Completion and signatures from one class

- **WHEN** a class answers completion and signature help, says that `.` opens its list, and says nothing of the characters of its signatures
- **THEN** `.` opens its list, `(` opens its signatures, and a page that holds it builds
