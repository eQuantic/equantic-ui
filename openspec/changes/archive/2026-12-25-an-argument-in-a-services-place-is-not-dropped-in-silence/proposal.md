# Proposal

Closes #2868, a Bug.

## Why

A component's twin takes its services from the browser's container, so a construction site leaves out the argument that
stands in a service's place. That is right for the container's own, `new BalanceCard(ledger)` in a component that took
`ledger` itself. It was done to every other argument too: `new Row(new Five(), "a")`, where `Row` takes `IStars? stars`,
drew with `Five` on the server and without it in the browser, and the build said nothing. EQ2116 asks for a registration
only where the parameter is required, so an interface that is a value, and whose author did not know `[NotAService]`,
lost its argument in silence, which is the defect #2070 was opened for.

## Prior art

- **Flutter** never meets it: a widget's constructor takes values, and a service comes from the tree.
- **Blazor** keeps the two apart by `[Inject]`: a parameter is passed, an injected property cannot be.
- **.NET's container** has `ActivatorUtilities.CreateInstance(provider, arguments)`, where what is passed wins over what is
  registered. The browser cannot do that here, since the twin's constructor has no place for the argument, and giving it
  one would hand a page's caller two signatures.

So the site that passes the argument is told, at the build, where it is written.

## What Changes

- An argument that is another object than the container's, in a service's place, is **EQ2116**, whether the app registers the
  service or not: the browser would draw with the registered one, or with none. Another object is one the code makes, or one
  the container hands out for another service, and the build follows it through a local, a member of its own type, what a
  method or a property answers, and what a private method is called with. A fallback behind the container's own
  (`stars ?? new Five()`) counts only where the build reads no registration, since it never runs where there is one.
- An argument the build cannot tell of, a public method's parameter for one, is EQ2116 where the service is the app's own and
  the build reads no registration of it, since the server could draw with what the browser does not have. Where it is
  registered it passes.
- The message names the parameter, the component, the interface and what to write: mark the interface `[NotAService]`, or
  register it and pass the container's.
- The same holds for what a component's constructor hands its base, or another of its constructors.
- `null`, a component's own dependency and an answer of `GetService` pass as before. A `null` hands nothing over: where the
  service is registered the browser's component still takes it from the container, as one its factory builds does.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen/PassedServices.cs`, asked by the construction site and by a component's constructors, and
  `ServiceOrigins.cs`, which says where the value comes from.
- An app that passed a made service to a component meets EQ2116 where its browser ignored the argument.
