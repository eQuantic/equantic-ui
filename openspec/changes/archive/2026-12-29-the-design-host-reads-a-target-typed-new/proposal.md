# Proposal

Closes #3259, a Bug.

## Why

A component written `new(…)`, its type said by the field, the variable or the parameter it goes to, was drawn, and a click
on it answered nothing: the property panel stayed empty. Inside another component's call it was worse. The host looks
for the construction a span names, knew `new Type(…)` and a call, and so walked out to the one around: the panel described
that one, and an edit was written into it.

The compiler stamps the three forms, and the host read two, in nine places of its own. The native frame's stamps come from
the host, and knew the same two, so that component was not on the frame's map at all.

A test asks the host about every node of every screen of the dashboard sample, and would have said so. It looked for the
sample's Debug build and returned where there was none. CI tests in Release, so it passed there having read no screen.

## Prior art

- **Flutter** first. Dart's construction is one node in the analysis server, `InstanceCreationExpression`, with the type
  written. Its "dot shorthands", `.new(…)` with the type said by the context, are a node of their own,
  `DotShorthandConstructorInvocation`, and the server's features name it beside the first one, each where it asks. That is
  the shape this host had, where a place that forgets it answers nothing, so here one place knows the forms.
- **Roslyn** gives the two forms of `new` one base, `BaseObjectCreationExpressionSyntax`, with the arguments and the
  initializer on it, for this very reason.
- **.NET MAUI** and **Blazor** have no editor that writes C#.

## What Changes

- **The engine knows a construction in one place**, in the three forms C# writes one, and every operation asks it: what is
  inspected, the properties and the members of a value an argument carries, and each edit.
- **A native frame stamps `new(…)`**, with the type the call around it no longer says. One whose type has no name is left
  unstamped, and the frame is drawn.
- **A move writes the type** where C# reads another in the place a `new(…)` goes to. The name is the shortest that C# reads
  there as that type: a shorter one can be another component's, and Roslyn's own minimal name is the whole namespace for every
  component that has a factory of its name in scope, which is every one of the vocabulary's.
- **An edit that would leave a `new(…)` beside it as another component is refused**, with the type to write. A list that takes its
  type from what it holds is every element's to change, and a move can carry one into a component where the call around it means
  another method. A list that does not compile has no type to keep, so the edit that repairs it is applied.
- **A node is what derives from the vocabulary's `VisualNode`**, asked in one place, eqc's. A class of the app's with that name
  was one too, and eqc built it as a node, without its initializer.
- **The sweep of the real screens reads them on every machine**: the project of the tests builds the sample first, in its own
  configuration, and a sample that is not there fails. A file the host compiles to nothing is listed by name with its
  reason, three today, and one more fails, as does a node of any other file that was not stamped.

## Impact

- `src/eQuantic.UI.Design/Construction.cs`, asked by `DesignSession.cs`; `OriginRewriter.cs`.
- `TypeSymbolExtensions.IsVisualNode` in `src/eQuantic.UI.Compiler`, which the host asks too.
- `tests/eQuantic.UI.Design.Tests`: `RealScreensTests`, and its project's reference to `samples/DefaultUIDashboard`.
- No message of the protocol changes, and no app writes anything new.
- `openspec/specs/design-engine`
