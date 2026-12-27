# Proposal

Closes #2288, under #2329 (a gesture paints its result as soon as Blazor WebAssembly's).

## Why

A gesture that changes one cell of a page lowered the whole page again. The element tree knew which components kept their
configuration and built none of them, and the lowering then walked every one: 26 ms of a 92 ms sort of a thousand rows
went to markup that came out as it was. A key typed into the code editor paid the same for every line in view.

Two things stood in the way. The browser had no rule for a component whose build did not run, and a page had no way to say
that a row it draws from data is the row it drew before.

## What Changes

- **A component nothing built in since it was lowered stands.** A render that lowers its page takes the markup it had, and
  the reconciler passes over it. What an ancestor writes on it is written on a node of its own, so nothing the last render
  drew is changed under it.
- **A page's own `SetState` builds its own position**, and of what it holds what it made anew or what was marked, as every
  target's engine has it. The browser built every position of the page.
- **`Memo(value, () => …)`** keeps a part of a screen while everything it is drawn from says the same. It is a component of
  the vocabulary, so it works on every target.
- **A `Table` can be told what its rows are**: `rowKey` says what a row is known by, so a sort moves the rows with what
  they hold, and `rowValue` says what it is drawn from, so an edit of one cell draws one row.
- **The code editor draws the line a key was typed in**, and no other row and no number. Each is a `Memo` of what it says.

Reaches the runtime, the vocabulary, the `Table` and the code block. An app upgrades by building again. The benchmark's grid tells its
table its rows. The rules followed are the product principle and "every component is composed" of `docs/PRINCIPLES.md`.
