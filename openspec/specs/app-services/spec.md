# app-services Specification

## Purpose
An app's own services, registered once in `Program.cs` as .NET registers them, reach every target a
component runs on: the server's container, Photon's, and the browser's, which the build fills from the
same registrations.

## Requirements

### Requirement: An app's own service reaches the browser from its registration

A component that takes an app's own service through its constructor, as an interface, SHALL get it on
the server, on Photon and in the browser from the app's registration in `Program.cs`
(`AddSingleton`, `AddScoped`, `AddTransient` or their `TryAdd` forms, in the app's files or a project
it references). In the browser, every place code resolves the service SHALL build the registered class
as the container builds it, through its widest public constructor with each dependency resolved the
same way, and SHALL keep one instance for a singleton and for a scoped service. A registration SHALL
cross only where browser code resolves its service. A required service the browser cannot build SHALL
fail the build with EQ2116 naming what to write.

#### Scenario: A registered service hydrates

- **WHEN** `Program.cs` registers `AddSingleton<ILedger, Ledger>()` and a page's component takes
  `ILedger ledger` through its constructor
- **THEN** the page's module resolves `ILedger` by providing `new Ledger()` as a singleton, and two
  modules that resolve it share one instance

#### Scenario: A service nobody registered

- **WHEN** a component takes `ILedger ledger`, not nullable, and nothing registers `ILedger`
- **THEN** the build fails with EQ2116, saying that the component needs `ILedger` in the browser and
  naming `builder.Services.AddSingleton<ILedger, TImplementation>()`

#### Scenario: A factory only the server can run

- **WHEN** `ILedger` is registered only with a factory lambda
- **THEN** the build fails with EQ2116, telling the app to register the class itself

#### Scenario: A service only the server uses

- **WHEN** `Program.cs` registers a service that no browser code resolves
- **THEN** its implementation is not compiled for the browser

### Requirement: What a component is passed in a service's place is the container's

The browser takes a component's service from its container whatever the site that builds the component passes. So the
build SHALL refuse with EQ2116 an argument in a service's place that the code made: an object it constructs, a branch of
a conditional, of a `??` or of a `switch` that does, or a local, a parameter or a member only its own type writes that is
given one anywhere. It SHALL refuse one it cannot tell the origin of where the service is the app's own and nobody
registers it. The error SHALL name the parameter, the component, the interface and both ways out: mark the interface
`[NotAService]`, or register it and pass the container's. A `null`, a component's own dependency and an answer of
`GetService` SHALL pass. What a component's constructor hands a base that takes a service SHALL follow the same rule.

#### Scenario: A value whose interface does not say it is one

- **WHEN** a page draws `new Row(new Five(), "a")`, `Row` takes `IStars? stars`, and nothing registers `IStars`
- **THEN** the build fails with EQ2116 at the argument, naming `stars`, `Row`, `IStars`, `[NotAService]` and
  `builder.Services.AddSingleton<IStars, TImplementation>()`

#### Scenario: A made service beside a registered one

- **WHEN** the app registers `IStars` and a page draws `new Row(new Five(), "a")`
- **THEN** the build fails with EQ2116, since the browser would draw with the registered one

#### Scenario: The container's own, handed on

- **WHEN** a component that takes `IStars? stars` draws `new Row(stars, "a")`, or `new Row(GetService<IStars>(), "a")`
- **THEN** the build succeeds and the browser's `Row` resolves `IStars` itself
