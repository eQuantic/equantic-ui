## Why

Closes #3001, a Bug under #2901. A page loads a cell's value on the server, `SheetValue.FromText("kept")`, and draws its
text. The server writes `kept`. The browser's first build writes nothing, and the same value made there does not equal it,
though its `Kind` still says it is a text. It is the same in a list, inside a step of a sheet and in what a Server Action
answers.

`SheetValue` kept its text in a private field, and `Text` was computed from it. The wire carries `text`, and the browser's
twin had no way to take it. #2948 asks this of every class of the contract. It says of a struct and of a record that they are
data and asks nothing more, so it could not see this one.

## What Changes

- `SheetValue.Text` is a property with a store of its own and a private setter, which is how a value that crossed gets its
  text back. A value with no text keeps none, so `default(SheetValue)` is still `SheetValue.Empty` on both sides.
- A guard reads every public struct and record of the contract's assemblies, as the one for classes does. It fails on one that
  keeps something no name of the wire fills, and lists the few that do with what brings each back, or why no page loads it. It found no other one that
  loses what it keeps.

Nothing an app writes changes, and the public surface does not move.

## Capabilities

### Modified Capabilities

- `hydration-contract`: a struct and a record of the SDK's show all they keep, so one the server loaded is the same value in
  the browser.

## Impact

- `src/eQuantic.UI.Sheet`: `SheetValue`, and its twin in the served runtime's spreadsheet module.
- Photon runs the same C# with no wire between, and does not change.
- Follows the rule that a guard fails rather than warns (docs/PRINCIPLES.md).
