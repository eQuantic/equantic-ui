## ADDED Requirements

### Requirement: Every measurer breaks a word wider than the room

A measurer a shell registers, the stand-in, and the layout of a text with runs over any of them SHALL break a word wider than
the room inside it, and SHALL give a plain text and the same text as one run as many lines. The cut SHALL fall between two
letters as a reader sees them, a letter and the marks written after it being one. A line SHALL hold at least one letter. A
room of nothing SHALL break no word, and a word measured again in the room its own width made SHALL stay whole.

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

#### Scenario: Letters of several code points

- **WHEN** a word holding a family emoji and an accented letter written as two code points is broken in a room of four letters
- **THEN** neither is split
