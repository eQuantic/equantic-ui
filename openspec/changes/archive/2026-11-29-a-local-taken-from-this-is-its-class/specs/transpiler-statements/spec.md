## ADDED Requirements

### Requirement: A local inferred from this is its class

A local whose type C# infers from `this` SHALL cross typed as the class, by the name its twin has, and SHALL let null
through only where a value assigned to it later may be null by C#'s flow state.

#### Scenario: A walk to null

- **WHEN** `var n = this` is walked with `n = n.Next`, where `Next` is nullable
- **THEN** the twin declares `let n: Node | null = this`, and the runtime's `tsc` reads it without TS2322

#### Scenario: A sibling assigned

- **WHEN** `var best = this` is later assigned another instance
- **THEN** the twin declares `let best: Node = this`

#### Scenario: A closure that reads it

- **WHEN** `var self = this` is only read, by a lambda
- **THEN** the twin declares `let self: Node = this`, so the lambda reads an instance
