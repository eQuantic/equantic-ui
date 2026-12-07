# Proposal

Closes #2074, a Bug under #2069.

## Why

`Shortcut.FocusScoped` and `Shortcut.Enabled` were init-only properties, and the `UI.Shortcut` factory had no
parameter for either. A screen that wanted a focus-scoped chord wrote `new Shortcut(…) { FocusScoped = true }`, which
goes against the authoring rule that trees are written with factories. `TreeView`, `CodeEditor`, `CodeDiff` and the
pickers set them the same way inside the SDK.

The factory contract's test did not catch it because it allowed a factory tail of optional parameters over init-only
properties, but never required an init knob to be reachable. Measured over every factory surface, 163 knobs could only
be set through an initializer, Shortcut's two among them.

## What Changes

- **A shortcut's focus scope and enabled are constructor arguments**, `focusScoped` and `enabled`, and the `Shortcut`
  factory mirrors them. The properties lose their init accessors: no member is kept beside the new shape.
- **Every init-only knob a factory's type takes is reached by its factory**, a rule of the factory contract's test. The
  161 knobs no factory reached when the rule arrived are a baseline that may only shrink, drained by #2122.

## Impact

- `eQuantic.UI.Primitives`: `Shortcut`'s constructor and properties (a contract break, in preview).
- `eQuantic.UI.Components`: the `Shortcut` factory, and the components that set either knob.
- `eQuantic.UI.Runtime`: the vocabulary's `Shortcut` and the regenerated twins.
- `tests/eQuantic.UI.Web.Tests`: `UiFactoryConformanceTests` and `Coverage/factory-knobs.baseline.txt`.
- The wiki's Components and Upgrading pages. `openspec/specs/component-factories`.
