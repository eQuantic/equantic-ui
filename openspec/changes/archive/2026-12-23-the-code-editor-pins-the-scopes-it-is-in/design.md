## Prior art

- **Flutter** has no code editor, and it has the two parts this is made of. A header that stays at the top of a scroller
  while the content goes under it is `pinned` (`SliverPersistentHeader`), and the vocabulary already has it as `Pinned`.
  The room a field keeps around its caret when it is brought into view is `EditableText.scrollPadding`, which is where
  `ScrollPadding` comes from.
- **Blazor** and **.NET MAUI** have no code editor and no pinned header. On the web both are the browser's:
  `position: sticky` and `scroll-margin`.
- **VS Code** is the model, as in every slice of the editor. It pins the first line of each scope the view starts inside,
  from the outer one in, when that line would go above its place under the ones around it, and the end of the scope pushes
  it up. It pins five at most and a quarter of the editor's height, and keeps the outer ones when there are more. It reads
  the outline, by the line a name is on, and asks again 300 ms after an edit. The lines have their numbers and colours, and
  neither the selection nor the caret line's wash. A press on one goes there and focuses the editor. Only the ideas are
  here.
- What differs: with no outline, VS Code falls to the folds and then to the indentation. Here only the symbols are read.
  In a language that opens its block on a line of its own, a fold starts at the brace, and a pinned `{` says nothing. And
  VS Code keeps the room of the most lines it may pin over a caret it brings into view, five of them, in a file that pins
  none too. Here the room is the lines that will be pinned over that very line.

## Context

`CodeEditorController.Symbols` holds the providers that say what a document declares, and `ProviderQuestion` asks them,
drops an answer about another text and hears one that throws. The code is drawn by `CodeBlock` inside two scroll views, one
for each axis, and a browser and Photon each bring the caret of a `CodeSurface` into view by themselves.

## Goals / Non-Goals

**Goals:**

- One reading in the engine of which lines are pinned and where, that both targets draw.
- A scroll asks nothing and reads no text.
- Nothing brought into view ends up behind what is pinned.

**Non-Goals:**

- Scopes from the folds or from the indentation.
- A breadcrumb.
- Pinned lines in a `CodeBlock` or a diff, or in an editor that grows with its code, where the page scrolls and not the
  editor.

## Decisions

- **The scopes are ranges the engine keeps, and an edit moves them** (`CodePinnedScopes`). The providers are asked when a
  document opens and when the typing pauses, and between two answers each scope moves with the text, so a line pinned while
  a person types does not blink away and back. A scope whose name was inside what an edit replaced goes, since carried it
  would start where the replaced stretch does. A scroll reads the list and nothing else.
- **A scope goes from the line its name is on to its end.** `Range` starts at an attribute or a comment above, which says
  less than the name does.
- **Two scopes that start on one line are one line**, and the wider is kept. The order is by their lines and not by who
  holds whom, since a provider may answer a flat list and two may answer parts of one tree.
- **A scope with nothing between its first line and its last is not pinned**, and so a folded one is not either: its line
  over the view would say what is in it when nothing of it shows.
- **Rows and not lines are compared**, so what is folded counts for nothing.
- **The lines are nodes over the code**, each a press around the line as `CodeBlock` draws it, in a `Pinned` inside the
  scroll view. So the wheel over one still scrolls the code, and it draws the same with no part of its own in any realizer.
  It has no height, so the code stands where it stood without it. A layer over the scroll view was the other choice, and
  it would have taken the wheel and every press in the area it covers.
- **The innermost is drawn first**, under the ones around it, since its scope's end moves it up behind them.
- **They are out of what a screen reader reads and out of the Tab order.** Each is a line of the code, which is read whole
  in its place, and the keyboard goes to a name with Go to symbol.
- **`ScrollPadding` is the room the caret is given**, on `CodeSurface` and in each target's own words: `scroll-margin` on
  the web, and on Photon what is left over the caret where it is more than the small margin there already is, and never more than the view has. The editor
  gives it the height of the lines that will be pinned over the caret's line, which are known before the scroll
  (`HeightOver`).
- **The light bulb takes the view under the pinned lines** as the view it fits in. The completion list, the notes and the cards
  stand in the window ([#1024](https://github.com/eQuantic/equantic-ui/issues/1024)), over what is pinned as over the code, and
  what belongs to a line behind the pinned ones leaves with it, as with a line scrolled away.
- **On by default**, as in VS Code. It shows only where the app already says what its document declares.

## Risks / Trade-offs

- [An app's provider is asked more often than before] → The questions wait for the typing to pause, and one still out is
  cancelled when another is asked.
- [A press in a `Positioned` stood off its place by the browser's line of text (#2763), so 2 dp of the code showed over the
  pinned lines on the web] → The defect was the realizer's and was fixed there. Nothing here works around it.
