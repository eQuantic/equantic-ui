# Proposal

Closes #3059, a Bug under #2901.

## Why

An argument a call leaves out was filled by the method that RAN, with its own default. C# fills it where the call is
written, with the default of the member the call is bound to. The two differ wherever a call runs what it finds, and the
build said nothing:

| C# | .NET | The browser |
|---|---|---|
| `IStep x = new Step(); x.Go()`, where `IStep.Go(int by = 1)` and `Step.Go(int by = 2)` | 1 | 2 |
| the same, where `Step.Go(int by)` says no default | 1 | nothing: `undefined` |
| `B x = new D(); x.Go()`, where `D` overrides `Go` with another default | `B`'s | `D`'s |

The issue was filed for an explicit implementation that hands on to a method of another default. That one is the same
call: the twin holds one method for the two, and the call through the interface handed it nothing.

An array handed from a `params` parameter to a plain one of another interface was refused (EQ1007), on the ground that a
`params` parameter takes it as one element. Since #1159 it is the array it is in C#, on both.

## What Changes

- **A call hands the argument C# hands.** A call through an interface, of a virtual, an abstract or an overriding method,
  and of a delegate writes the default its own member declares for each argument it leaves out. So does a call of a partial
  method, whose default is the defining half's, and one that leaves out a caller-info parameter
  (`[CallerMemberName]`), which C# fills with the caller's name. The path of the caller's file
  (`[CallerFilePath]`) is not handed: it is the build machine's, and a page's modules are public. Every other call is written as it was: the method it
  names is the one that runs.
- **The SDK's own interfaces are asked too**, since an app may answer one with a service of its own. A type of .NET's is
  not: its translation takes the arguments the call writes.
- **A hand-off from a `params` parameter to a plain one, or the other way, counts as one**, so the two members share the
  name instead of failing the build. Two defaults that differ do not end a hand-off, since the call hands the one it means.
- An indexer's key left out and a parameter skipped before a named one were already written at the call. One rule writes
  all of them now (`BoundArguments.LeftOut`).

Dart, Flutter's language, runs the default of the method that runs, and warns where an override's differs. C# does not,
and .NET is what a page is held to.

Reaches eqc alone. No runtime, public or developer surface moves, and an app upgrades by building again: a page that
showed an implementation's default through its interface shows the interface's, as its server does.
