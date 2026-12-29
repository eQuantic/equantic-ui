## ADDED Requirements

### Requirement: Every measurer breaks a word wider than the room

A measurer a shell registers, the stand-in, and the layout of a text with runs over any of them SHALL break a word wider than
the room inside it. A word the platform's line breaker finds no place in, a run of letters with no hyphen, slash or emoji in
it, SHALL take as many lines in a plain text as in the same text as one run. The cut SHALL fall between two letters as a
reader sees them, a letter and the marks written after it being one, and a line SHALL hold at least one letter and every
letter that fits. A word that opens a text after spaces wider than leave it room SHALL start on the line under them, and on
the last line allowed SHALL be cut after them. In the layout of a text with runs and in the stand-in, a room of nothing SHALL
break no word, and a word measured again in the room its own width made SHALL stay whole. What breaking a word asks of a
measurer SHALL follow the word's length, since a text is laid out in every frame.

#### Scenario: A plain text and a rich one

- **WHEN** "Datenschutzerklärungsformularübersicht" is laid out in the body style in rooms of 160, 100 and 60, as a plain text
  and as one run, by every measurer the machine hosts
- **THEN** both take the same number of lines, more than one, and no line is wider than the room

#### Scenario: A word broken after others

- **WHEN** "see alphabetical of" is laid out in a room of five letters, with "alphabetical" as a run of its own
- **THEN** the lines are "see ", "alpha", "betic" and "al of"

#### Scenario: The last line allowed

- **WHEN** "alphabetical" is laid out in the same room in at most two lines
- **THEN** the lines are "alpha" and "beti…", and the second reports that it was cut

#### Scenario: After the spaces a text opens with

- **WHEN** "  alphabetical" is laid out in a room of five letters, in as many lines as it takes and in one
- **THEN** the lines are "  ", "alpha", "betic" and "al", and the one line is "  al…"

#### Scenario: A token of two thousand letters

- **WHEN** a word of 200 letters and one of 2,000, of letters of three widths, are laid out in a room of 120
- **THEN** each line holds as many letters as fit, and the measurer is asked for fewer than twelve times the word's letters

#### Scenario: Letters of several code points

- **WHEN** a word holding a family emoji and an accented letter written as two code points is broken in a room of four letters
- **THEN** neither is split
