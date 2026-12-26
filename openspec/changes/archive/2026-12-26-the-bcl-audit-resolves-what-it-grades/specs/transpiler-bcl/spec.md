## ADDED Requirements

### Requirement: The JavaScript a .NET member becomes names only what the served runtime has

Every member of the runtime's `$eq` namespace that eqc writes for a .NET member SHALL exist in the runtime the
server serves. A .NET member whose twin the runtime does not carry SHALL be refused at the build, never written as
a call to the name its twin would have. The BCL audit SHALL resolve each path against the served runtime, and SHALL
fail naming the .NET member and the path where one resolves to nothing, whether its record is being compared or
regenerated.

#### Scenario: A strategy claims a member the twin does not carry

- **WHEN** the date strategy claims `DateTime.FromOADate` and the runtime's date factory has no `fromOADate`
- **THEN** the audit fails naming `DateTime.FromOADate(Double)` and `$eq.time.dateTime.fromOADate`, and
  regenerating its record fails the same way and writes nothing, where the record said `eq`

#### Scenario: A member named as a function's own

- **WHEN** a path ends in a name every JavaScript function answers, such as `$eq.time.dateTime.length`, and the
  runtime declares no member of that name
- **THEN** the path resolves to nothing

#### Scenario: A helper no probe reaches

- **WHEN** the compiler declares the path of a helper the served runtime does not have
- **THEN** the conformance suite fails naming the path
