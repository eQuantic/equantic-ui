- **2026-12-30 · A generic body keeps its values apart (#3363).** Two names of a struct held as a `T` were one object in the browser, so
  `var g = At; g.Dispose();` in a `Box<T>` disposed `At` too. The body copies on write itself now, by a call, a setter, an event or a `?.`,
  and only a struct is copied there: a class is itself, and so is a box, which the runtime tells apart where the `T` is the interface. It
  does so only where a struct of the build is written through the constraint, and the caller, which copied the argument from outside,
  copies nothing.
