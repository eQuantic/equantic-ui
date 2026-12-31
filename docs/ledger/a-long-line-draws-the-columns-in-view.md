- **2026-12-27 · A long line of code draws the columns in view**: a Task under #419
  ([#3144](https://github.com/eQuantic/equantic-ui/issues/3144)). An editor built each row in view whole, so a key in a line of
  9,900 characters built 5,800 runs, 24 ms of script on an M4 and 6 now, and the browser's rounding of each had walked the end
  of the line 14 px past its caret. An editor and both sides of a comparison draw the columns in view and a margin, on every
  target, after a room as wide as what is before them.
