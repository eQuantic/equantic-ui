- **2026-12-24 · A vocabulary type's twin has its members and refuses with its exceptions** (#2202, #2359): a page that
  read one of 31 members the browser's twins lacked, `EdgeInsets.Horizontal` and `Transform2D.IsIdentity` among them, got
  `undefined` with nothing said at the build. They are there, and a generated module names every member on its twin, so the
  runtime's type check fails on the next one. A twin that refuses an argument throws .NET's exception, with its
  parameter, its value and its words, where a `catch (ArgumentException)` let JavaScript's `RangeError` past.
