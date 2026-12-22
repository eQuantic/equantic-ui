# Proposal

Closes #1989, a Bug under #1587.

## Why

A page that builds a vocabulary record with a target-typed `new(...)` hydrated into a `ReferenceError`. On the
dashboard sample, `new RadialOpacityGradient(new(0.7f, 0.35f), …, [new(0.35f, 1), new(0.76f, 0)])` wrote the stop's
type by name and imported nothing, and the page stopped at `ReferenceError: MaskStop is not defined` while the server's
HTML was right. Reproduced on main with the vocabulary's own records: a `Point` built as an argument in a page's tree, and
a `TextRun` built in a collection expression a `Text`'s `Spans` takes, each written by its name with no import.

The import of a runtime twin came from a scan of the syntax by name, and a target-typed `new(...)` holds no name.

## What Changes

- **A construction registers what it builds.** Every construction that writes a twin's name registers the type
  (`RegisterIntroduced`), which sends its import to the runtime or to its sibling module, as a reduced extension's home
  and a nested type's twin always did. A target-typed `new(...)`, as an argument or a collection's element, imports
  what it builds.

Nothing an app writes moves. A module gains an import it was missing; no other text moves. No public or developer surface
moves.

## Impact

- `src/eQuantic.UI.Compiler`: `ObjectCreationStrategy`.
- `tests/eQuantic.UI.Compiler.Tests/ReferencedProjects/ATargetTypedConstructionImportsItsTypeTests`.
- `openspec/specs/module-imports`: a requirement for the type a construction builds.
