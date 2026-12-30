## Prior art

**Flutter** compiles Dart to JavaScript with dart2js, which meets the same three questions. Read in `dart-lang/sdk`, `pkg/compiler`:

- *An element's position.* `visitBoundsCheck` (`lib/src/ssa/codegen.dart`) writes the comparison into the function that writes the
  element, `if (!(i >= 0 && i < a.length)) …`, and calls a shared function only to throw. What the array and the index are read
  through is a local of the function, never a function of its own.
- *An unsigned result.* A bit operation carries `requiresUintConversion`, and only one that needs it writes `>>> 0`.
- *A field.* The constructor writes every field's constant, `this.a = this.b = 0`, and no class field is declared, so no field is
  ever `undefined`. A setter of the field's name does not exist in its output, since dart2js renames.

**Blazor** runs the C# as WebAssembly, where a double field is eight bytes of memory and a position is checked by the .NET runtime:
there is no JavaScript to shape. **.NET MAUI** runs machine code.

What we take is dart2js's answer in the terms of this compiler: what is read twice is a constant beside the statement, the check
stands where the element is written, and a run settles once. What we do differently is the field. A twin is a class an app's
TypeScript and a debugger read, its members keep their names, and an accessor of a field's name is legal C# here, so the field stays
a class field defined on the instance and takes its constant there.

## Decisions

**The writer decides, not each strategy.** A template already says which parts it keeps, and `JsExprWriter` writes the function that
keeps them. The statement writer asks the same code for the same parts and writes `{ const $0 = this._last; … }`. So every strategy
that keeps a part gains it, a dictionary's entry and a map's as an array's element, and none changes.

*Beside it: reading a field again in place of keeping it.* `this._last[c] = this._last[…] + v` needs no name at all, and was measured
at the same time. It needs a rule about which reads nobody can observe, one more thing a strategy can get wrong, and it is longer
than the constant wherever the field is read three times.

**The block takes names no part has.** `const $0 = $0.next()` reads the constant itself, where a function's argument reads the name
outside. A value with a template of its own, `_last[0] = spares.Sum()`, has that template's `$0` in it, so the block's names are
chosen after its parts are written.

**Only a constant is declared on the field.** A class field's initializer runs where the constructor's write of it ran, right after
`super()` or at the start, but in the class's scope and not the constructor's, where a parameter is read. A number, a boolean and a
null read nothing. A type whose base's constructor can reach its members is handed its starts before that constructor runs
(`HandedStarts`), and a component over a base of its own keeps what the base wrote: both stay as they were, since a class field is
defined after `super()` returns, over what was written.

**The operand is unsettled in one place.** `IntegerWidth.Unsettled` strips `>>> 0` and `| 0` from an operand of the 32-bit operators,
which read the low 32 bits of whatever they are given (ECMA-262, *NumberBitwiseOp* and the shifts: `ToInt32` of both, `ToUint32` for
`>>>`). Every other operator reads the number, and its operands stay settled. A signed `&`, `|`, `^` or `>>` crosses as JavaScript's
own with its operands as they are: an `int` settled is an integer to an engine, and costs nothing.

**Between statements, the C# decides.** `s ^= s << 13; s ^= s >> 17; s ^= s << 5;` is one run in three statements. `SettledRun` leaves
the settling to the next statement where both write the same field, local or parameter and the next one is made of literals, locals and
that variable under 32-bit operators alone, so nothing between the two can read the number, refuse, or run code. A property is out,
since its setter is handed the value. The variable is reached by its name, or as a field of `this` or of a name: `Next().Seed = …` twice
is written with one text and may be two objects, the first of which would keep a number nothing settles. A debugger stopped between the two shows the number with its sign.

**The position is checked in the write.** `$0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2` is dart2js's
answer as an expression: the comparison is the loop's own, and the shared function runs to refuse, with the exception and the message
it always gave. A null array has no length to compare with (`?.`), so it goes to that function too and is refused in .NET's words, and
not in the engine's, which each browser words its own way. C# checks a plain write once its value ran, so the value is a constant before it (`JsTemplate.PartsFirst`), and a
compound checks where it reads the element, as before. Three limits:

- *A number or a boolean.* Any other element costs more than the call, a value kept in a constant loses the type TypeScript gave it
  from the array, and each write in place is longer than the call.
- *An `int` or a `uint`.* A `long`'s position is a BigInt, which the runtime's function makes a number.
- *A statement.* A write whose value is read would need the function around it that this change removes.

*Beside it: a faster function in the runtime, a name for it in each module, and a copy of it in each module.* The first two still
leave Firefox a call into another module, and were as slow there as before. The third is as fast, and gives every module that writes an
array a function of its own.

## Risks

- A statement's text changes in every module with a kept part, so the component pins move in that shape. The conformance suite runs
  both sides over every place the old and the new shape could differ.
