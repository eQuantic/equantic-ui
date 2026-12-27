# Proposal

Closes #2148, a slice of #2122.

## Why

A navigation rail's place for its destinations, a language switch's size, shape and callback, the width of a sheet's
status bar and a web frame's two sizes could only be given through an object initializer. A screen wrote
`new CultureSwitcher(languages) { Shape = CultureSwitcherShape.Menu }`, against the rule that trees are written with
factories. `factory-knobs.baseline.txt` listed seven knobs of this family. The `WebFrame` factory reached four more only
through a tail that set them after `new`, which kept the initializer as a second door to the same knob (#2349), and its
own words said why the two sizes were left out: a tail's default is written in the factory's signature, and C# has no
constant for "fill the room". A factory parameter added after the prerelease label goes would be a removal that
`EqStableVersionRemovesNoContractMember` refuses until 2.0, so the family takes its final shape before 1.0.

## What Changes

- **Each knob is an optional constructor parameter, after the ones the constructor had, and the factory mirrors it**,
  the shape Edgar settled for every slice of #2122 on 2026-12-09: `NavigationRail`'s `alignment`, `CultureSwitcher`'s
  `size`, `shape` and `onChanged`, `StatusBar`'s `width`, and `WebFrame`'s `sandbox`, `cornerRadius`, `onMessage`,
  `post`, `width` and `height`. Each property loses its `init`, and nothing is kept beside the new shape. A positional
  call of a constructor compiles unchanged.
- **A size that fills unless told is a `SizeValue?`**, as `TreeView`'s width already is: null is the room the parent
  gives, so the factory and the constructor hand back the same frame, and a hug is still said by name.
- **The `WebFrame` factory's tail goes**: what it set after `new` is the constructor's now, in the order the factory had.
- **Every call site moves off the initializer**: the two samples and the tests pass the knobs by name.
- **The vocabulary's `WebFrame` takes them positionally, in the C# order**, and its config object keeps only the node's
  own settings. The transpiled twins are written again.
- **Seven lines leave `factory-knobs.baseline.txt`**, which the regenerator only shrinks. `AppBar`, the fifth type of the
  slice, already takes every knob through its constructor (#2157, #2944).

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Impact

- `eQuantic.UI.Primitives`: `WebFrame`'s constructor and properties (a contract break, in preview).
- `eQuantic.UI.Components`: `NavigationRail`, `CultureSwitcher`, their factories and the `WebFrame` factory.
- `eQuantic.UI.Spreadsheets`: `StatusBar` and its factory.
- `eQuantic.UI.Runtime`: the vocabulary's `WebFrame`, the regenerated twins and the specs that build them.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt`.
- The wiki's Upgrading page. `openspec/specs/component-factories`.
