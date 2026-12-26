- **2026-12-24 · A vocabulary type's twin has its members and refuses with its exceptions** (#2202, #2359): a page that
  read one of 31 members the browser's twins lacked, `EdgeInsets.Horizontal` and `Transform2D.IsIdentity` among them, got
  `undefined` with nothing said at the build, and so did one that read a member nothing had set, as a node's `GridSpan` or
  a box's `Width`. They are there, with C#'s defaults, and a generated module names every member on its twin, so the
  runtime's type check fails on the next one. What an initializer sets on a value, `new CornerRadii(20) { TopLeft = 0 }`,
  is laid over it, where it was dropped or landed in another member. A twin that refuses an argument throws .NET's
  exception, with its parameter, its value and its words, where a `catch (ArgumentException)` let JavaScript's
  `RangeError` past, and it refuses a copy made with `with` too.
