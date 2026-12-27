- **2026-12-27 · A type parameter's zero is its argument's**: a Bug
  ([#2961](https://github.com/eQuantic/equantic-ui/issues/2961)). JavaScript erases type arguments, so every zero of a
  type parameter was null in the browser: `Make<int>(3)` answered holes, an `out T` set to `default` handed back a
  struct that was not there, and `new Slot<int>().Held` was null where .NET holds 0, with nothing said by the build. The
  code that knows the argument hands its zero now: a generic function that asks for one takes a function that makes it,
  from every call and through every generic function between, and an instance is made of its closed type's class, which
  answers it, so a constructor and an initializer read it too. A `stackalloc` is filled as an array is. Two delegates of
  one method over the same type arguments are one function, so a handler comes off its event again. Who asks is a fixed
  point over the bound calls, so what asks for nothing is written as it was and no twin of the SDK changes. A value
  rebuilt from the wire is made of the same class. Where nothing can tell it, a static of a generic class that is not
  static and a generic method that answers for one a package compiled, the build refuses the line with EQ2024, over a
  value alone (`transpiler-expressions`, `transpiler-classes`, `transpiler-bcl`).
