- **2026-12-30 · A generic body keeps its values apart (#3363).** Two names of a struct held as a `T` were one object in the browser, so
  `var g = At; g.Dispose();` in a `Box<T>` disposed `At` too. The body copies on write itself now, and asks the value for the copy, which a
  class answers with itself. It does so only where a struct of the build is written through the constraint, and the caller, which copied
  the argument from outside, copies nothing.
