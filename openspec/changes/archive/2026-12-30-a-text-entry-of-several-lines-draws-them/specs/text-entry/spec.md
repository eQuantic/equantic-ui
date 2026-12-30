## ADDED Requirements

### Requirement: An entry of several lines draws its text on them

A `TextEntry` whose `lines` is more than one SHALL draw its text wrapped to its width, with its line breaks, on the web and on
Photon, and a text that ends in a break SHALL have an empty line after it. Its height SHALL be its `lines`, whatever it holds.
What goes past it SHALL scroll inside it and be drawn nowhere else, and SHALL scroll by the least that shows the caret's line
when the caret or the text moves, and not otherwise. On Photon an entry that hides what is typed SHALL draw one line.

#### Scenario: A text with a break

- **WHEN** a field of four lines holds "One", an empty line and a text longer than its width
- **THEN** the text's lines are drawn one under the other, the third and the fourth holding the long one

#### Scenario: Typing past the lines

- **WHEN** six lines are typed in a field of four
- **THEN** the last four are drawn, the caret on the last one

#### Scenario: Reading away from the caret

- **WHEN** a person scrolls the field away from the caret with the wheel, and nothing is typed
- **THEN** the field stays where it was scrolled, and the next letter typed brings the caret's line back

#### Scenario: A screen reader

- **WHEN** a field holds "One", an empty line and "two"
- **THEN** assistive technology is told the value with its two breaks

### Requirement: Enter writes a line where there are several, and the chord submits

In an entry of several lines Enter SHALL write a line break in place of the selection and SHALL NOT call `onSubmit`. Enter with
Ctrl, or ⌘ on a Mac, SHALL call `onSubmit` where there is one, and SHALL change nothing in the text either way. A paste, a phone's
own included, SHALL keep its line breaks, each as one line feed. In an entry of one line Enter SHALL call `onSubmit`, and a paste SHALL be one line. The same keys on the same entry
SHALL leave the same value on the web and on Photon.

#### Scenario: A message with an onSubmit

- **WHEN** "One", Enter and "two" are typed in a field of several lines with an `onSubmit`, and then Ctrl+Enter
- **THEN** it holds "One\ntwo", and `onSubmit` was called once, on the web and on Photon

#### Scenario: A paste of three lines

- **WHEN** a text of three lines that ends each with a carriage return and a line feed is pasted in a field of several lines on
  Photon
- **THEN** the field holds three lines, each ended by one line feed

### Requirement: The caret moves by the lines of its entry

In an entry of several lines the up and the down arrow SHALL move the caret to the line above or below, at the column the walk
began in, whatever the length of the lines between. Home and End SHALL go to the ends of the line the caret is on, whether a
break or the width ends it. With Shift each SHALL extend the selection. On Photon the up arrow on the first line SHALL lead to
the start of the text and the down arrow on the last to its end, and Home and End with Ctrl, or ⌘ on a Mac, to the ends of the
text. End on a line the width ended SHALL leave the caret drawn on that line.

#### Scenario: A short line between two long ones

- **WHEN** the caret stands after the third letter of the third line, the second line has one letter, and the up arrow is pressed
  twice
- **THEN** the caret stands after the third letter of the first line

#### Scenario: The end of a wrapped line

- **WHEN** End is pressed on Photon on a line that the width ended
- **THEN** the caret is drawn at the end of that line, and a second End leaves it there

### Requirement: A press in an entry of several lines finds its line

A press in an entry of several lines SHALL put the caret on the line under it, at the boundary between two characters nearest to
it, wherever the entry is scrolled. Under the last line it SHALL be on the last line. A drag of a mouse or a pen SHALL select
from the press to where it goes, over the lines between.

#### Scenario: A press on a scrolled field

- **WHEN** a field of four lines is scrolled down by two, and its second visible line is pressed past its end
- **THEN** the caret stands at the end of the text's fourth line, and the field does not scroll

### Requirement: The marks of an entry stand on the lines they cover

On Photon the selection and the underline of a composition SHALL be drawn on each line they cover, a selected line break as a
short mark after the end of its line, and the caret SHALL be drawn on its own line. The rectangle an input method reads for the
caret SHALL be that line's, where the entry is scrolled.

#### Scenario: A selection over an empty line

- **WHEN** the selection goes from the first line, over an empty one, into the third
- **THEN** each of the three has a band, and the empty line's is not empty

#### Scenario: A composition that wraps

- **WHEN** a composition is too long for what is left of its line
- **THEN** it is drawn on two lines, underlined on both, and the candidates open at the second

## MODIFIED Requirements

### Requirement: A described field takes its lines

`TextInput` and `FormInput` SHALL take `lines`, 1 by default, and hand it to their entry. With more than one, the field's box
SHALL be as tall as a field of one line of the same size and the lines after its first, whatever it holds and whether or not it
has the focus, and what goes past its lines SHALL scroll. Its first line SHALL stand at the height a field of one line has its
text, and `leading`, `prefix`, `suffix` and `trailing` SHALL each be centred on it. A field of one line SHALL be written as it
was before it could take several.

#### Scenario: A message of four lines

- **WHEN** `TextInput(message, SetMessage, "Message", lines: 4)` is drawn beside a field of one line of the same size
- **THEN** its box is three lines of its text taller, on the web and on Photon

#### Scenario: What stands beside the text

- **WHEN** a field of four lines has a leading glyph, a prefix and a trailing button
- **THEN** the middle of each is the middle of the first line, which is where the middle of a field of one line is

#### Scenario: Typing past its lines

- **WHEN** nine lines are typed, with Enter between them, in a field of four, in a browser and on Photon
- **THEN** it holds the nine, its box has not moved nor grown, and its last line is in view
