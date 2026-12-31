- **2026-12-30 · A member C# calls for you is called in the browser** ([#3098](https://github.com/eQuantic/equantic-ui/issues/3098),
  [#3286](https://github.com/eQuantic/equantic-ui/issues/3286), [#3291](https://github.com/eQuantic/equantic-ui/issues/3291),
  [#3292](https://github.com/eQuantic/equantic-ui/issues/3292), [#3294](https://github.com/eQuantic/equantic-ui/issues/3294),
  [#3369](https://github.com/eQuantic/equantic-ui/issues/3369)): C# finds an `Add`, a
  collection's builder, a `GetAwaiter` by their names and calls them where the code names none. The browser called some and not the others: `Bag b = [1, 2]`
  stayed an array, and `await new Wait()` answered the object. Each is now asked of the compiler. The bound tree says all but one, the `Add` a collection expression calls
  for each element, so eqc writes the calls C# makes, binds them where the expression stands and reads which one it was. A `sealed` member of an interface, in no
  module until now, goes on each twin that takes the interface under a name of its own, `App$IShown$help`, since the type may have a `Help` that is not it.
  A `[ServerOnly]` member called by its name through a collection's interface is refused since #3338, and a row for each interface holds it here.
