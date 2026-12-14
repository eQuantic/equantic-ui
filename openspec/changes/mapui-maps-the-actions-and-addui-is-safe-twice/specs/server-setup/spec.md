## ADDED Requirements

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
after SHALL replace the SDK's. The authorization result handler SHALL be the one exception: the SDK's wraps the handler
the app registered before the first `AddUI`, and one the app registers after it replaces the SDK's, whatever `AddUI`
calls follow.

#### Scenario: The app's registry first

- **WHEN** an app registers its own `IServerActionRegistry` and then calls `AddUI`
- **THEN** resolving `IServerActionRegistry` answers the app's

#### Scenario: The app's handler between two calls

- **WHEN** an app calls `AddUI`, registers its own `IAuthorizationMiddlewareResultHandler`, and a library calls `AddUI`
- **THEN** the handler resolves, within a bound, to the app's own, unwrapped
