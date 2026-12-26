## ADDED Requirements

### Requirement: A native frame compiles what the project's build generated

The engine SHALL compile a native frame from the project's sources and from the files its generators wrote, the app's own
factories among them. It SHALL leave out a file that holds an interceptor, so the call the app wrote runs, and SHALL accept the
unsafe code a generator writes. No warning SHALL stop a frame, the one an `[Experimental]` API gives included: the project's
build has answered for it.

#### Scenario: A screen that calls a factory of the app's own

- **WHEN** a Photon project has been built and a native frame is asked for of a screen that composes `SettingRow(…)`
- **THEN** the frame is drawn

#### Scenario: A project .NET writes interceptors for

- **WHEN** the project's generated files hold one with `[InterceptsLocation]`, as .NET's configuration binder writes
- **THEN** the frame is drawn, and the page's own call is the one that runs

#### Scenario: A project that imports native functions

- **WHEN** the project's generated files hold unsafe code, as `[LibraryImport]` writes
- **THEN** the frame is drawn

#### Scenario: A Photon app's own Program.cs

- **WHEN** the project's `Program.cs` uses the native track's API, which is marked `[Experimental]` and whose warning the SDK
  silences in the build
- **THEN** a native frame of its screens is drawn
