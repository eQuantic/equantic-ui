# Proposal

Closes #2676, a Bug under #2498.

## Why

`ArgumentOutOfRangeException.ActualValue` is null in the browser for an exception the runtime throws on .NET's behalf,
while its message ends with `Actual value was -1.` #1273 fixed it for a queue's, a stack's and a linked list's negative
count, by taking the words from the guards' one writer. Twelve more places wrote the same last line by hand:
`SortedSet<T>.CopyTo`, `HashSet<T>.TrimExcess`, `Queue<T>` and `Stack<T>`'s `TrimExcess`, `Stack<T>.CopyTo`,
`LinkedList<T>.CopyTo` past the end, `List<T>.CopyTo`, every text helper `StringBuilder`, `string.Join`, `string.Split`,
`string.Compare` and `Convert` check a range with, and the twins of `UploadPolicy`, `UploadedFile` and `BoxConstraints`.
The value was also JavaScript's text, where .NET writes it in the current culture.

## What Changes

- **One writer**: the guards' `refusedValue` builds the exception from the value itself, so the message and
  `ActualValue` cannot disagree, and every one of the twelve takes it.
- **A guard**: a test reads the runtime's source and refuses the words `Actual value was` anywhere but the module that
  composes an exception's message.

## Capabilities

### Modified Capabilities

- `transpiler-exceptions`: a value the runtime refuses on .NET's behalf is answered by `ActualValue`.
