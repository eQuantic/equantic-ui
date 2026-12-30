- **2026-12-30 · A variable C# declares is its own** ([#2982](https://github.com/eQuantic/equantic-ui/issues/2982),
  [#2983](https://github.com/eQuantic/equantic-ui/issues/2983), [#2918](https://github.com/eQuantic/equantic-ui/issues/2918),
  [#2919](https://github.com/eQuantic/equantic-ui/issues/2919), [#2986](https://github.com/eQuantic/equantic-ui/issues/2986)): a `using`
  over a struct disposed the one it was given, a statement that declares two variables declared the first, `var (a, b)` in a pattern
  matched anything and bound nothing, and a local named like a class stood where the class was meant. Each resource is held in the
  `try` of the one before it, with the local functions that read it, and a `Dispose` that writes its value writes a copy. A constant a
  local function reads, and a variable it writes, is declared in front of it where C# lets the call come first, and a declaration behind a
  label is its block's. A `var`
  pattern of several names is lowered as the positional pattern C# binds. A variable that starts with a capital, and a type that
  does not, take a `$`, so no scope can hold two things under one name. The visual editor's preview finds a type of another file by
  its module's name, so a nested type and a static class's method, which it never found, are in it. `global::Kid.Count`, which a
  source generator writes, failed the build, and is the type it names. The cases of
  [#2895](https://github.com/eQuantic/equantic-ui/issues/2895), [#2899](https://github.com/eQuantic/equantic-ui/issues/2899) and
  [#2917](https://github.com/eQuantic/equantic-ui/issues/2917), which were right already, are held now.
