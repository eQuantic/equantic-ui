# Proposal

Closes #2147, a slice of #2122.

## Why

A text, an image and the status components could only be given part of their knobs through an object initializer.
A screen wrote `new Text("Draft") { Italic = true }`, `new Image(src, w, h) { FocalPoint = … }` or
`new Badge { Dot = true }`, against the rule that trees are written with factories, because the factories took none of
those knobs. `factory-knobs.baseline.txt` listed 18 of them in this family. A factory parameter added after the
prerelease label goes would be a removal that `EqStableVersionRemovesNoContractMember` refuses until 2.0, so the family
takes its final shape before 1.0.

## What Changes

- **Each knob is an optional constructor parameter, after the ones the constructor had, and the factory mirrors it**,
  the shape Edgar settled for every slice of #2122 on 2026-12-09: `Text`'s `italic`, `excludeFromSemantics`, `spans`,
  `gradient` and `transition`, `Image`'s `darkSource`, `cornerRadius`, `focalPoint` and `zoom`, `Avatar`'s
  `imageSource` and `status`, `Badge`'s `neutral`, `dot` and `ring`, `EmptyState`'s `action` and `secondaryAction`,
  `Markdown`'s `style` and `PageIndicator`'s `variant`. Each property loses its `init`, and nothing is kept beside the
  new shape. A positional call compiles unchanged.
- **An image checks its focal point and its zoom in its constructor**, where its init accessors checked them, and the
  refusal names the argument, `focalPoint` or `zoom`. A focal point left out is the centre.
- **Every call site moves off the initializer**: the components, the samples, the tests, the transpiler's fixtures and
  the runtime's specs pass the knobs by name.
- **The vocabulary's `Text` and `Image` take them positionally, in the C# order.** `Text` keeps its config object for
  hand-written runtime code. The transpiled twins are written again.
- **The 18 lines leave `factory-knobs.baseline.txt`**, which the regenerator only shrinks.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Impact

- `eQuantic.UI.Primitives`: `Text`'s and `Image`'s constructors and properties (a contract break, in preview).
- `eQuantic.UI.Components`: `Avatar`, `Badge`, `EmptyState`, `Markdown` and `PageIndicator`, and the `Text`, `Image`,
  `Avatar`, `Badge`, `EmptyState`, `Markdown` and `PageIndicator` factories.
- `eQuantic.UI.Runtime`: the vocabulary's `Text` and `Image`, the regenerated twins and the specs that build them.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt`.
- The wiki's Image, Components and Upgrading pages. `openspec/specs/component-factories`.
