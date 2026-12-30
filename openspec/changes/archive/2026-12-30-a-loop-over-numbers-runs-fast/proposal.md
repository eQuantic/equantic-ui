## Why

Closes #3249, found by the measurement of a game's arithmetic (#3213, `docs/REALTIME3D-PLAN.md`).

The browser runs the C# of a loop over numbers as fast as the same loop written by hand in TypeScript where it only computes. Where
the loop writes an element of a field's array, or a field that holds a number, it took up to four times longer, for the JavaScript
eqc writes and not for what the loop does:

- `_last[c] += v` crossed as a function made and called for each element, because the array is read twice.
- `private double _level;` crossed as a class field with no value, which Chrome's engine starts as `undefined`. Every number written
  to it afterwards was an object of its own.
- `_seed ^= _seed << 13` crossed with a `>>> 0` for each operator, and half of an unsigned number's values are past what an engine
  holds as an integer.
- `block[i] = v` crossed as a call of a function in another module, which Firefox's engine never copies into the loop.

## What Changes

- An expression that is a statement of its own keeps what it reads twice in a constant of a block, with no function.
- A field that starts at a number, a boolean or a null is declared with it, and the constructor writes nothing for it. A type over
  a base whose constructor can reach the derived type's members starts them as before.
- An operand of an unsigned 32-bit `&`, `|`, `^`, `>>` or `>>>`, and of a 32-bit `<<`, is not settled before the operator that
  settles it, and statements that step one `uint` one after another settle it in the last.
- An element of an array of numbers or booleans is written with its position checked where the write stands, and the runtime's
  function called only to refuse it.

No C# changes, and no answer does.
