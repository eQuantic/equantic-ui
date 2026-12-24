## Prior art

- **Flutter**, **Blazor** and **.NET MAUI** have no code editor. Their fields edit plain text, and none draws anything by
  its structure. What they give is the shape around it: a look is the theme's, and a value an app sets turns it off.
- **VS Code** is the model, as in every slice of the editor. A line has a guide for each step its indentation reaches
  into, the first at column 0. An empty line takes the guides of the block around it, by the nearest lines with code on
  either side, and in a language that folds by its indentation it takes the ones of what follows. The guide of the
  caret's block is stronger, and on a line that opens or closes a block that block is the one. A bracket's colour is the
  depth of its pair over a palette of three, and one that closes nothing is red. Only the ideas are here.
- What differs: VS Code also joins the two brackets of a pair with a guide of its own, off by default there, and it is
  left out here. Its colours are three fixed ones for a light and a dark theme. Here they are the theme's, so a rebrand
  and a higher contrast reach them.

## Context

`CodeHighlighter` holds the grammar's tokens per line and drops them from an edited line on, and lays a service's names
over them when a line is asked for. `CodeBlock` draws the rows in view and has a layer of marks between a line's wash and
its text. A colour of code is a `CodeTokenKind` the theme answers.

## Goals / Non-Goals

**Goals:**

- One reading of the structure in the engine, that both targets draw.
- A long file costs what is on screen.
- Every colour readable in every theme, with no table of colours beside the theme's.

**Non-Goals:**

- A guide that joins the brackets of a pair.
- Guides and bracket colours in a diff, whose rows are two documents.
- Finding out the indentation a file uses. The step is the language's `IndentWidth`, which the tab stops already are.

## Decisions

- **A line's guides are read when they are asked for, and kept while the text is the same** (`CodeIndentGuides`, one per
  document, held by the controller as it holds the cells of its lines). A line's guides depend on itself, or on the nearest
  code around it when it is empty. An edit makes another document and drops them, and what is read again is the rows in
  view.
- **The caret's block is followed from the caret toward the view**, as far as the view asks and no further, and goes on from
  there at the next step. VS Code walks from the caret's line too, and stops at the view's edge or after 50,000 lines
  (`getActiveIndentGuide`). Read anew at every build, each step of a scroll allocated 46 bytes for every line between
  the view and the caret, and 100,000 lines took the twin 11 ms.
- **An empty line between code at two depths** is as deep as the shallower of the two and one more: the block goes on to
  the line that closes it. Where no line closes one (`BlocksEndByIndentation`), an empty line after a block is out of it.
  VS Code asks its folding for this, and here it is a rule of the language, which the folding of a later slice can read.
- **The caret's block** is the one that opens under its line, or the one its line closes, or its own innermost. A line
  closes a block when it starts with one of the language's `OutdentOn`. A line that only follows an indented one, as in
  Python, closes nothing and is in the block around it.
- **A guide is one box for each unbroken run of rows**, one dp wide on a whole dp, in the layer of the marks: over the
  caret's line's wash, under the selection and the text. A line draws 32 at most, since an indentation past them is a
  table or a drawing.
- **The guides take the theme's `BorderStrong`, and the strong one `TextMuted`.** They separate and say nothing by
  themselves, so the first is as quiet as a border is. The strong one says where the caret is, and reads at 4.7:1 or
  more in Photon's two modes.
- **A bracket's depth is held per line**, beside the grammar's tokens and dropped with them: the brackets of the line, and
  the ones still open at its end. Read by the twin in Bun, a file of 100,000 lines took 44 ms the first time, about what
  its grammar took.
- **A closing bracket takes the last of its own kind that is open.** What was opened inside that pair and never closed is
  dropped with it, so a line half typed miscolours itself and not the rest of the file.
- **What the grammar calls a string or a comment has no brackets.** A quoted key is a string whatever its colour. The
  grammar holds an attribute as one token, so the strings and characters it is given are passed over there, and it ends
  at the first closing bracket outside them. TypeScript's grammar had no regular expression, and `/\)/` closed the call
  it was given to, so it reads one where a value can start: after an operator, a comma, an opening bracket or a keyword.
- **Which pairs nest is the language's to say** (`ColoredBrackets`, its `Brackets` when it says nothing). Markup and plain
  text say none: a bracket in prose closes nothing, and `:-(` is no mistake.
- **The colours are four kinds of token**, not a list on the theme. A theme already answers a colour for each kind, in
  both modes and at both contrasts, and an override of one is written the way the others are. The defaults are the
  warning, information, success and destructive colours, which keep their hues whatever colour a theme is built from.
  They are laid over the grammar's and a service's colours, which say a bracket is punctuation.
- **On by default in the editor, off in `CodeBlock`.** An editor is where a person looks for a brace. A block of code in a
  page is short and read once, and its page chose how it looks.

## Risks / Trade-offs

- [A theme of an app's own that throws on a kind it does not know] → The Upgrading page names the four, and
  a theme that leaves them out falls to the interface's own answer.
- [A file indented by another width than its language's has guides off its columns] → They are at the tab stops the
  editor's own Tab goes to, and an app that knows better sets the language's `IndentWidth`.
