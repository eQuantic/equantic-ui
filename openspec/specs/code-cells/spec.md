# code-cells Specification

## Purpose
How many cells of the monospace grid a character of a line of code takes when it begins a text
element, the same in .NET and in the browser: the table the code engine keeps, and the oracle it is
held to.

## Requirements

### Requirement: A character takes the cells Unicode gives it

The code engine SHALL count a character that begins a text element by the Unicode version the SDK's
embedded bun follows, the same in .NET and in the browser: two cells for an East Asian Wide or
Fullwidth character, which takes in an emoji drawn as one by default, none for a format character
that is not drawn, and one for any other. An element of Hangul SHALL take two cells for each block it
is drawn as, which is a syllable or a letter that joins none, and SHALL be drawn in a box that wide.

#### Scenario: Characters Unicode 16 and 17 made or added wide

- **WHEN** a line holds a Yijing hexagram (U+4DC0), a Tai Xuan Jing symbol (U+1D300) and an emoji
  Unicode 16 added (U+1FADC)
- **THEN** each takes two cells, in .NET and in the browser

#### Scenario: A directional isolate, and a Hangul syllable written in conjoining jamo

- **WHEN** a line holds a left-to-right isolate (U+2066), and the syllable written as U+1100, U+1161
  and U+11A8
- **THEN** the isolate takes no cell, and the syllable takes two

#### Scenario: A Hangul vowel with no consonant before it

- **WHEN** a line holds the letter `a` and then the vowel U+1161
- **THEN** the vowel takes two cells, in .NET and in the browser, and what follows it is drawn after
  them

#### Scenario: Two Hangul consonants in a row

- **WHEN** a line holds U+1100 twice, which is one text element
- **THEN** the element takes four cells, two for each consonant, and no caret stops inside it

#### Scenario: Every character, against the embedded bun

- **WHEN** every assigned character that can begin a text element is measured in .NET, in the
  runtime's twin and by `Bun.stringWidth` of the embedded bun
- **THEN** the three agree, but for the three Indic letters the oracle counts as no cell, and for the
  Hangul vowels and finals, which take two cells on both sides where the oracle counts none
