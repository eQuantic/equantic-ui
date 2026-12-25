# app-services

## ADDED Requirements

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
