# Proposal

Closes #3051, a Bug under #2901.

## Why

`ArgumentOutOfRangeException.ThrowIfNegative(-0.1f)` threw an exception whose `ActualValue` said `-0.10000000149011612`, was no
`float` to a type test and could not be cast to one. .NET boxes the value inside the guard, so no conversion of the C# tells
eqc to, and the guard kept the bare number the browser holds. An enum's member came out as the key the browser holds it by,
`warm` for `Warm`, for the same reason.

## What Changes

- **eqc hands a range guard what a value of its type is as an `object`**, where that is another value: a `float` and an enum's
  member boxed with their type, a list compared by reference. It is the boxing every conversion to `object` goes through, and
  one function answers it, `Boxing.AsObject`.
- **The nine range guards hold that value.** The message is what it was, since it was right.

A guard over any other type is written as before. Reaches eqc and the served runtime. No public surface moves.
