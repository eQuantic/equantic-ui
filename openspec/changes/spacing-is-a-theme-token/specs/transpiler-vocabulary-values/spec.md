## ADDED Requirements

### Requirement: A struct of the vocabulary built by an initializer holds the members it names

A struct of the vocabulary created with no arguments and an object initializer SHALL hold, in the browser, the values
the initializer names and the zero of every other member, as it does in .NET, whether its twin's constructor takes the
members by position or as a config.

#### Scenario: A distance written with an initializer

- **WHEN** a component evaluates `new Space { Step = SpaceStep.S4, Value = 2 } == new Space(SpaceStep.S4, 2)`
- **THEN** the answer is `true` in .NET and in the browser

#### Scenario: A member that is not the first

- **WHEN** a component evaluates `new EdgeInsets { Bottom = 4 }`
- **THEN** its `Bottom` is 4 and its `Start` is 0, in .NET and in the browser
