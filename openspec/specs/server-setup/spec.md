# server-setup Specification

## Purpose
The two calls an app writes for the server, `AddUI` and `MapUI`: one configuration however many times `AddUI` is called by the app and its libraries, a setting any call makes honoured, an app's own registration winning over the SDK's, a `Use…` method called twice writing what it writes once, and `MapUI` mapping everything the browser calls.

## Requirements

### Requirement: AddUI builds one configuration, however many times it is called

`AddUI` SHALL find the `UIOptions` an earlier call registered and run its lambda on that one object, and SHALL make and
register one only when there is none. A second call SHALL add no service descriptor beyond the package registrations
its own lambda added, each of which SHALL run once. `GetRequiredService<UIOptions>()`, the pages, the stylesheet, the
fonts and the theme controller SHALL all be drawn from that one object, and the Server Action registry SHALL hold the
actions of every assembly any call scanned.

#### Scenario: The same call twice adds nothing

- **WHEN** an app calls `AddUI(o => o.ScanAssembly(typeof(Program).Assembly))` twice on one collection
- **THEN** the collection holds the same descriptors as after one call: one `UIOptions`, one `IServerActionRegistry`,
  one powered-by startup filter, one response-compression startup filter, and one decorated
  `IAuthorizationMiddlewareResultHandler`, which resolves

#### Scenario: A library brings its pages

- **WHEN** an app calls `AddUI(o => o.ScanAssembly(app))` and a library then calls `AddUI(o => o.ScanAssembly(library))`
- **THEN** `GetRequiredService<UIOptions>().AssembliesToScan` holds both, `MapUI` maps both assemblies' pages, and an
  action of each assembly runs

#### Scenario: A package registration runs once

- **WHEN** both calls' lambdas call `UseServerEvents`, each declaring a topic of its own
- **THEN** the server events' services are registered once, the endpoints are mapped once, and a page may subscribe to
  either topic

### Requirement: A setting any AddUI call makes is honoured

Every registration `AddUI` makes SHALL read the one `UIOptions`, and the builders it holds, when it is first resolved or
when the app starts, never when the call that registered it ran, so a setting a later call makes SHALL be honoured as
if the first call had made it.

#### Scenario: The powered-by header turned off by a later call

- **WHEN** the first `AddUI` sets nothing and a second sets `DisablePoweredByHeader`
- **THEN** no response carries the powered-by header

#### Scenario: An origin allowed by a later call

- **WHEN** a second `AddUI` calls `AllowServerActionOrigins("https://admin.example")`
- **THEN** an action posted with that `Origin` runs

#### Scenario: A topic declared by a later call

- **WHEN** a second `AddUI` declares a topic with `UseServerEvents` after the first declared another
- **THEN** a page may subscribe to the second topic, under the rule its call gave it

### Requirement: An app's own registration wins over the SDK's

Every service `AddUI` registers that an app may provide itself SHALL be registered with `TryAdd…` or
`TryAddEnumerable`, so a service the app registers before `AddUI` SHALL be the one that resolves, and one it registers
after SHALL replace the SDK's. An explicit `WithAssetProvider<T>` SHALL win over the provider a scan of an assembly
registers for the same service, whichever call came first. The authorization result handler SHALL be the one exception:
every `AddUI` call SHALL put the SDK's in front of the handler registered last, unless that is already the SDK's, so a
handler the app registered before any call, or between a library's call and its own, is wrapped, and one it registers
after the last call replaces the SDK's.

#### Scenario: The app's registry first

- **WHEN** an app registers its own `IServerActionRegistry` and then calls `AddUI`
- **THEN** resolving `IServerActionRegistry` answers the app's

#### Scenario: The app's handler between two calls

- **WHEN** a library calls `AddUI`, the app registers its own `IAuthorizationMiddlewareResultHandler`, and the app then
  calls `AddUI`
- **THEN** the handler resolves, within a bound, to the SDK's in front of the app's, and a refused client navigation is
  answered 401 or 403 as for a handler registered before the first call

#### Scenario: An explicit asset provider in a later call

- **WHEN** the first call scans an assembly that holds an asset provider for a component and a later call names another
  with `WithAssetProvider<T>` for the same component
- **THEN** the explicit one resolves

### Requirement: A package's Use method called twice writes what it writes once

A `Use…` method of the SDK or of a package that writes into `UIOptions` SHALL leave the options as one call leaves them
when the same call is made twice: `RegisterServices` and `RegisterEndpoints` SHALL keep a callback once, an identical
head tag SHALL be written once, an upload policy declared again with the same name and settings SHALL be accepted
once, and the same Google Tag Manager container SHALL be installed once.

#### Scenario: Two calls that use image optimization

- **WHEN** a library's `AddUI` and the app's `AddUI` both call `UseImageOptimization`, and `MapUI` runs
- **THEN** the image endpoint is mapped once and an image request answers 200
