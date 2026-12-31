# A component runs the constructor its call binds

Closes #2897 and #2866, bugs under #3142 and its earlier parts, and the half of #2875 about what an element hands its base.

## Why

JavaScript gives a class one constructor. A component's twin had its widest one, and every `new` ran it:

- `new Card()` over a component that declares `Card()` and `Card(string text)` ran the second with nothing, so the page drew one thing on the server
  and changed it as it hydrated (#2897).
- A primary constructor's parameter a member reads was held under its own name, where a type derived from the one that captures it could declare a member
  of that name, in another project maybe, and write over it (#2866).
- An `HtmlElement` over a base of the app's called a bare `super()`, whatever its constructor hands the base (#2875).

Nothing said so at build.

## What Changes

- A call names the constructor it binds, wherever it is written: a `new`, a target-typed one, `: base(…)`, `: this(…)`, a layout's and a collection's.
- The twin of a component with several constructors runs that one: its members' start, its base's constructor and its body. One with a single constructor
  is written as before, byte for byte.
- A captured parameter is held in a slot that always names the type that captures it, `title$Home`, in eqc and in the server's hydration alike. A
  parameter beside a member of its name is no longer refused (EQ1007), and no longer meets a runtime's member (EQ2011).
- An element hands its base what C# hands it.

## Impact

- `transpiler-classes`, `transpiler-names`, `app-services`: the requirements that say a component has one constructor, its widest, and those that say a
  captured parameter keeps its name.
- `docs/DIAGNOSTICS.md` and the wiki's Diagnostics (EQ1009, EQ1007, EQ2011), DeclarativeSurface, Components and SupportedFeatures, in five languages.
- An element's parameter keeps its own name until #1541 starts its fields, and its arrow `Render` is #1540's.
