## MODIFIED Requirements

### Requirement: A key is named by what it is, on every host

A key press SHALL reach the host under the DOM's name for its key, whatever character it types, so
that a chord written once matches on every host. On macOS a function key SHALL skip the input
method, which composes nothing with it, and a press with ⌃ SHALL be named by its letter, never by the
control character it makes.

Where Option changed the character a key types, on a Mac, an iPhone or an iPad and in a browser on one, a chord
SHALL answer to the character typed and then to the key, as the keyboard's own layout names it. A key of the digit row
SHALL be named by its digit, whatever the layout types on it, and a key that types a letter of another script by what it
types under Command, or on an iPhone or an iPad, which do not tell it, by the letter a US keyboard has there. In a Mac's
window a press with Command SHALL be named by what the key types under Command, as a menu's chord is. On the web a
punctuation key SHALL be named only where the press typed what Option types on that key of a US keyboard, because the
browser reports no other layout's punctuation. Anywhere else a press SHALL have the one name it types, since AltGr on Windows arrives as Ctrl and Alt and types ordinary characters. On the web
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

#### Scenario: A digit an AZERTY keyboard types with Shift

- **WHEN** a `Shortcut` binds ⌥⌘2 and the key is pressed with both on an AZERTY keyboard, which types `ë` there and `é`
  with no modifier
- **THEN** it answers, on the web and on Photon

#### Scenario: A letter of a Russian keyboard

- **WHEN** a `Shortcut` binds ⌃⌥C and the key that types `с` is pressed with both on a Russian keyboard
- **THEN** it answers, on the web, on a Mac and on an iPhone

#### Scenario: A key the browser numbers as another

- **WHEN** ⌥⌘ and Ü are pressed on a German keyboard, a key browsers give the number of `[`
- **THEN** the chord of `[` does not answer, on the web or on Photon

#### Scenario: AltGr on Windows

- **WHEN** AltGr and C are pressed on a Polish keyboard, which arrive as Ctrl, Alt and `ć`
- **THEN** a chord of Ctrl+Alt+C does not answer, and the field takes the letter

#### Scenario: Control on a Mac window

- **WHEN** ⌃G is pressed in a Photon window on a Mac, where the event's character is U+0007
- **THEN** the host receives `g`
