- **2026-12-29 · An object of a generic class says its type**: a Bug under #3142
  ([#3313](https://github.com/eQuantic/equantic-ui/issues/3313)). An object of a generic class with no `ToString()` printed
  `[object Object]` in the browser, and a generic struct a record's text, where .NET prints ``Box`1[System.Int32]``. One twin stands
  for every closing of a generic type, so no twin can carry the name: the object is given it where the arguments are known, where it is
  printed and where it becomes an `object`, an interface or a base, and keeps the first it is given. A text asked inside the generic
  code, where nothing says the arguments, fails the build now (EQ1004), and says to write a `ToString()`. Proposed and archived
  through OpenSpec (`openspec/specs/transpiler-records`).
