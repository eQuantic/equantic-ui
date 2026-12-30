- **2026-12-29 · An operator with no translation fails the build**: a Bug under #3142
  ([#3257](https://github.com/eQuantic/equantic-ui/issues/3257)). A `Half` computed as a double in the browser, and walking the
  base library showed why nothing said so: an operator of a compiled type that nothing translates was written as JavaScript's own,
  or as its operand alone. An `Int128` divided into fractions, two vectors were added into a text, a `Version` compared as a text,
  and so did two decimals added through `INumber<T>`. The build refuses such an operator now, naming it and what to write
  (EQ2004, and EQ2018 through a type parameter). What the browser answers as .NET does is a list of signatures, each with a row
  that runs on both sides, and a test applies every operator the base library's types declare that a page can write, naming why it leaves
  one out, so one the next .NET brings is refused until someone translates it. `TimeOnly - TimeOnly`, which the walk found answering `NaN`, is translated
  (`transpiler-expressions`, `transpiler-interfaces`).
