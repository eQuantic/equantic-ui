## Why

Closes #1995, a Bug under #1587, found while fixing #1991 and #1992, the twin passing the runtime's strict `tsc`.

A local C# infers from `this` (`var n = this`) is the class. Its twin said no type, so TypeScript typed it as the
polymorphic `this`, and the runtime's `tsc` refused another instance assigned to it with TS2322: the next of a walk
(`n = n.Next`), or a sibling (`best = other`). A local declared with its type was fixed the same way by #1483, and the
inferred one was left.

## What Changes

Nothing an app writes changes. A local inferred from `this` crosses typed as the class, by the name its twin has.

- It is the class alone where every value assigned to it later is an instance, so a closure that reads it, where
  TypeScript narrows nothing, reads an instance as C# does.
- It is the class or null where a value assigned to it later may be null, as C#'s flow state gives each value: a
  nullable member (`n = n.Next`), a null, or a value nullable annotations are off for, its places in a deconstruction
  included, at any depth. So it is where it is handed out by `out` or `ref`, which may bring a null back.
- A struct's `this` is a value, which no null reaches, so it is the struct alone whatever it is handed later.

Parts reached: the transpiler's local declaration. No public surface moves.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `transpiler-statements`: a local inferred from `this` is its class.

## Impact

- `ALocalTakenFromThisTests` holds the walk to null, the sibling, the closure, an `out` argument, a deconstruction, a
  nested one, one naming the local twice, an assigned null and a struct's `this` handed by `ref`. On main all nine fail.
- The `EmittedSelfWalk` shape holds the walk, the sibling and the closure where the runtime's `tsc` reads it: on main
  `tsc` refuses it with two TS2322, and with this change it reads it clean. No other transpiled module changes.
- A twin's annotations are erased when it runs, so the twin runs as it did.
