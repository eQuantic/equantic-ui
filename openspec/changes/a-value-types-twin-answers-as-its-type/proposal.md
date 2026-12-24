# Proposal

Closes #2202 and #2359, two Bugs of #2736.

## Why

A page reads the vocabulary's types through twins written by hand in the runtime, and two things of a twin could differ
from its C# type with nothing said at the build.

- **A member the twin lacks is `undefined`.** eqc compiles the read, because the C# type has the member, and bun strips
  the types of what eqc writes without checking them. A spreadsheet took `CellPadding.Horizontal` from a cell's width,
  compared against `NaN`, and drew a number that did not fit (#2193). Thirty-one members of seventeen types were missing:
  `EdgeInsets.Horizontal`, `CornerRadii.IsZero`, `Transform2D.IsIdentity`, `VectorPaint.Alpha`, `ImageData.ToDataUri()`,
  `Motion.ExitFor()` and `Positioned.AnchorsStart` among them, and the enumerator of a `Row`, a `Grid` and a `Stack`.
- **A twin refused an argument with JavaScript's `RangeError` or `TypeError`.** A page's `catch (ArgumentException)` took
  the refusal on the server and on Photon, and not in the browser, where it went on to the next handler or to the
  component's boundary. Some twins refused nothing: a `Spinner` of 18, a `Vector` of 0, a `LayoutId` with no id.

## What Changes

- **Every public member of a vocabulary type answers in the browser**, or is marked `[ServerOnly]`, and the build then
  refuses the read by name (EQ2010). Five are: `Pattern.Accept`, `OpacityGradient.Accept`, `ArtworkPattern.SizeIn`,
  `Touch.WheelTravel` and `CalendarNames.DayNamesShortFor`, which only a realizer or a host's own code calls. They
  failed in a page before.
- **The runtime's type check holds it.** A generated module names each member on its twin, in the shape C# gives it (a
  value, a method, a delegate a member holds), and `tsc` fails on one the twin lacks. Nothing imports the module, so it
  ships nothing. It takes the place of a test that read the twins' text with patterns, and saw static members alone.
- **A refusal is .NET's exception**: its type, its parameter's name, its actual value and its words.

## Capabilities

### Modified Capabilities

- `transpiler-vocabulary-values`: the members a twin has, and the exceptions it refuses with.

## Impact

- `src/eQuantic.UI.Runtime/src/shared/`: the twins of the value types and of the nodes, and `twin-members.generated.ts`.
- `src/eQuantic.UI.Web.Build/TwinMembersTsGenerator.cs`, and its pin in the web tests.
- `src/eQuantic.UI.Primitives/`: `[ServerOnly]` on five members. No signature changes.
- The refusals of #2359 follow `docs/PRINCIPLES.md`: one type, one answer on every target.

Not here, each with an issue of its own: a vocabulary struct's default (#2837), the text of a vocabulary record (#2838)
and `new PhotonTheme()` (#2839).
