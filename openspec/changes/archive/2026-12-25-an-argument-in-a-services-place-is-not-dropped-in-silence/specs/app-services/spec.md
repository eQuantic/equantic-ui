# app-services

## ADDED Requirements

### Requirement: What a component is passed in a service's place is the container's

The browser takes a component's service from its container whatever the site that builds the component passes. So the
build SHALL refuse with EQ2116 an argument in a service's place that is another object: one the code makes, or one the
container hands out for another service, whether it is written at the site, in a branch of a conditional, of a `??` or of a
`switch`, or reaches it through a local, a member only its own type writes, what a method or a property in source answers,
or what a private method or a local function is called with. What stands behind a `??` whose first value is the container's
own SHALL count only where the build reads no registration of the service, since it never runs where one is read.

It SHALL refuse one it cannot tell the origin of, a public method's parameter or a member another type may write or answer,
where the service is the app's own and the build reads no registration of it. The error SHALL name the parameter, the
component and the interface as C# writes it, and what to write: pass the container's; mark the interface `[NotAService]`,
where it is the app's; and register it, where the build reads no registration. A component's own dependency on the service
and an answer of `GetService` for it SHALL pass, and so SHALL `null`, which hands nothing over: where the service is
registered, the browser draws with the container's all the same. What a component's constructor hands its base, or another
of its own constructors, SHALL follow the same rule.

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

#### Scenario: The container's, of another service

- **WHEN** a component that takes `IGoldStars? gold`, where `IGoldStars : IStars`, draws `new Row(gold, "a")`
- **THEN** the build fails with EQ2116, since the browser's `Row` resolves `IStars`

#### Scenario: A fallback behind the container's own

- **WHEN** the app registers `IStars` and a component that takes `IStars? stars` draws `new Row(stars ?? new Five(), "a")`
- **THEN** the build succeeds, and it fails with EQ2116 where nothing registers `IStars`

#### Scenario: A private method that is handed the container's own

- **WHEN** nothing registers `IStars`, and `private static VisualNode Line(IStars? given) => new Row(given, "a")` is called with
  the component's own `stars`
- **THEN** the build succeeds, and it fails with EQ2116 where one call passes `new Five()`
