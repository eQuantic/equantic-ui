- **2026-12-31 · A local function handed on is one delegate**: a Bug under #3142
  ([#3361](https://github.com/eQuantic/equantic-ui/issues/3361)). A local function, a lambda and an anonymous method were another
  function each time their method ran, so a handler one call added was not found by `-=` in the next and went on being called. C#
  compiles one that captures no variable to a method of the class, and it is one delegate for its object and the place it is written at
  here too, through what a method's delegates already went through (#3329). One that captures a variable stays another at each run, as in
  .NET, and one that is only called or run is written as it was. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
