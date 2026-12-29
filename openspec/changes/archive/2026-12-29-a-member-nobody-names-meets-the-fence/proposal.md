# Proposal

Closes #3278, under #3142.

## Why

A `[ServerOnly]` member is in no module, and client code that names one is refused. C# and .NET call members the code does not
name: `Equals` for `==` over two records and for a tuple's elements, `GetAwaiter` for an `await`, `Slice` for a range and for a list
pattern's `..`, an interpolation's `AppendFormatted`, and, from .NET's own code, `GetEnumerator` on a sequence handed to it,
`CompareTo` on what it orders and `ToString` on what it formats. Each construct the build knew about had a fence of its own, and
these had none: the module called a member that is not there, or compared, ordered and wrote without it. The browser threw, or
answered something other than .NET, with nothing said.

A few calls that are named were missed too, since the strategy that knows a method by its name writes it before the fence on a
call is reached: `d.Dispose()` through an `IDisposable` was one.

## What Changes

- Every expression the build converts is asked, in one place and of C#'s bound tree, which members it runs, whichever strategy
  writes it. One that stays on the server fails the build with EQ2010 at the expression, with the member named, once.
- The same question is asked of what .NET's code does with a value it is handed: it walks a sequence, orders by a key or a comparer
  and formats a text.
- A comparison is asked of the type compared, its own `Equals` and the one it inherits. The parts of a record are asked in a pull
  request of their own.
- An ordering is asked of the contract .NET looks up first, where a type and its base each take one.
- A value typed as a base or an interface is asked for each type of the solution it may be. One typed `object`, or by a type
  parameter that says nothing of the contract, is not: any value may be there, and refusing it would refuse a generic method for a
  type it may never see.

An app whose build now fails had a call the browser could not answer.

## Impact

- eqc: `UnnamedCalls`, asked by the converter at every expression, and `ValueOrdering.OrderedBy`, the methods of .NET that order.
- `openspec/specs/client-boundary`, `docs/DIAGNOSTICS.md`, and the wiki's Diagnostics and Upgrading. No public API moves.

`docs/PRINCIPLES.md`: one reading of a concept rather than a fence for each construct, so the next call C# makes without a name is
asked with the rest.
