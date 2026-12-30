# A handler is one delegate

## Why

Closes #2984, #3323, #3327, #3329 and #2920.

.NET finds two delegates equal when they run the same method over the same target, or the same handlers in the same order, and `-=` looks
for the handler it takes away by that rule. The browser compares functions by identity, and since #959 the runtime makes one function for a
target and a method of a twin. Five shapes of ordinary C# are written past that rule, with nothing said at build:

- `all -= a + b` takes neither handler away (#2984), and `a + b == a + b` is false (#3323).
- `held -= list.Clear` leaves the handler `held += list.Clear` added, as for any method of .NET's own, an extension's and `base.M` (#3329).
- `Rang -= Solo.Hear` leaves the handler `Rang += Hear` added (#2920).
- `new ScrollView(child) { OnScrolled = Handle }` is bound a second time, so it is another function at every build and its node is lowered
  again, and `OnScrolled = Given()` throws where `Given()` answers null, on a page the server drew (#3327).

In each a handler an app took away goes on being called, and keeps alive what it was made over.

## What Changes

- The runtime keeps one function for a list of handlers, and `-` and `-=` take away the last run of handlers that is the one on the right.
- A method no twin carries is told by its .NET signature, so its delegate is one for a target and a method too.
- A static method is its class's function whether it is named bare or by its class, and `base.M` is one delegate over `this`.
- A handler in an object initializer is written as it is everywhere else.
- The delegate of a value's method is one of its own each time, as .NET boxes the value each time.

Nothing an app writes changes, and no contract's public surface moves. The served runtime's core grows by the tables, and the twins of the
library lose the second bind.
