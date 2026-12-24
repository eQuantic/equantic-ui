# Proposal

Closes #2202 and #2359, two Bugs of #2736.

## Why

A page reads the vocabulary's types through twins written by hand in the runtime, and two things of a twin could differ
from its C# type with nothing said at the build.

- **A member the twin lacks is `undefined`.** eqc compiles the read, because the C# type has the member, and bun strips
  the types of what eqc writes without checking them. A spreadsheet took `CellPadding.Horizontal` from a cell's width,
  compared against `NaN`, and drew a number that did not fit (#2193). Thirty-one members of seventeen types were missing:
  `EdgeInsets.Horizontal`, `CornerRadii.IsZero`, `Transform2D.IsIdentity`, `VectorPaint.Alpha`, `ImageData.ToDataUri()`,
  `Motion.ExitFor()` and `Positioned.AnchorsStart` among them, and the enumerator of a `Row` and a `Grid`.
- **A member nothing had set was `undefined` too**, where C# gives the type's default: `GridSpan` of every node, the
  width and the height of a box, a row, a grid and a stack, a box's `BorderColor` and `Cursor`, the `CornerRadius` of an
  image, a camera's preview and a frame, and `SafeArea.Extra`.
- **What an initializer set on a value was dropped, or landed in the wrong member.** `new CornerRadii(20) { TopLeft = 0 }`
  passed the initializer as one more argument, so `TopLeft` stayed 20 and `TopRight` was an object. Thirty-six types are
  built from their arguments, `Size`, `EdgeInsets`, `Point` and `ColorToken` among them.
- **A twin refused an argument with JavaScript's `RangeError` or `TypeError`.** A page's `catch (ArgumentException)` took
  the refusal on the server and on Photon, and not in the browser, where it went on to the next handler or to the
  component's boundary. Some twins refused nothing: a `Spinner` of 18, a `Vector` of 0, a `LayoutId` with no id. A copy
  made with `with` was never refused, and neither was an argument whose member an object initializer set again.

## What Changes

- **Every public member of a vocabulary type answers in the browser**, or is marked `[ServerOnly]`, and the build then
  refuses the read by name (EQ2010). Five are: `Pattern.Accept`, `OpacityGradient.Accept`, `ArtworkPattern.SizeIn`,
  `Touch.WheelTravel` and `CalendarNames.DayNamesShortFor`, which only a realizer or a host's own code calls. They
  failed in a page before.
- **The runtime's type check holds it.** A generated module names each member on its twin, in the shape C# gives it (a
  value, a method, a delegate a member holds), and `tsc` fails on one the twin lacks, or may leave undefined where C#
  never holds null. Nothing imports the module, so it
  ships nothing. It takes the place of a test that read the twins' text with patterns, and saw static members alone.
- **A member holds C#'s default** until something sets it.
- **An initializer is laid over the built value**, as `with` is, and a twin built from its arguments takes no config.
- **A refusal is .NET's exception**: its type, its parameter's name, its actual value and its words. A twin states what
  its members refuse once (`$settle`), and the constructor, an object initializer and `with` each run it.
- **What a device hands a page is the C# value.** A photograph picked and a frame captured are an `ImageData`, whose
  `ToDataUri()` a page calls, where they were an object with its fields.

## Capabilities

### Modified Capabilities

- `transpiler-vocabulary-values`: the members a twin has, and the exceptions it refuses with.

## Impact

- `src/eQuantic.UI.Runtime/src/shared/`: the twins of the value types and of the nodes, and `twin-members.generated.ts`.
- `src/eQuantic.UI.Web.Build/TwinMembersTsGenerator.cs`, and its pin in the web tests.
- `src/eQuantic.UI.Primitives/`: `[ServerOnly]` on five members. No signature changes.
- The refusals of #2359 follow `docs/PRINCIPLES.md`: one type, one answer on every target.

Not here, each with an issue of its own: a vocabulary struct's default (#2837), the text of a vocabulary record (#2838),
`new PhotonTheme()` (#2839) and a null handed to a `params` parameter (#2852).
