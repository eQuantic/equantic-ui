# Proposal

Closes #2726, a Bug under #2498.

## Why

`ComponentTester.PumpPageAsync` loads a page's server data and draws it, and the first `Pump()` after a tap drew every
stateless component that had loaded with its defaults: its page built again and handed the position a fresh instance, and
nothing gave the new one what the old one held. The browser gives it: what the server loaded stays with its component
(`hydration-contract`, #2677). So a test of a page that works failed, and a test that passed described a screen nobody
sees.

## Prior art

- **Flutter** (`packages/flutter_test/lib/src/widget_tester.dart`, `packages/flutter/lib/src/widgets/framework.dart`). A
  test pumps the same `BuildOwner` and the same elements an app runs, so whatever a `State` loaded is held by its element
  in both. The tester has no rule of its own to keep in step.
- **Blazor**. A rendered component keeps its instance through its parent's renders, in a test's renderer as in the
  browser's, and what `PersistentComponentState` restored is in its fields.
- **.NET MAUI** has no tester of components, and a page holds its own state.
- **What we do.** The tester already draws through the vocabulary's live owner, as Flutter's does, and a component with
  state keeps its instance there. A stateless one has none to keep, and in the browser a rule of the runtime puts its data
  back. The tester follows that rule, scenario by scenario, from the same requirement.

## What Changes

- **A page a test changes keeps what it loaded.** Once its rounds have settled, the element that holds a component's data
  puts it on every fresh instance built there, wherever a key moves the element. A component handed what another one was
  loaded with takes that one's data, and an argument the page hands it another value for is the page's. One nothing was
  loaded for has its defaults.
- **The build names what a component is handed.** Only the source says it: eqc reads it there and writes it on the twin
  (`$handed`), and a component test has the component and not its source. The generator that writes the hydration manifest
  now writes the same list beside it, by the same rule: the files that hold it move to `src/Shared` and are linked into
  both. The tester reads it from the assembly of the component under test. The list ends where the app's own source does,
  as the rest of the manifest does: a build hands the generator a referenced project with no source, and an IDE hands it
  with one, so reading on made two manifests of one app.
- **Content is told by what it holds.** A page makes a text, a button or a component of its own anew on every build, so an
  argument that holds one is told by its text, as the browser tells it. Told by its instance, a section around content
  that closed and opened again lost its data in a test and kept it in the browser.
  A class of the SDK's that is what it holds and no node, a sliver of a scroll view or the document of a code block, says
  so with an attribute, and a guard makes every node of the catalog twice and compares. A query is told by its items: eqc
  writes one as an array, so items are what the browser compares.
- **What the page's data cannot carry stays with its instance.** A list of labels with their handlers that a component
  makes in its constructor belongs to the component on the page. Put on the next instance as loaded data, a press ran the
  first one's handler, over the first one's arguments. The rule is the server's writer, which leaves such a value out.
- **A panel with state is handed what its page handed it last.** It stays the first instance while its page loads, and the
  title it was made with was the page's before the page had loaded one.
- **A component a test declares for itself** is built with no generator of the SDK's, so nothing says where its values came
  from. All of them count as handed, as eqc counts what it cannot read, and what the page hands wins.
- **The server is as it was.** It builds nothing once a page's rounds have settled, and its host keeps none of this.

The first version read it off the type instead: the captured parameters, the members other code can set, and the private
fields a constructor may have filled, a time left out. It was wrong wherever the source says more than a type does. A title
a property trims into a field, with no constructor that takes one, and a date made from a number lost the page's new
argument to the old one, in silence.

Two public types are new, and an app writes neither: `HandedMemberAttribute`, which the generator writes, as
`HydratedMemberAttribute` beside it, and `ToldByWhatItHoldsAttribute`, on classes of the SDK's own. The rest is in `eQuantic.UI.Web` (`LoadedData`, `LoadedClaim`, `HandedValues`,
`ComponentFields`, `ContentText`, `ContentCopy`, `Uncarried`), beside the rounds the server and the tester share.

## Capabilities

### Modified Capabilities

- `component-testing`: a page a test changes keeps what it loaded, as the browser keeps it.
- `hydration-contract`: the manifest names what a component's parent hands it.

## Impact

A test that asserted the defaults after a tap now reads what the page loaded. It rests on "ask how Flutter solves it" and
on "one concept is written once" (`docs/PRINCIPLES.md`): the rounds stay one, and the rule is the requirement the runtime
is held to, and what a parent hands is one rule, written for the browser and for a test.
