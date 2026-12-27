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

- **WHEN** the first `AddUI` sets nothing and a second sets `PoweredByHeader` to `false`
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
after SHALL replace the SDK's. An explicit `AddAssetProvider<T>` SHALL win over the provider a scan of an assembly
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
  with `AddAssetProvider<T>` for the same component
- **THEN** the explicit one resolves

### Requirement: A package's Use method called twice writes what it writes once

A `Use…` method of the SDK or of a package that writes into `UIOptions` SHALL leave the options as one call leaves them
when the same call is made twice: `RegisterServices` and `RegisterEndpoints` SHALL keep a callback once, an identical
head tag SHALL be written once, an upload policy declared again with the same name and settings SHALL be accepted
once, and the same Google Tag Manager container or the image optimizer named again with the same settings SHALL be
installed once. The same container or the optimizer named again with another setting SHALL be refused at startup,
naming it and the setting that differs, so that the settings of whichever call came first never win without a word.

#### Scenario: Two calls that use image optimization

- **WHEN** a library's `AddUI` and the app's `AddUI` both call `UseImageOptimization` with the same settings, and
  `MapUI` runs
- **THEN** the image endpoint is mapped once, the optimizer's services are registered once and an image request
  answers 200

#### Scenario: A container named twice with another consent setting

- **WHEN** a library's call installs a container with no consent gate and the app's call names the same container with
  the default consent gate
- **THEN** the second call is refused, naming the container and `RequireConsent`

### Requirement: AddUI is told from an earlier call by its own marker

`AddUI` SHALL find an earlier call by a marker only `AddUI` registers, and SHALL NOT take a `UIOptions` an app
registered itself for an earlier call.

#### Scenario: The app's own UIOptions

- **WHEN** an app registers a `UIOptions` and then calls `AddUI`
- **THEN** the server's services are registered and `MapUI` maps the actions

### Requirement: What an app writes in AddUI follows one rule

Every member of `UIOptions` and `HtmlShellOptions`, and of every settings class the SDK's server packages read from a
section, SHALL say which idea it is by its shape. A switch or a single value SHALL be a property the app sets, with no
method that sets it again. A feature SHALL be chosen with a `Use…` method. A list SHALL be added to with an `Add…` or
`Allow…` method, and the collection SHALL NOT be handed out for writing. An object of settings SHALL be configured with a
`Configure…` method that hands it to a lambda, with no property beside it. A settings class read from a section SHALL hold
properties alone. What the server reads back of the options SHALL NOT be public. `ScanAssembly`, `RegisterServices` and
`RegisterEndpoints` are actions, and SHALL be the only other methods.

#### Scenario: Server rendering turned off

- **WHEN** an app sets `options.ServerRendering = false`
- **THEN** its pages are drawn in the browser, and no other member of `UIOptions` says the same

#### Scenario: A member against the rule

- **WHEN** a change adds `WithoutHotReload()`, or a `HashSet` an app adds to, to `UIOptions`
- **THEN** the suite fails naming the member

### Requirement: What varies per environment is read from configuration

Every switch of `UIOptions` SHALL be read from `Eq:UI:<its name>`, the theme's cookie from `Eq:ThemeCookie`, the
settings of every Google Tag Manager container from `Eq:Gtm` and of one of them from `Eq:Gtm:Containers:<its id>`, and
what the code says of a setting SHALL stand over what configuration says of it. A setting configuration does not name SHALL
keep the code's value, or its default. A value the setting cannot take SHALL stop the app as it starts, naming its key:
a theme cookie whose name no cookie can have or that is kept for less than a day, a data layer with no name, half of a
Tag Manager environment, and one environment said of two containers.

#### Scenario: A staging deployment of a container

- **WHEN** `Program.cs` says `UseGtm("GTM-ABC1234")` and the staging deployment's configuration holds
  `Eq:Gtm:EnvironmentAuth` and `Eq:Gtm:EnvironmentPreview`
- **THEN** its pages load the container with that environment, and production's, which holds neither, load the live one

#### Scenario: The code and configuration disagree

- **WHEN** `Program.cs` sets `options.PoweredByHeader = false` and configuration holds `Eq:UI:PoweredByHeader` at `true`
- **THEN** no response carries the powered-by header

#### Scenario: Half of an environment

- **WHEN** configuration holds `Eq:Gtm:EnvironmentAuth` and no `Eq:Gtm:EnvironmentPreview`
- **THEN** the app does not start, and the error names both settings and the container, where the live container was
  loaded without a word

### Requirement: The shell is configured once the app's services are known

The lambdas an app and its packages hand to `ConfigureHtmlShell` SHALL run once, when `UIOptions` is first resolved from the
app's services, in the order they were added, and one that takes the app's services SHALL be able to read any option of the
app. A lambda added after that, by a package's `Use…` on the built application, SHALL run at once on the same shell. A
registration of services asked for after the app is built SHALL be refused, since there is no collection left to add it to.

The shell is every page's, so an address `AddStylesheet` or `AddScript` is given SHALL be refused when a browser would read
it from the page it stands in, and `AddPreconnect` SHALL refuse one that names no site.

#### Scenario: A package writes what configuration said

- **WHEN** a package's lambda reads an option of its own from the services
- **THEN** the head it writes holds the value configuration gave, and what the app wrote before it is still there

#### Scenario: A stylesheet named without its slash

- **WHEN** an app writes `shell.AddStylesheet("css/app.css")`, which `/blog/post` would look for under `/blog`
- **THEN** it is refused, with an error that says to write `/css/app.css`

### Requirement: A type of the Server is public because an app meets it

Every public type of `eQuantic.UI.Server` SHALL be one an app names (in `Program.cs`, in a page, in a service of its own), a
settings class of a section, or one that a public member of those takes or answers. Every other type SHALL be internal, and
no public type SHALL have a public field that is not a constant.

#### Scenario: The shell's template

- **WHEN** an app that imports `eQuantic.UI.Server` writes `headers.Set("x", "y")` on a `Dictionary<string, string>`
- **THEN** it does not compile, since the helper that offered it is the server's own

#### Scenario: A new type of the server's work

- **WHEN** a change adds a public class that no signature of the ones above names
- **THEN** the suite fails naming it
