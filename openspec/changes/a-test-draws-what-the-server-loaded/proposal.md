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
- **What a component is handed is read off its type.** eqc reads it from the source and writes it on the twin
  (`$handed`). A test's component is an object, built with no eqc, so its captured parameters, the members other code can
  set and the private fields a constructor may have filled are what it was handed. A private field no constructor can have
  filled, a time or a focus node none of them takes, is the component's own.
- **The server is as it was.** It builds nothing once a page's rounds have settled, and its host keeps none of this.

One thing the type cannot say: a private field that starts from a number drawn at random, in a component whose
constructor takes an argument, counts as handed, where eqc sees nobody handed it.

No public member changes. The change is in `eQuantic.UI.Web` (`LoadedData`, `LoadedClaim`, `HandedValues`,
`ContentText`), beside the rounds the server and the tester share, and an app writes nothing for it.

## Capabilities

### Modified Capabilities

- `component-testing`: a page a test changes keeps what it loaded, as the browser keeps it.

## Impact

A test that asserted the defaults after a tap now reads what the page loaded. It rests on "ask how Flutter solves it" and
on "one concept is written once" (`docs/PRINCIPLES.md`): the rounds stay one, and the rule is the requirement the runtime
is held to.
