## ADDED Requirements

### Requirement: A capability of the SDK reaches the browser where a page asks for it

A component, a service or any other code that crosses SHALL get a capability of the SDK a browser has (`ICamera`, `IClock`)
from the class of the runtime that answers it, written where the capability is resolved and imported by that module alone. The
app SHALL register nothing for it, and the browser's container SHALL hold no capability until code asks for one. An interface
of the app's own that carries the same simple name SHALL be answered by the class the app registered.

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

- **WHEN** an app registers `AddScoped<IAppStorage, SessionStorage>()`, a class only the server can run, and a page takes
  `IAppStorage`
- **THEN** the server renders the page with `SessionStorage`, the browser runs it with its own storage, and `SessionStorage` is
  not compiled for the browser

#### Scenario: A capability no browser has

- **WHEN** a page takes `ISecretStore? secrets`
- **THEN** it is handed null
