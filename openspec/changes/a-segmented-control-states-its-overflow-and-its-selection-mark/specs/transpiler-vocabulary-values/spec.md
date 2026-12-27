## MODIFIED Requirements

### Requirement: What an initializer sets on a value is laid over the value its constructor built

An object initializer on a record or a struct of the vocabulary whose twin is built from its constructor's arguments
SHALL set each member after the constructor ran on the arguments the call wrote, as C# does, whatever the members and
however many arguments the call left out.

#### Scenario: Three round corners and a square one

- **WHEN** a component's browser-side code evaluates `new CornerRadii(20) { TopStart = 0 }`
- **THEN** `TopStart` is 0 and the other three are 20

#### Scenario: A member the constructor also takes

- **WHEN** it evaluates `new Size(20, 20) { Width = 100 }`
- **THEN** the width is 100 and the height 20, where the width was 20
