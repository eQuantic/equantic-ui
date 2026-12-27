- **2026-12-27 · A web scroll view stands where it stood, and where it is asked to**: two Bugs
  ([#2853](https://github.com/eQuantic/equantic-ui/issues/2853),
  [#2854](https://github.com/eQuantic/equantic-ui/issues/2854)). A browser forgets how far a scroller is when the runtime
  moves the element it is in, Firefox after its own `moveBefore` and WebKit, which has none, after every move: a list that
  reordered its items lost the place of each scroll view in what moved, and a `ListView` there went blank. The issue knew
  of Firefox alone. The runtime notes what was scrolled by its scroll events, reads it before the first element moves and
  gives it back after the last, under a dialog that fades out too, which jumped to its top as it left. And a view over what
  a `LayoutBuilder` builds opened at its start whatever its offset said, because the builder builds a pass later: the view
  is now owed the offset while something in it is still to be drawn, the idea .NET MAUI has on Windows, asked of what the
  runtime knows and not of a size.
