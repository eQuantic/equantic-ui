# Proposal

Closes #2835, a User Story.

## Why

The palette offered `Column()`, `Row()` and `Stack()`, the smallest call that compiles, and nothing could be put in them:
an insertion goes into a list the file writes, and the engine refuses to add one to a call that has none. The refusal is
right for a call a person wrote. This call was written by the palette a moment before, so the palette alone could not start
a layout.

## Prior art

- **Flutter** first. Dart's analysis server, whose completion writes a widget's arguments, gives a list `[]` as its value
  (`getDefaultStringParameterValue`), and completes a widget's list argument with it, the caret inside
  (`NamedArgumentSuggestion`): `children: []` is what a person starts from there.
- **.NET MAUI** and **Blazor** have no palette that writes C#. A container in XAML or Razor is an element, whose content is
  empty until something is written in it, so the question does not arise.

What this does differently: nobody types here, so the whole call is written with its lists at once, and which ones they are
is read from the factory's signature, with no list of names.

## What Changes

- **An entry whose factory takes a list of components writes the list, empty**, by its name: `Column(children: [])`,
  `AppBar(Text("AppBar"), actions: [])`. The app's own components are read the same way.
- **A component that requires such a list is offered**, where nothing could be written for it before.
- A list of data, a callback that answers a component and a call a person wrote without a list are as they were.

## Impact

- `src/eQuantic.UI.Design/DesignSession.cs`: the smallest call of a factory.
- No message of the protocol changes.
- `openspec/specs/design-engine`
