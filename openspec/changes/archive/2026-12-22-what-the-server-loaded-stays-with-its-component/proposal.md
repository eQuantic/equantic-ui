# Proposal

Closes #2677, a Bug under #2498.

## Why

A component that loads on the server (`IServerPrefetch`) shows another component's data once the tree around it changes
in the browser, a `Key` or not. The server names what a component loaded by its position (#1477), and the browser asked
by position on every build of a fresh instance, which a stateless component is on each build of its parent. Measured on
main (97b2f4258), over a keyed list served as `acme=10 beta=20`: reversing it changed nothing, removing `acme` left
`acme=10` on the page, inserting `new` first drew `acme=10 beta=20 beta=0`, and replacing `acme` with `gamma` changed
nothing. The data was also written over every member that crosses, the arguments the parent had just handed included, so
a changed argument never showed.

## Prior art

- **Flutter** (`packages/flutter/lib/src/widgets/framework.dart`). `StatefulElement` holds the `State`, and
  `Element.updateChild` keeps an element while `Widget.canUpdate` finds the same type and key, so what was loaded moves
  with the key. `StatefulElement.update` hands the state its new configuration (`state._widget = widget`) and calls
  `didUpdateWidget`: the configuration is always the parent's, and what the state loaded stays until it loads again.
- **Blazor** (`src/Components/Components/src/PersistentState`). `PersistentStateValueProviderKeyResolver.ComputeKey`
  names a persisted value by the parent's type, the component's type, the property and the component's `@key`, never by
  its place, and `PersistentValueProviderComponentSubscription` restores it once, on the component's first render. The
  instance holds it from then on.
- **.NET MAUI** has no server render, and a page holds its own state.
- **What we do.** Both keep loaded state with the instance the element holds. Our stateless component has no instance to
  keep, so the element holds what the server loaded and hands it to each fresh one. Neither helps a list with no keys,
  whose elements stay in place while the arguments move through them: Flutter's row then shows the new item beside the
  old one's data. What a prefetch loads is decided by the component it runs on, so we also know a component by what it is
  handed, and such a row takes the data loaded for its own arguments.

## What Changes

- **The element that took a component's data keeps it**, and a key moves both, while the component is handed what it was
  handed when the data landed.
- **A component handed what another one was loaded with takes that one's data**: the same type, key and arguments. It
  covers a list with no keys and a component that leaves and comes back. The browser cannot run the prefetch again, so a
  section closed and opened again shows what it showed.
- **An element handed what nothing was loaded for keeps its data beside the new argument**, which is the parent's. A row
  marked as chosen keeps its price, and an element that holds no data has its defaults. Values are compared as the text
  they cross the wire in, so a new list of the same items is the same, and one changed in place is not.
- **What a component is handed is what the build says its parent hands it.** eqc writes it on the twin (`$handed`): a
  captured parameter, a member other code can set, and one made from a constructor's parameter. Any other member is the
  component's own and always the server's, so a field that starts from `DateTime.UtcNow` keeps the time that was loaded.
  A member that never crosses is told apart by its instance. Of the members a parent hands, eqc also names the ones the
  server's code writes (`$loads`): the document says what was loaded for one, so another value in it is no sign of
  another component.
- **A navigation** brings a new answer for a tree the layout keeps. Each element takes the data loaded for what it is
  handed, wherever the page had moved it, and one the answer says nothing of keeps what it held.

A tree laid out once, which nothing renders again, still takes its data by position.

Without a `Key`, a component the server never saw, at a place that holds data, shows that data beside its own arguments:
nothing tells it from the same component handed a new argument. The wiki says to give each loader of a changing list its
`Key`. A stateful component keeps its instance in its place, with what it loaded, as a Flutter `State` does.

## Capabilities

### Modified Capabilities

- `hydration-contract`: what the server loaded stays with the component it was loaded for.
