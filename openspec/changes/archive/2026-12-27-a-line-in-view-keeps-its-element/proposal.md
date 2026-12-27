## Why

Closes #3114, found by the first run of the code editors' benchmark over eQuantic.UI's own page (#3081).

A `CodeEditor` in a browser wrote every visible line again on each step of a scroll. The rows a `CodeBlock` builds carried no
key, so the reconciler matched them by position: after a scroll of four lines each of the 50 rows of the page took the text of
the row four below it, its spans and its colours, and the 46 lines still in view were not kept.

It also made all of them again as the caret's line left the lines built, and as it came back. The lines stand in a `Stack` over
the marks, and the `Stack` was there only while a mark was in the window. With the last one gone the lines had another parent,
and an element that changes parent is a new one.

## What Changes

- A row a `CodeBlock` builds, in the code and in the gutter, is named by its place in the file, so a row that stays in view
  through a scroll keeps what is drawn for it, in an editor and in both sides of a diff.
- The layer the marks are drawn in stands for as long as the block can be marked, whether a mark is in the window or not.

No public member changes, and an app writes nothing new.
