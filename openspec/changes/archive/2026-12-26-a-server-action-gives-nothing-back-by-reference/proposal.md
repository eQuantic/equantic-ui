# Proposal

Closes #3027, a sub-issue of #2901 (known defects before 1.0).

## Why

A Server Action that takes a `ref` or an `out` parameter builds with no word, and the server refuses every call a page makes of it. An answer carries the action's result alone, so what such a parameter gives back never reaches the
page. It is a signature the build accepts and no call can use, as an action that took a `CancellationToken` was (#3013).

## What Changes

- The build refuses it with EQ2022, at the parameter, naming it and saying what to write instead: answer a value that holds both, a
  record or a tuple, or take the parameter by value where the action only reads it.
- One that answers by reference (`ref int`) is refused with the same code, at its return type: a value crosses, never the place it is kept in.
- A component declared inside another has its actions alone: the outer one was charged with them, and refused for them.
- An `in` and a `ref readonly` parameter give nothing back, and are read as their value, a token's included, as they were.
- A `[ServerOnly]` method keeps every shape C# has.

## Impact

- eqc: `ComponentCompiler`, beside the action's other refusals (EQ2012, EQ2017), and `ComponentParser`, which gathers a component's actions. No byte of the runtime moves, and no public API.
- `openspec/specs/server-actions`.
- Principles: an instrument that fails beats one that warns.
