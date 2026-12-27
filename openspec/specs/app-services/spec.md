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

### Requirement: A capability of the SDK reaches the browser where a page asks for it

A component, a service or any other code that crosses SHALL get a capability of the SDK a browser has (`ICamera`, `IClock`)
from the class of the runtime that answers it, written where the capability is resolved and imported by that module alone,
unless the app registers a class of its own for it. The app SHALL register nothing for the runtime's class to answer, and the
browser's container SHALL hold no capability until code asks for one. An interface of the app's own that carries the same simple
name SHALL be answered by the class the app registered.

#### Scenario: A page that takes the camera

- **WHEN** a page takes `ICamera camera` through its constructor
- **THEN** its module provides the runtime's `WebCamera` under `ICamera`, imports it from the runtime's set, and the page reads
  `camera.IsAvailable` as the browser answers it

#### Scenario: Two pages that take the same capability

- **WHEN** two pages of one visit each take `IServerEvents`
- **THEN** both are handed the same instance

#### Scenario: An interface of the app's with a capability's name

- **WHEN** an app registers `AddSingleton<App.Shifts.IClock, ShiftClock>()` and a page takes `App.Shifts.IClock`
- **THEN** the page is handed `ShiftClock`, whether or not another page of the visit asked for the SDK's `IClock` first

#### Scenario: A class of the app's with the name of the browser's

- **WHEN** a page of the app's is called `WebCamera` and takes `ICamera`
- **THEN** it is handed the browser's camera, and never one of itself

#### Scenario: An answer registered for the server

- **WHEN** an app registers `AddScoped<IAppStorage, SessionStorage>()`, a class marked `[ServerOnly]`, and a page takes
  `IAppStorage`
- **THEN** the server renders the page with `SessionStorage`, the browser runs it with its own storage, and `SessionStorage` is
  not compiled for the browser

#### Scenario: A capability no browser has

- **WHEN** a page takes `ISecretStore? secrets`
- **THEN** it is handed null

### Requirement: The class an app registers for a capability answers in the browser

A class of the app's, or of a project it references, registered for a capability of the SDK's SHALL answer that capability in the
browser as it does on the server and on Photon, with the lifetime the app wrote, for the code that crosses and for the components of
the SDK's library that ask for the capability themselves, whichever of them a visit reaches first. The browser's own class SHALL answer
where the app registers none, and where the class the app registers is marked `[ServerOnly]`.

#### Scenario: A page that asks

- **WHEN** an app writes `AddUI()` and `AddSingleton<IConsent, ShopConsent>()`, in either order, and a page takes `IConsent`
- **THEN** the page is handed `ShopConsent` in the browser, and its module graph holds no class of the runtime's for the consent

#### Scenario: A component of the library that asks

- **WHEN** the same app draws `CookieConsent` on a page that takes no `IConsent`, and a visit opens that page first
- **THEN** the banner reads and answers `ShopConsent`, and a page of the same visit that takes `IConsent` is handed that instance

#### Scenario: A component of a referenced project

- **WHEN** a class library the app references draws `CookieConsent`, and only the app names `ShopConsent`
- **THEN** the banner answers `ShopConsent`

#### Scenario: A class for the server alone

- **WHEN** the class registered for `IConsent` is marked `[ServerOnly]`
- **THEN** the server renders with it, the browser answers with its own class, and the app's is not compiled for the browser

#### Scenario: A lifetime

- **WHEN** an app writes `AddTransient<IConsent, ShopConsent>()`
- **THEN** each resolution in the browser is handed a new `ShopConsent`

#### Scenario: Two lines for one capability

- **WHEN** an app registers `ShopConsent` and `OtherConsent` for `IConsent`, both able to cross
- **THEN** the build fails with EQ2116, naming both and where each is registered

#### Scenario: A package's class beside the app's

- **WHEN** an app registers `Vendor.CloudConsent`, a package's class, and `ShopConsent` for `IConsent`
- **THEN** the build fails with EQ2116, since the server may hand out either

#### Scenario: A capability no browser has

- **WHEN** an app registers `Vault` for `ISecretStore` and a page takes `ISecretStore`
- **THEN** the page is handed `Vault` in the browser, and null where `Vault` is marked `[ServerOnly]`

#### Scenario: A library's type with the name of one of the app's

- **WHEN** a page draws a library's component that builds the library's `Order`, and the app has an `Order` only its server uses
- **THEN** the app builds, and the browser is written the library's alone

#### Scenario: A `TryAdd` that registers nothing

- **WHEN** an app writes `AddUI()` and then `TryAddSingleton<IConsent, ShopConsent>()` in the same body
- **THEN** the browser answers with its own class, as the server does with its own

### Requirement: A class registered for a capability that the browser cannot build fails the build

The build SHALL fail where the class an app registers for a capability does what no browser does, takes what no browser can give, or
is handed to the container by code only the server runs, and the message SHALL name the class, the capability and `[ServerOnly]`, the
mark that leaves the browser's own class answering.

#### Scenario: A class that reads a file

- **WHEN** the class registered for `IAppStorage` calls `File.ReadAllText` and has no mark
- **THEN** the build fails where it does, saying that the app registers it for `IAppStorage` and that `[ServerOnly]` keeps it on
  the server

#### Scenario: A class that takes the request

- **WHEN** the class registered for `IConsent` takes an `IHttpContextAccessor`
- **THEN** the build fails with EQ2116, naming the parameter and the mark

#### Scenario: A class handed by a factory

- **WHEN** an app writes `AddSingleton<IConsent>(_ => new ShopConsent())`
- **THEN** the build fails with EQ2116, with the line that registers the class itself

### Requirement: A component holds the service its caller hands it

A component that takes a service through its constructor SHALL hold, on every target, what its caller handed it: an object, whether or
not the app registers a class for the interface, or `null`, whether the call writes it, leaves it to the parameter's default, or finds
it when it runs. The same SHALL hold for what a component hands its base, through `: base(…)`, through a primary constructor's base
clause, and where it writes no call. The browser's container SHALL answer only where nobody hands the constructor one: a page the
router builds, and a component built by the factory the SDK generates. A layout the app names SHALL be built around the page as the
constructor `UseLayout` takes says, whatever its twin's constructor takes first. A component with several constructors has one twin, its
widest's, so a service a narrower constructor hands on by `: this(…)` is still the container's there (#2897).

A component that cannot work without a service, one its parameter does not say may be null, SHALL still fail the build with EQ2116 where
the browser cannot build that service, whether or not every caller hands it one.

#### Scenario: A service of the caller's own

- **WHEN** an app registers `AddSingleton<IMark, Stars>()` and a page draws `new Row(new Dots(), "a")` over `Row(IMark? mark, string text)`
- **THEN** the row draws with `Dots` on the server and in the browser

#### Scenario: One handed null

- **WHEN** the same app draws `new Row(null, "a")`, or passes a value that is null when the page runs
- **THEN** the row draws without a mark on the server and in the browser

#### Scenario: One left out

- **WHEN** the same app draws `new Mixed("a")` over `Mixed(string text, IMark? mark = null)`
- **THEN** it draws without a mark on the server and in the browser

#### Scenario: A base handed null

- **WHEN** a component is declared `HandsNull() : Titled("t", null)` over `Titled(string title, IMark? mark = null)`, or writes no base
  call over a base whose service has a default
- **THEN** the base holds no mark on the server and in the browser

#### Scenario: A component with nothing of its own

- **WHEN** a component declares members to set and no constructor, over a base every parameter of whose constructor has a default, and a
  page draws `new Leaf { Tone = "w" }`
- **THEN** the leaf holds the tone and its base what its constructor's defaults say, on the server and in the browser

#### Scenario: A layout with a wider constructor

- **WHEN** an app writes `UseLayout<Frame>()` over a `Frame` that declares `Frame(VisualNode page)` and `Frame(IMark? mark, VisualNode page)`
- **THEN** the browser draws the page inside the frame, with no mark, as the server does

#### Scenario: A required service nobody registers

- **WHEN** a component takes `IMark mark`, nothing registers `IMark`, and the one page that draws it writes `new Row(new Dots(), "a")`
- **THEN** the build fails with EQ2116 at the component, which says what to write

#### Scenario: A page the router builds

- **WHEN** a page takes `IMark mark` and the app registers `Stars`
- **THEN** the browser's router builds it with `Stars`, as the server's container does

#### Scenario: A component of a type parameter

- **WHEN** a page draws `new Cell<IMark>(new Dots())` over `Cell<T>(T item)`
- **THEN** the cell holds the `Dots` it was handed
