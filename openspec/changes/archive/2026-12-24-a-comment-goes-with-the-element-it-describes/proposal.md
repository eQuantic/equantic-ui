# Proposal

Closes #2831, a Bug.

## Why

Removing a child in the visual editor deleted the comment of the child after it and left its own behind. The edit took
the text from the element to the start of the next one, and C# hangs a comment on the token beside it: the one that ends
a line on the comma before the next element, the one above an element on that element's first token. So the removed text
held the neighbour's comment, and the removed element's own stood above whatever came next, describing the wrong thing.
Moving a child to another container took the same bite, and moving one within its list left every comment with the place.
Nothing fails when this happens: the file compiles, and the note is missed much later, if at all.

## Prior art

- **Flutter** first. Dart's analysis server, which carries Flutter's editor gestures, had this and wrote
  `nodeInListWithComments` for it: a comment on a line of its own before an element leads it, one on the element's line
  trails it, and both go with the element. Its two gestures for a widget, "move down" and "remove", do not use it: the
  first exchanges the texts of two elements, so their comments stay, and the second keeps the widget's children alone.
- **Roslyn** removes a node from a separated list with `SyntaxRemoveOptions`, which keep all of the trivia around it or
  none, so both answers are wrong for a list whose elements are all commented.
- **.NET MAUI** and **Blazor** have no editor that writes C#; their live tools change the running app and not the file.

What this does beyond Dart's: a comment set apart by a blank line stays, because it heads what follows it and not the one
element after it, a comment over a line several elements share stays, because it is the line's, and a move carries the
comments as a removal takes them, re-indented to where the element lands.

## What Changes

- **An element goes with its comments** in every edit of a list: the lines directly above it, one beside it, and the one
  that ends its line. A removal takes them, a move carries them, and the next element keeps its own.
- **A comment that could describe something else stays**: one a blank line sets apart, one over or at the end of a line
  several elements share, and one on the opening bracket's line. A directive is never taken.
- **What is put in stands before the next element's comments** and after the comment that ends the previous one's line.
- **A list written on one line breaks only when it has to**, to take an element whose comment needs a line of its own.
- **A line break is written as the file writes it.** A new line was always `\n`, in a file of `\r\n` too.

## Impact

- `src/eQuantic.UI.Design/WrittenList.cs`: a list as the file writes it, and the edits that take an element out, put one
  in or change the order. `WrittenElement.cs`: an element on its way into a list, with its comments.
- `src/eQuantic.UI.Design/DesignSession.cs`: `removeChild`, `removeAt`, `unsetProperty`, `moveChild`, `reorderChild`,
  `moveAcross`, `insertChild` and `duplicateChild` ask it, and the arithmetic each had is gone.
- No message of the protocol changes.
- `openspec/specs/design-engine`
