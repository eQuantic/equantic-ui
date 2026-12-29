# Proposal

Closes #3279, under #3142.

## Why

A `[ServerAction]` is C# like any other to the person who writes it, and a call to the browser: a component, a name, the
arguments, and an answer that comes later. The build took five shapes that do not fit that call and said nothing:

- **A generic action** has no type argument on the wire, so each call failed on the server.
- **One that hides its base's with `new`** has the base's id, and the server stopped as it started. Under a `Name` of its own it was
  registered, and its stub was written under the base's name, so a call of it found nothing.
- **An `in` argument through an interface** was handed as the browser hands any `in`, by an object that reads the variable. The
  interface's caller cannot know that an action answers, so the action's stub sent the object.
- **An answer with no `Task`, read at once,** was the text of a promise.
- **`TimeoutSeconds` from a constant that is no `int`** was passed over, and the call kept the 30 seconds.

## What Changes

- EQ2025 widens from "the server registers no action for it" to "the server answers no call of it": a generic action, an action of a
  generic component nobody can override, and a second one under a name.
- EQ2026 is new. An action that answers with no `Task` is awaited where the code that reads it is async, and refused where it is not,
  where it is handed on as a delegate that answers, and where it answers a contract that is no action.
- An action's `in` parameter is a reference as any other method's is, and its stub sends the value.
- A stub has the name its calls read, so an action that hides a method of its base is its own.
- `TimeoutSeconds` is read from the attribute as the server reads it, whatever the constant's type.
- The server registers nothing for an open generic component, and stops at start over a generic action, for a page no build of ours read.

An app whose build now fails had an action no call of which ever answered, or one read as a promise.

## Impact

- eqc: `UnregisteredServerActions`, `SynchronousActions`, `SynchronousActionContracts`, `VariableReference`, `TypeScriptEmitter`,
  `ComponentParser`.
- The server: `ServerActionRegistry.ScanAssembly`.
- `openspec/specs/server-actions`, `docs/DIAGNOSTICS.md`, and the wiki's Server Integration, Diagnostics and Upgrading. No public API moves.

`docs/PRINCIPLES.md`: C# means in the browser what it means in .NET, or the build says so where it is written.
