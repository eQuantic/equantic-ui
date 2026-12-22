# Proposal

Closes #2561 and #2563, two Bugs under #2498, found while the cases of #2464 were written.

## Why

Three spellings of C# were written as something the browser cannot run, or runs as something else, and the build said
nothing.

- **`pair.Deconstruct(out var a, out var b)` over a record** (#2561). The compiler writes that method, so the record's
  twin carries none: the module called a function that is not there. Where the record also declares a `Deconstruct` of its
  own with other parts, the module called that one, and the variables were left with no value.
- **A method of the SDK's with outs, called from an app** (#2561). `SheetReference.TryParse(text, rows, cols, out var
  range)` and `CodeDocument.Replace(range, text, out var caret)` answer, on their twins, the object that carries the
  value and the outs. The app's module read neither: `TryParse` was that object, which is always true, and `range` was
  never assigned.
- **`Func<int, int> pick = Pick<int>;`** (#2563). A generic method's group written bare was read as the name of a type,
  and written `Pick`, which no module declares. An instance's generic method had the same defect.

## What Changes

- An explicit call of a record's own `Deconstruct` reads the record's members, as `var (a, b) = pair` does, into the outs
  as they are written: named, discarded, declared or existing. The record is taken first, then the place each out names,
  in the order they are written, and the parts are read and assigned after them, in the record's order, as the method the
  compiler writes does.
- A call of a method of the SDK's that has outs unwraps what its twin hands back, as a call of the app's own does.
- A generic method's group written with its type arguments goes where its plain name goes.
- The group of a record's own `Deconstruct` is refused with EQ2004, as every other group that has no function to be.

No public surface moves.

## Capabilities

### Modified Capabilities

- `transpiler-expressions`: an explicit `Deconstruct`, a call of the SDK's own methods with outs, and a bare generic group.
