# Proposal

Closes #2942 and #2943, two Bugs under #2901.

## Why

A list a component that loads on the server holds belonged to nobody in particular once the page hydrated:

- **The list its page handed it became a copy** (#2942). The document carries every member the component's code in the
  browser reads, its arguments included, and what the document carried was written over the argument its parent had just
  handed. What the component added to the list never reached the page that drew it, and what the page changed in place
  never reached the component. In .NET, and in a component that loads nothing, both hold one object.
- **The list the server loaded was shared** (#2943). The document keeps what was loaded for a component that leaves and
  comes back (#2677), and a list with nothing to convert, a `List<string>` say, was landed as the document's own array.
  What the first instance did to it was what the next one showed.

## Prior art

- **Flutter** has no server render, so nothing crosses. A `State` reads its widget's own object through `widget`
  (`packages/flutter/lib/src/widgets/framework.dart`), the one the parent made, and what it loads is a field of its own.
- **Blazor** (`src/Components/Components/src/PersistentState`, v10.0.0). A property says itself that it is persisted,
  with `[PersistentState]`, which is a cascading value and never the `[Parameter]` a parent hands. So an argument is the
  parent's object on both sides. `PersistentValueProviderComponentSubscription.RestoreProperty` reads the value out of
  its JSON for the instance that asks, so no two hold one object.
- **.NET MAUI** has no server render.
- **What we do.** Both keep a parent's object the parent's, and give each instance a loaded value of its own, and so do
  we now. Neither has our middle case, because in neither can what loads write into an argument and have it cross: a
  prefetch may fill the list it was handed, and what it added is what the server drew. An app writes nothing to say
  which: the browser tells it from the data.

## What Changes

- **An argument that is an object stays the parent's** where the server left it as it was handed. The document's copy
  lands only where it says something else, which is what the prefetch made of it. The page's object is read by the
  members the document names, against the document's own text, once for each argument of what an element took. Comparing
  it with the value rebuilt from that text replaced the page's object wherever a class holds more than it writes: a
  member computed from a private field is another one after the rebuild, or throws.
- **An object both changed since is still the same argument.** A component that packed into its page's list, left and came
  back is handed the list it was handed, whatever the list says now, so it finds what was loaded for it.
- **What lands is the instance's own.** Each one that takes an entry gets a new list, dictionary or set, the ones inside
  it included, and the document's stays as the server wrote it.
- **An argument that is a value lands as it did**, a number, a text or none: it is the same one on both sides, or the
  server's code wrote it.

## Capabilities

### Modified Capabilities

- `hydration-contract`: "What the server loaded stays with its component" says whose an object is.

## Impact

`src/eQuantic.UI.Runtime` alone: `core/component.ts`, `shared/lowering/server-data.ts` and `utils/own-copy.ts`. The
wire, the server and what eqc writes do not change. An app that read the page's list after a component had changed it
now sees the change, which the migration notes say.
