# Proposal

Closes #2852, a Bug.

## Why

A page that hands null to a `params` parameter of one of the SDK's own types throws JavaScript's `TypeError` before the
method runs. `ThemeValues.Of(null)` crossed as `ThemeValues.of(...null)`, and JavaScript refuses to spread null, where .NET
runs the method and it refuses the null in its own words.

A parameter of the app's own has been the array it is in C# since #1159 and #1192. The SDK's stayed rest parameters,
because its twins are written by hand and one of them may spell it so. That left two shapes for one thing, and the rest
parameter loses more than the null: an array handed whole reached the twin as a copy, and an engine's limit of arguments
stood between a long array and the call.

## What Changes

- **A `params` parameter of the SDK's own is one array too**, in every twin the runtime writes by hand: `ThemeValues.Of` and
  `With`, `FontFamily`, `FileFilter`, `SortWords.Fill` and the methods of `ClassBuilder`. A call that lists elements packs
  them, one that lists none hands an empty array, and an array handed whole, null among them, is passed as it is.
- **.NET's own methods refuse the null as .NET does.** `string.Concat` and `string.Format` spread it too, so a page met a
  `TypeError` where .NET names the parameter. The formatter takes an array handed whole as it is, and `string.Concat` of
  one argument follows the overload C# binds: an `object` is its text, and a sequence's values are written one by one.
- **The class builder's twin has every method its C# has.** Nine were missing, `Placeholder` and `Before` among them, and threw
  where a page called one, and a prefix over a string of several classes went to the first alone.

No page changes, and nothing an app writes in C# is another. A JavaScript caller of the runtime's own hands an array.

## Impact

- Affected specs: `transpiler-bcl`, `transpiler-expressions`, `transpiler-records`.
- Affected code: `BoundArguments`, `ObjectCreationStrategy`, `RuntimeUtilityStrategy`, `StringStaticStrategy`, the runtime's
  `value-types.ts`, `primitive-values.ts`, `theme-slots.ts`, `class-builder.ts` and `format.ts`, and the generator of the
  design system's twin.
