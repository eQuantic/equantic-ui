## ADDED Requirements

### Requirement: A whole power and a scale by a power of two are rounded once

`Math.Pow` by a whole exponent from 3 to 1000 SHALL answer the double nearest the power on every engine, and so SHALL its
`double`, `float` and `MathF` spellings and `Exp10`, a single rounding that double to a single. A power by another exponent
SHALL be the engine's. A base of 1 under any exponent, and of -1 under an infinite one, SHALL answer 1. `Math.ScaleB`, and
its `double`, `float` and `MathF` spellings, SHALL answer x times 2 to the n as .NET does, also where 2 to the n alone is
past what a double holds, rounding once where the answer is below the smallest normal double.

#### Scenario: A whole power on an iPhone

- **WHEN** `Math.Pow(Math.PI, 12)` runs in Safari's engine
- **THEN** it answers `924269.1815233737`, as in .NET; it was `924269.1815233739`

#### Scenario: A power of ten

- **WHEN** `Math.Pow(10, n)` runs for every n from 0 to 308
- **THEN** each one is the double its digits write

#### Scenario: One, to a power that is no number

- **WHEN** `Math.Pow(1, double.NaN)` runs
- **THEN** it answers 1, as in .NET; it was `NaN`

#### Scenario: A scale past what its power of two holds

- **WHEN** `Math.ScaleB(5E-324, 1074)` and `Math.ScaleB(0, 2000)` run
- **THEN** they answer 1 and 0, as in .NET; they were `Infinity` and `NaN`
