# Proposal

Closes #3361, a Bug.

## Why

A local function handed on as a delegate is another function each time its method runs in the browser, so a handler one call of the
method added is not found by `-=` in the next, and goes on being called:

```csharp
public void Toggle(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
```

`Toggle(true); Toggle(false);` leaves `Hear` listening. .NET takes it away, because C# compiles a local function that captures no
variable to a method of its class, so each delegate of it has one target and one method. A lambda and an anonymous method that capture
no variable have the same difference. The build says nothing.

## What Changes

- **A local function, a lambda and an anonymous method that capture no variable are one delegate for their object and the place they
  are written at.** One that reads the instance is one for each object, one that reads nothing is one for the app. They go through what
  the delegates of a method already go through (`$eq.delegates.of` and `ofStatic`, #3329), with the member and the function's place in
  it for the signature.
- **One that captures a variable stays another at each run**, as in .NET, itself or through a local function it calls.
- **Nothing is written where nothing can tell**: a local function that is only called or handed to a LINQ operator, and a lambda handed to a
  method that runs it.

What it leaves, said in the requirement:

- A lambda written as the right side of `+=`, or handed to a .NET method or to one that only keeps it, is still another at each run. An
  app meets that only where it compares two delegates it holds of it.
- In a generic class or method, a function that captures nothing is one for every type the class is closed over, where .NET has one for
  each.

## Prior art

- **Flutter**: Dart compares two tear-offs of a method by their object and method, and a local function is a closure made each time its
  line runs. A listener added with one is taken away only with the same closure. An eQuantic.UI app writes C#, where the line above works.
- **Blazor and .NET MAUI**: .NET's own delegates, whose target and method the C# compiler decides as said above.

## Impact

- Affected specs: `transpiler-expressions`.
- Affected code: the compiler's `WrittenFunction` (new), and the strategies of a local function's name, a lambda and an anonymous
  method. The runtime serves the same bytes: only the types its two functions declare change.
