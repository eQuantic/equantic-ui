# Proposal

Closes #2499, a Bug under #2498.

## Why

#552 boxes an enum member and a float with their .NET type when C# converts them to `object` or `ValueType`, since the browser holds a member as its key and a float as a number. A value converted to `Enum` or to an interface it implements (`IComparable`, `IFormattable`) stayed the plain value. Measured on `e4d1ea181`, 28 cases executed on both sides: 18 answered otherwise than .NET and 5 were refused by the build. `IFormattable f = Tone.Cool` printed `cool`, `Enum e = Tone.Cool` was every other enum, and `(Tone)c` of an `IComparable c = Tone.Cool` threw, because the unboxing asks for a box and there was none.

## What Changes

- **A member and a float converted to `Enum` or to an interface are boxed** as they are into `object`. Their text, their formats, their equality and hash, a type or constant pattern, a `switch`, an unboxing and `Convert` answer as .NET's do. JSON writes the value it wrote before.
- **`Equals`, `HasFlag` and `CompareTo` on a member held as `Enum` are translated**, where the build refused them (EQ2004). The box says which enum it is, so a flag or a value of another enum is refused in .NET's words.
- **A flag held as `Enum`, handed to a typed member's `HasFlag`**, is asked for its enum the same way.
- **What a pattern does after the type reads the value, not the box**: `c is Tone { } t`, `c is Tone and Tone.Cool`, `c is > Tone.Warm`.
- **What meets a box beside a typed value asks it**: `CompareTo` handed one, `Convert.ToDecimal`, a sort by a key held as `IComparable`.
- **A spread converts its elements** to the collection's element type, which boxes a member into a `List<IComparable>` and makes an int spread into longs a long.
- **A typed call through a generic interface** (`IEquatable<float> q = 0.5f; q.Equals(0.5f)`) compares the value the box holds.
- **`IComparable.CompareTo` stays refused.** A `char` and a `string` of one character are one text in the browser, and .NET orders `'a'` after `'B'` and `"a"` before `"B"`, so any translation would be wrong for one of them with nothing to say so.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `transpiler-expressions`: the requirement "A value held as object keeps the type its answers depend on" covers `Enum` and an interface, and says what `Enum`'s own calls answer.

## Impact

- **`src/eQuantic.UI.Compiler`:** `Boxing` (what a value is boxed into, and which calls read it unboxed), `EnumHasFlagStrategy`, `CompareToStrategy`, `StructuralEqualsStrategy`, `PatternConverter`, `CollectionExpressionStrategy`, and two names in `Eq`. The compiler's surface is a tool's.
- **`src/eQuantic.UI.Runtime`:** `utils/box.ts` (`hasFlag`, `compareTo`), `utils/key-equality.ts`, `utils/decimal.ts`, `eq.ts`.
- **What is not here:** a value boxed through a type parameter, which needs the type argument at run time (#755), and an int and a double of one value, which are one number in the browser.
