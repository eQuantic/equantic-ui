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
- **A move writes the type** where the list a `new(…)` joins says another one than the list it leaves.
- **The sweep of the real screens reads them on every machine**: the project of the tests builds the sample first, in its own
  configuration, and a sample that is not there fails. A file the host compiles to nothing is listed by name with its
  reason, three today, and one more fails, as does a component whose module was not built beside another type of its file.

## Impact

- `src/eQuantic.UI.Design/Construction.cs`, asked by `DesignSession.cs`; `OriginRewriter.cs`.
- `tests/eQuantic.UI.Design.Tests`: `RealScreensTests`, and its project's reference to `samples/DefaultUIDashboard`.
- No message of the protocol changes, and no app writes anything new.
- `openspec/specs/design-engine`
