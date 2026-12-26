## MODIFIED Requirements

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

## ADDED Requirements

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
