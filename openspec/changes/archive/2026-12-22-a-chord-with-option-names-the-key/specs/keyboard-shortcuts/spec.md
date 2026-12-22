## MODIFIED Requirements

### Requirement: A key is named by what it is, on every host

A key press SHALL reach the host under the DOM's name for its key, whatever character it types, so
that a chord written once matches on every host. On macOS a function key SHALL skip the input
method, which composes nothing with it, and a press with ⌃ SHALL be named by its letter, never by the
control character it makes.

Where Option changed the character a key types, on a Mac, an iPhone or an iPad and in a browser on one, a chord
SHALL answer to the character typed and then to the key, as the keyboard's own layout names it. Anywhere else a press
SHALL have the one name it types, since AltGr on Windows arrives as Ctrl and Alt and types ordinary characters. On the web
Option alone SHALL NOT reach a chord by the key while a field takes the text, where the press is the character it types.

#### Scenario: F7 on a Mac

- **WHEN** the macOS shell receives the key code of F7, which types U+F70A
- **THEN** the host receives `F7`

#### Scenario: Option and a letter

- **WHEN** a `Shortcut` binds ⌥⌘C and C is pressed with both on a US keyboard, which types `ç`
- **THEN** it answers, on the web and on Photon

#### Scenario: A layout whose letters move

- **WHEN** ⌥⌘A is pressed on an AZERTY keyboard, whose A stands where a US keyboard has Q
- **THEN** the chord of A answers, and the chord of Q does not

#### Scenario: A character a layout reaches with Option

- **WHEN** a `Shortcut` binds ⌥⌘[ and 5 is pressed with both on a German keyboard, which types `[`
- **THEN** the chord of the bracket answers, and a chord of ⌥⌘5 does not

#### Scenario: AltGr on Windows

- **WHEN** AltGr and C are pressed on a Polish keyboard, which arrive as Ctrl, Alt and `ć`
- **THEN** a chord of Ctrl+Alt+C does not answer, and the field takes the letter

#### Scenario: Control on a Mac window

- **WHEN** ⌃G is pressed in a Photon window on a Mac, where the event's character is U+0007
- **THEN** the host receives `g`
