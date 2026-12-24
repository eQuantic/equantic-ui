- **2026-12-24 · Every operator a type declares is called** (#2898, #2907, #2847): a type's own `<<`, `>>`, `>>>`, `&`, `|` and
  `^` had no static in its twin, and the browser answered 0 with no message from the build. They are called now, and so are
  `operator true` and `operator false`, which a condition, `&&` and `||` ask. A component's twin had no operator or
  conversion of its own at all, and its call threw. An operator with no static is refused where it is applied, and two
  overloads of one, or one beside a method named as its static (`OpOr`), are refused as `+`'s are (EQ1007). `&`, `|`, `^` and
  `!` over a `bool?` are C#'s three-valued logic, a compound behind `?.` computes its value as one without it
  (`bytes?[0] += 10` wraps), and a delegate held in a tuple's item is called.
