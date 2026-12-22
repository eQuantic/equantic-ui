# Proposal

Closes #2651, a Bug under #2498.

## Why

`var g = new int[2, 3]; g[0, 1] = 5;` built without a word and threw in the browser. The array was written by its first
size alone, `new Array(2).fill(0)`, and its element as `g[0][1]`, so the write reached into a number. The forms with
values made an array of arrays, whose `Length` was the rows' and whose `foreach` handed a row.

Measured on main at `08c624092`, of 118 expressions over a rectangular array, 82 answered otherwise than .NET or threw.
What was right was mostly a read of a form with values.

- **Creation with sizes.** Every write threw, and so did every read of a second index over an array of a reference type.
- **`Length`, `foreach`, LINQ and a spread.** They saw the rows.
- **An index out of a dimension** answered undefined where .NET throws `IndexOutOfRangeException`.
- **A type test.** `o is int[,]`, `o is int[]` and `o as int[]` failed the build with EQ2004, which is right, under a
  message about a package: it named an assembly with no name and offered to reference the project it comes from.
- **Crossing.** `System.Text.Json` refuses the type, so a page's field of it was left out of the document, and a Server
  Action could neither take nor answer one.

## Prior art

- **Flutter.** Dart has no rectangular array. A grid there is a list of lists, or one flat list the code indexes itself,
  so it gives no shape to copy.
- **Blazor and .NET MAUI.** Both run .NET itself, which holds one block of elements with the length of each dimension.
  Neither crosses one in JSON: `System.Text.Json` has no form for it, and an app writes its own converter.
- **H5**, which writes C# as JavaScript too, holds one flat JavaScript array with its sizes on a property of it, the
  last dimension moving fastest, and checks each index against its own dimension.

The flat form is .NET's own and H5's, and this takes it. Where this differs from H5, the array is a class and not a
JavaScript array with a property added: a flat array would pass for a list wherever the compiler writes a list's
members, and `g[1]` would answer an element C# has no way to ask for.

## What Changes

- **The runtime holds a rectangular array as one class**, `RectangularArray`: the length of each dimension, and the
  elements in the order .NET enumerates them.
- **The compiler creates, reads and writes one through that class**, whatever its rank: by sizes, each element its
  type's default and a struct's each its own, or by values. An element is a place, so an assignment, a compound one, a
  step, `??=`, a deconstruction's target, a `ref` and an `out` all reach it, its indexes evaluated once.
- **`Length`, `Rank`, `GetLength`, `GetLowerBound`, `GetUpperBound`, `foreach`, LINQ and `Array.Clear` of the whole
  array** answer as .NET's.
- **It crosses**, as `{"lengths":[2,3],"items":[…]}`, to a page's field, and to and from a Server Action. What a browser
  sends is refused where the lengths are not the type's rank, cannot be created, or do not count the elements sent.
- **What has no form is refused with EQ2004**, saying what to write: the other statics of `Array` over one, `Array.Clear`
  of a value typed `Array`, which says neither the rank nor what an element starts as, and a type test of an array of any
  rank, whose refusal says why in place of naming a package.

Refusing the whole type was the other way the issue allows. It was not taken: a board, a grid or a matrix is ordinary
C#, the class is small, and the flat form gives every answer .NET gives.

Rows of arrays were the other wire. They lose the columns of an array with no row, `new int[0, 3]`, and would have to be
checked for rows of one length on the way in.

**An app may meet one break.** `Array.Clear` of a value typed `Array` built before, and took every element out of the array
where .NET keeps its length and empties each one. It fails the build now, and clears by a variable of the array's own
type or by a cast to it. A type test of an array failed the build before, and only what its refusal says changes.

Not changed: `Array.Clear` of an array of one dimension by its own type, which is #2666.

## Impact

- `src/eQuantic.UI.Runtime/src/utils/rectangular-array.ts` (new), `eq.ts`, `utils/hydrate.ts`. The served runtime grows
  by what the class weighs.
- `src/eQuantic.UI.Compiler/CodeGen`: `RectangularArrayStrategy` (new), `Place`, `ElementAccessStrategy`,
  `ArrayCreationStrategy`, `ArrayStaticStrategy`, `InvocationStrategy`, `ValueCopies`, `LinqSource`, `PatternConverter`,
  `HydrationSpec`, `TypeScriptEmitter`.
- `src/eQuantic.UI.Server/Json/EqJson.cs`: the converter.
- `openspec/specs`: `transpiler-expressions`, `transpiler-bcl`, `hydration-contract` and `server-actions`, one
  requirement each, and a second one in `transpiler-expressions` for the type test.
