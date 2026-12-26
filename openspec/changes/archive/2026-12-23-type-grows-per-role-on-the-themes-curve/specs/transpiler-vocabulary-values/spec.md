## MODIFIED Requirements

### Requirement: A TypeStyle scales as .NET scales it

`TypeStyle.ScaledSize`, `TypeStyle.ScaledLineHeight` and `TypeStyle.ScaledTracking` SHALL answer in
the browser what they answer in .NET, in single precision, for each way a style states its growth:
the platform's own size with the line box and the tracking at the style's ratio, a linear growth
whose factor is never read under 0.5 nor over the scaling's ceiling, and the straight line between
two stops. Neither side SHALL round an answer to a step. `TypeScaling`, `TypeStop` and `TypeScale`
SHALL be values a component builds and reads in the browser as it does in .NET, each refusing what
.NET refuses, in the same words.

#### Scenario: A style of 13 on 16.5, scaled

- **WHEN** a `TypeStyle` of size 13 and line height 16.5 that grows by `TypeScaling.Linear(1, 1.3f)` is scaled by `TypeScale.Proportional` of 0.2, 1.15, 1.237 and 3
- **THEN** its size is 6.5, 14.95, 16.081 and 16.9, and its line height 8.25, 18.975, 20.4105 and 21.45, each the single .NET answers

#### Scenario: A table of stops, scaled

- **WHEN** a component evaluates `TypeScaling.Stops(new(0.5f, 10, 12), new(1, 16, 20), new(2, 24, 28))` on a style of 16 on 20, at factors of 0.75, 1 and 1.5
- **THEN** the size is 13, 16 and 20, and the line height 16, 20 and 24, on both sides

#### Scenario: A theme's record that holds a table of stops

- **WHEN** a theme carries a record whose style of 13.6 on 16.4 grows by `TypeScaling.Stops(new(14f / 17, 11.2f, 14.1f), new(1, 13.6f, 16.4f), new(53f / 17, 43.3f, 50.2f))`, and the browser reads the record
- **THEN** each number of the table is the single .NET holds, and the scaling equals one built in the browser from the same stops

#### Scenario: A style a component builds

- **WHEN** a component builds `new TypeStyle(13, 18, FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f))` and reads `Scaling.Kind`, `Scaling.Growth` and `Scaling.Ceiling`
- **THEN** it reads `Linear`, 1 and 1.3 in the browser, as in .NET
