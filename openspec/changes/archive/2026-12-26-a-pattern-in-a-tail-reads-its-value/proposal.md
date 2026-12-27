# A pattern in a tail reads its value

## Why

`xs?.Any(x => x is { Length: 1 })` threw a `ReferenceError` in the browser, and the build said nothing (#3061). A property
pattern reads a member through a member access eqc builds, on a node that stands for the value tested. The value of that
node was left in the module's cache of translations. Since #3017 the cache is not read while the tail of a `?.` is
converted, for a node that is none of the app's C#, since a translation made there holds only there. So the node was
written by its name, `$pattern`, which nothing declares.

The node's value is no translation of the app's C#: it is what the node is, whatever is being converted around it.

## Prior art

Flutter, Blazor and .NET MAUI compile no C# pattern to JavaScript. Roslyn's own lowering has nodes that stand for a value
(`BoundValuePlaceholder`) and looks their replacement up by the node. This does the same over the syntax eqc converts.

## What Changes

- A node eqc builds to stand for a value carries a mark, and its value is found by the mark, before anything held around it
  and before any strategy.
- Its name is one JavaScript refuses, so a value that is lost again stops the bundle, in place of a page that throws.

## Impact

- Spec: `transpiler-expressions`, "A property pattern reads its member as a member access reads it", modified.
- Code: `Placeholders`, new, `ConversionContext`, `CSharpToJsConverter` and `PatternConverter`.
- No release holds the defect: it came with #3017, after 0.3.0-preview.2.
