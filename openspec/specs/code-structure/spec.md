# code-structure Specification

## Purpose
What is inside what in a document, drawn from its text and its language's rules on both targets: the indentation
guides and the one of the caret's block, the colour of each pair of brackets by its depth and of one that closes
nothing, and which brackets are text and have neither.

## Requirements

### Requirement: A guide stands at every step of the indentation

`CodeEditor` SHALL draw a guide one dp wide at the start of each step of `CodeLanguageRules.IndentWidth` columns that a
line's indentation reaches into, the first at column 0, a tab counting to its next stop. A line with no code SHALL have
the guides both nearest lines with code have when those are as deep as each other, and otherwise one more than the whole
steps of the shallower, so that a block's guide reaches the line that closes it. In a language whose
`BlocksEndByIndentation` is true, an empty line before shallower code SHALL have that code's guides. One before the first
code or after the last SHALL have none. A guide SHALL stand on a whole dp, over the caret line's wash and under the
selection and the text, and a folded line SHALL leave no gap in it. A line SHALL draw at most 32.
`ShowIndentGuides = false` SHALL draw none, and a `CodeBlock` SHALL draw none until told to, and then all of them, whether
it stands by itself or in an editor.

#### Scenario: A block in a block

- **WHEN** a class holds a method whose body has an empty line in it
- **THEN** a guide at column 0 goes down from the line after the class's `{` to the one before its `}`, and one at column
  4 down the method's body, the empty line included

#### Scenario: An empty line after a block that nothing closes

- **WHEN** a Python function's body ends, an empty line follows, and then another function at the first one's depth
- **THEN** the empty line has the guides of the second function's line, and not the body's

#### Scenario: Turned off

- **WHEN** `ShowIndentGuides` is false
- **THEN** no guide is drawn

### Requirement: The guide of the caret's block is stronger

The guide of the block the caret's line is in SHALL be drawn in the theme's `TextMuted`, and every other in its
`BorderStrong`. That block SHALL be the one that opens under the line when the next line is deeper, the one the line
closes when it starts with one of the language's `OutdentOn` and the line before is deeper, and its own innermost one
otherwise. In no block, no guide SHALL be stronger. It SHALL hold with the caret out of view, on either side, and a step
of scrolling SHALL NOT read again the lines between the view and the caret.

#### Scenario: On the braces and between them

- **WHEN** the caret is on the `{` of a method, in its body, or on its `}`
- **THEN** the guide of the method's body is the stronger one

#### Scenario: Scrolled away

- **WHEN** the caret is on the brace that opens a long block and the view is scrolled into its middle
- **THEN** the guide of that block is the stronger one

#### Scenario: One step more

- **WHEN** a view thousands of lines from the caret, in the same block, scrolls by three lines
- **THEN** what the step allocates does not grow with the lines between the two

### Requirement: Each pair of brackets has the colour of its depth

`CodeEditor` SHALL draw both brackets of a pair in `BracketFirst`, `BracketSecond` or `BracketThird`, by how many pairs
are around it, the first again after the third, counted from the start of the document. A closing bracket SHALL pair with
the last of its own kind that is open, and what was opened inside that pair and not closed SHALL be dropped. One with
none open SHALL be drawn in `BracketUnpaired`. A bracket in what the grammar calls a string or a comment, in a
quoted key, in a regular expression, in what a directive says (the title of a C# `#region`, the message of a C `#error`),
in the markup around code, or in the strings and characters an attribute is given, SHALL have none of these colours and
SHALL count for no depth. A line whose colours an edit leaves as they were SHALL NOT be drawn again. The pairs SHALL be the language's
`ColoredBrackets`, or its `Brackets` when it says none of its own, and markup and plain text SHALL have none. The colours
SHALL follow every edit. The four SHALL differ from each other and from the punctuation's, and read at 4.5:1 or more on
the code's surface, in every theme the SDK ships, in both modes and at both contrasts. `ColorBrackets = false` SHALL leave
brackets in the grammar's colours, and so SHALL a `CodeBlock` until told otherwise.

#### Scenario: Four deep

- **WHEN** the line is `f(a[b(c{d(e)})])`
- **THEN** its brackets are first, second, third, first and second, and each closing one is as its opening one

#### Scenario: One that closes nothing

- **WHEN** the line is `f(a))`
- **THEN** the last bracket is `BracketUnpaired`

#### Scenario: One in a string

- **WHEN** the line is `f("(", a)`
- **THEN** the bracket in the string keeps the string's colour, and the last one closes the first

#### Scenario: One in a character, a key or a regular expression

- **WHEN** a C# line is `[InlineData(')')]`, a JSON one `{ "1) a": 1 }` and a TypeScript one `a.replace(/\)/g, "")`
- **THEN** the bracket in the text has no colour of a pair's, and none on the line is `BracketUnpaired`

#### Scenario: Two divisions, and a region's title

- **WHEN** a TypeScript line is `f(total! / (a / b))` and a C# one `#region 1) Setup`
- **THEN** every bracket of the first has the colour of its depth, and the one of the second has no colour of a pair's

#### Scenario: A page around code

- **WHEN** a PHP file starts with `<p>a) first :-(</p>` and goes on with `<?php f(1);`
- **THEN** the page's two brackets have no colour of a pair's, and those of the call are `BracketFirst`

#### Scenario: A key in a line of calls

- **WHEN** a letter is typed in a line, and every line in view has brackets
- **THEN** that line is drawn again, and no other

#### Scenario: An edit above

- **WHEN** a `(` is typed at the end of a line over a block
- **THEN** the block's brackets take the next colour
