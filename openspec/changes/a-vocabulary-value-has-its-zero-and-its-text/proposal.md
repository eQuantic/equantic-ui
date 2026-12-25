# Proposal

Closes #2837 and #2838, two Bugs of #2901, both found while #2202 gave the vocabulary's twins their members.

## Why

A page reads the vocabulary's types through twins written by hand in the runtime, and a twin had no answer for two things
C# gives every value.

- **A struct's zero.** `default(TypeStyle)`, an array's element, a field with no initializer and `new Transform2D()` are the
  struct with every member at zero in .NET. In the browser they were `undefined`, whose first member read threw, or whatever
  the twin's bare constructor makes: `new Transform2D().ScaleX` was 1, where .NET answers 0. Fifteen structs said that
  their bare constructor is the zero (`[ZeroConstructs]`), and the others said nothing, so the next one said nothing too.
- **A record's text.** `new Point(1, 2.5f).ToString()`, `$"{point}"` and `"" + point` are `Point { X = 1, Y = 2.5 }` in .NET,
  which the C# compiler writes for every record. In the browser each was `[object Object]`, and so was the vocabulary's
  record inside one of the app's own.

## What Changes

- **Every vocabulary struct a page may hold has its zero in the browser**, a `$zero()` on its twin, as the structs eqc writes
  carry one. `default`, an array's elements, a field and a property left unset, an optional parameter left out and
  `new T()` of a struct with no such constructor of its own all take it.
- **Every vocabulary record a page may hold writes .NET's text**: its members in .NET's order, the ones it derives among them
  (`Rect.Right`), a number in the page's culture, a `[Flags]` enum's names, a list's type name.
- **`[ZeroConstructs]` goes.** It is a public attribute of the contract that only the SDK's own structs carried. An app has
  nothing to write in its place: a struct of the app's own always had its zero.
- **A test over the vocabulary holds both.** A struct added with no zero, and a record whose twin writes another text, fail
  by name. The two types no page holds, `VectorSegment` and `SystemSettings`, are listed with why.
- **A box's zero has no edge.** `default(BoxStyle).BorderSides` is `None`, as in .NET, where `new BoxStyle()` has all four.
- **`FrameTick` is said to be data in the browser** (`[TwinIsData]`), which is what the frame clock hands over there.

## Capabilities

### Modified Capabilities

- `transpiler-vocabulary-values`: the zero and the text of a vocabulary value.
- `transpiler-classes`: a member and a field of a vocabulary struct start as its zero.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen/Strategies/`: `DefaultValue` asks every struct's twin for its zero, and a construction
  through C#'s implicit constructor is that zero.
- `src/eQuantic.UI.Runtime/src/shared/`: `$zero()` on the twins of the structs, `value-twins.ts`, which registers a twin's
  hash and text together, and `record-text.generated.ts`.
- `src/eQuantic.UI.Web.Build/RecordTextTsGenerator.cs`, and its pin in the web tests.
- `src/eQuantic.UI.Primitives/`: `ZeroConstructsAttribute` removed, which is the change's one break.
- The rule of `docs/PRINCIPLES.md` it follows: one type, one answer on every target.
- Photon is untouched: it runs the C# itself.

Not here: a list's text names the array type a page writes the list as, and one a page holds as a `List<T>` prints that
type's name in .NET, which the browser cannot tell from an array.
