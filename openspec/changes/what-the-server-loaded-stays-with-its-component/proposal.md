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
  keep, so the element holds what the server loaded and hands it to each fresh one. The place names the data only while
  the browser's tree is still the server's, so two unkeyed siblings of one type are told apart, as they are today.

## What Changes

- **The element that took a component's data keeps it**, and a key moves both.
- **A member the parent hands another value than it did when the data landed is the parent's.** Values are compared as
  the text they cross the wire in, so a new list of the same items is the same, and one changed in place is not.
- **An element that enters the tree later** finds the data of its place taken. It takes it back only as the component it
  was loaded for, by type, key and arguments, once nobody holds it: in its place, or anywhere with its key. The browser
  cannot run the prefetch again, so a section closed and opened again shows what it showed.
- **A navigation** that keeps an element, as a layout's are kept, brings its place a fresh answer, and an element the
  answer says nothing of keeps what it held.

A tree laid out once, which nothing renders again, still takes its data by position.

A member that starts from a value only this build could have, `DateTime.UtcNow` in a field's initializer, differs on
every build as a changed argument does, so after the first build it is the browser's. Telling the two apart needs the
compiler to mark what a constructor's parameter reaches, and a loaded member rarely starts from one.

Without a `Key`, a row whose symbol changes keeps the price its element holds, as a Flutter `State` does without one.
The wiki says to give each loader of a changing list its `Key`.

## Capabilities

### Modified Capabilities

- `hydration-contract`: what the server loaded stays with the component it was loaded for.
