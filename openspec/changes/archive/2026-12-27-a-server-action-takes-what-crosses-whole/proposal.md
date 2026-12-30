# Proposal

Closes #3166, #3183 and #3188, sub-issues of #3142 (known defects before 1.0).

## Why

A Server Action that takes a `DateOnly`, a `HashSet<string>` or an `IReadOnlyList<int>` builds with no word, and the server refuses every
call a page makes of it. The endpoint reads an argument only as a type of a list of its own, which is a security boundary, and nothing
compared that list with what the browser writes and System.Text.Json reads: `List<T>` was on it and `HashSet<T>` was not. eqc did not know
of the list, so the author met the refusal in the browser, at the first call.

A `Stack<T>` inside a record of the app's was worse: it reached the action turned over, with no word (#3183). System.Text.Json writes one from
its top and pushes what it reads.

## What Changes

- One list of the types of .NET's own an action may take, `ActionTypes`, compiled into the server and into eqc. The endpoint reads it where it
  had a list by hand, and eqc reads it where the action is declared.
- `DateOnly`, `TimeOnly`, `Uri`, `Version`, `HashSet<T>`, `ISet<T>`, `SortedSet<T>`, `Queue<T>`, `Stack<T>`, `LinkedList<T>`,
  `SortedDictionary<K, V>`, `SortedList<K, V>`, `IReadOnlyList<T>`, `IReadOnlyCollection<T>` and `IReadOnlyDictionary<K, V>` enter it, each by
  name and with the case that shows it crosses whole.
- The build refuses an action whose parameter the server would refuse with EQ2023, at the parameter, and names the type a tuple, a list or a
  dictionary holds.
- A stack is read with the top it was written from, wherever it stands in an argument.
- A test walks the base library: each type the wire reads as one value or a collection is on the list, or is listed with the reason it is not.

It stays an allow-list. A type of a package, or of an assembly nobody opted in, is refused by the server as before, and builds as before,
since only the running app says which it opted in.

`Int128` and `UInt128` stay out: the server writes one as a JSON number, which the browser reads as a double, and eqc builds none. So does
`IReadOnlySet<T>`, which System.Text.Json writes and does not read. An abstract class with `[JsonDerivedType]` is refused as one without is: the
server would read it by a discriminator, and a page writes none.

## Impact

- Server: `ServerActionsEndpoint.IsAllowedType`. eqc: `ComponentCompiler`, beside the action's other refusals, and `ActionParameters`. No byte of the
  runtime moves, and no public API.
- An action that took a type the server refuses fails the build where it built and failed at each call.
- An action that turned a stack over itself gets it the right way round, and must stop.
- `openspec/specs/server-actions`, `docs/DIAGNOSTICS.md`.
- Principles: one concept is written once, and an instrument that fails beats one that warns.
