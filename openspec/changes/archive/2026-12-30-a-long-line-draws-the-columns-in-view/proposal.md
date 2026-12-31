## Why

Closes #3144, found by the first runs of the code editors' benchmark (#3081).

A `CodeEditor` builds the rows in view and no other, but it built each of those rows whole. A line of 9,900 characters, a
minified file or a JSON answer on one line, is some 5,800 runs, and a view shows about 150 of its columns. A key in it built,
lowered and compared every run: 24 ms of script on an M4 where a line of ordinary length takes 3, and the page a server
writes held all of them.

It also drew the end of such a line away from its caret. A browser rounds the width of each text up to a sixty-fourth of a
pixel, and thousands of them side by side had walked the code 14 pixels, almost two letters, past where the grid puts the
caret.

## What Changes

- An editor, and each side of a `CodeDiff`, draws of a line longer than 512 characters the columns in view, with a margin on
  either side, after an empty room as wide as the columns before them. A slide builds again once in 64 columns.
- A mark on such a line, a match of a search say, is made when the view shows it.
- `CodeBlock.ViewportLeft` says how far across the view stands. A block that is not told, which one an app draws by itself is
  not, draws its lines whole.

An app writes nothing new.
