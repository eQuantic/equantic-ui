## MODIFIED Requirements

### Requirement: The defaults name their chords exactly

The default bindings SHALL be one table for each keyboard convention, `CodeKeymap.Defaults`. A key SHALL
match a binding only with exactly the binding's modifiers, a single letter in either case, and a chord no
binding names SHALL NOT be claimed by the editor.

Where Option changed the character a key types, the editor SHALL ask the bindings for the character typed and then for the
key (`keyboard-shortcuts`), for a chord on its own and for the second half of a chord of two keys.

#### Scenario: A word to the left on a Mac

- **WHEN** ⌥← is pressed in an editor using the Apple convention
- **THEN** the caret steps to the start of the word on its left

#### Scenario: A combination no convention names

- **WHEN** ⌃⌥⇧← is pressed in an editor using the Apple convention
- **THEN** the editor does not claim the key, and the caret does not move

#### Scenario: Two keys whose second types another character

- **WHEN** an app binds ⌘K ⌥⌘C to a command, and ⌘K and then ⌥⌘C are pressed on a US keyboard, which types `ç`
- **THEN** the command runs
