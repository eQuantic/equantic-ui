# A variable C# declares is its own

Closes #2982, #2983, #2918, #2919 and #2986, bugs under #3142 and its earlier parts, and holds with cases what `main` already answers
of #2895, #2899 and #2917.

## Why

A variable of C#'s holds a value of its own, under a name of its own. In the browser four constructs broke that:

- `using (var g = kept) { }` held the object `kept` names, so a struct whose `Dispose` writes it wrote `kept` (#2982).
- `using (Lease a = One(), b = Two())` declared `a` alone, and the body threw on the name `b` (#2983).
- `t is var (f, k)` matched any value, a null included, and bound neither name (#2918).
- `int Bag = 5; return One.Bag.Count + Bag;` read the count of the number, because the class and the local are written by one name
  and JavaScript finds the nearest (#2919).

`global::Kid.Count`, which is how C# names a type past any variable or namespace of its name, and how a source generator writes every
type, failed the build with EQ1001, and a member typed `global::Kid` wrote the alias into its annotation, which no bundler parses (#2986).

## What Changes

- A `using` disposes the value its variable holds. Each variable of one statement or declaration is held inside the `try` of the one
  before it: one that throws where it is made leaves the earlier ones disposed, and they are disposed from the last to the first.
- `var (a, b)` in a pattern is the positional pattern `(var a, var b)`, which is what the C# compiler binds it as: over a tuple, a
  record, a type with a `Deconstruct` and an `object` that holds a tuple, nested and with discards, in an `is`, a `switch` and a `when`.
- A variable whose name starts with a capital is written with a `$` after it, and so is a type whose name does not. The two never meet.
- `global::Type` and `alias::Type` are the type they name, wherever an expression or a declaration names it.
- A constant a local function reads, and a variable it writes, is declared in front of the function where the function is called ahead of
  the line that declares it.
- A label no `break` and no `continue` can name is left out, so a declaration behind one is its block's.
- The visual editor's preview finds the file of a type by the name of its module. It asked by the type's own name, and found neither a nested
  type of another file nor a member of a static class.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-statements`: what a `using` holds, and how many.
- `transpiler-expressions`: `var (a, b)` in a pattern, and a type named past an alias.
- `transpiler-names`: a variable and a type of one name.
- `transpiler-classes`: an event a type overrides starts before its base's constructor runs.
- `design-engine`: what another file declares is in the preview, whatever its module is called.

## Impact

eqc, the visual editor's preview, and the spelling the Server and eqc share for a type's module (`src/Shared/TwinName.cs`). Nothing an app writes changes. The
module of a page or a component whose class starts in lower case is `item$.js`, which the server names by the same rule, in the shell and
in the index of a page's strings. The
compiler's public surface, a `tool` one, loses `UsingLowering.Dispose` and gains `ModuleNames`, which the preview asks.
