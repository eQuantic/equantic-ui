# Design

## Prior art

**Flutter** has none of the four constructs to translate, and Dart answers the naming one by its scopes: types and variables share one
namespace, a local named like a class hides it, and the class is reached through an import prefix (`import 'bag.dart' as model;`,
`model.Bag`). The language's style keeps the two apart by the first letter, `UpperCamelCase` for a type and `lowerCamelCase` for a
variable, and its linter says so. Dart's `var (a, b)` pattern is C#'s, and a `null` never matches it either.

**Blazor** and **.NET MAUI** run the IL the C# compiler wrote, where a local has a slot and no name, a `using` over a struct disposes a
local of its own, and a second resource is a second `try`. Nothing is left to solve there, and what the IL does is the answer each case
here is held to.

## Decisions

### A variable and a type are spelled apart by their first letter

JavaScript has one namespace and the nearest binding wins, so two names that may stand in one scope have to differ. A type is written as
it is when it starts with a capital, a variable when it does not, and each takes a `$` after its name otherwise. A `$` begins no C#
identifier and ends none, so the names it makes are nobody's, as for a reserved word. It is the convention Dart's linter and .NET's own
guidelines ask for, and code that follows it is written as it was.

- **Renaming the variable only where a type of its name is read in its scope** writes `$` less often. Every place that writes a name (a
  declaration, a reference, a capture, a parameter another lowering makes) would have to reach the same answer from the whole body, and
  whether a type's name is written there is known only once the body is. A base's static read with no name at all (`Count` inside
  `Kid : Bag`) writes `Bag` where the C# says nothing.
- **Importing the type under another name** where a variable hides it (`import { Bag as Bag$ }`) moves the same question to the module, and
  a class is read by its own name inside its own module, where nothing is imported.
- **Renaming every type** costs every module of every app for a name nobody hides.

A type parameter is read by TypeScript alone, in a namespace of its own, and keeps its name.

### `var (a, b)` is lowered as the pattern C# binds

The bound tree holds one recursive pattern for both spellings. The designation is walked as the positional pattern's clause is, with the
same reading of each part, so a `Deconstruct` is called once for both and a part a pattern keeps is copied for both.

### A `using` writes nested `try` blocks

One `try` with every disposal in its `finally` is shorter. It leaves out the resource that throws where it is made, and one `Dispose` that
throws skips the ones after it. C# defines several variables as nested statements, and so is it written.

A resource is copied where its `Dispose` writes it, in the `finally`, by the rule every other call of such a method follows, and a resource
whose `Dispose` writes nothing is held as it was.

Each `try` is a scope C# does not have, and the block's local functions are written ahead of what calls them. A function is written at the
top of the innermost `try` that declares what it reads, by itself or through the functions it calls. Declaring the resources ahead of the
first `try` with `let`, and assigning each inside, would keep one scope and lose the `const`, and with it what TypeScript infers of each.

### A page's strings are asked for by its module's name

eqc writes the index of the strings a page reads under the name of the page's module, and the server asked by the class's own. The two were
one for a page outside any class, and are not for one in lower case. The server asks by `TwinName.OfType`, as it does for the module.

## What stays as it is

A struct held as a type parameter's value (`var g = At; g.Dispose();` over a `T`) is copied by no lowering, a `using` or not: the twin of a
generic body does not know that the value is one to copy (#3363).
