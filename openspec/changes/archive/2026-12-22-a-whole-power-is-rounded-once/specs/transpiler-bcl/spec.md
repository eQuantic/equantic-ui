## ADDED Requirements

### Requirement: A whole power and a scale by a power of two are rounded once

`Math.Pow` by a whole exponent from 3 to 1000 SHALL be worked out to within 2^-96 of itself and rounded once on every
engine, which is the double nearest the power, and so SHALL its `double`, `float` and `MathF` spellings and `Exp10`, a
single rounding that double to a single. A power by -0.5 SHALL be the double nearest one over the root, on every engine. A
power by another exponent SHALL be the engine's, whose library answers as .NET's does. A base of 1 under any exponent, and
of -1 under an infinite one, SHALL answer 1. `Math.ScaleB`, and
its `double`, `float` and `MathF` spellings, SHALL answer x times 2 to the n as .NET does, also where 2 to the n alone is
past what a double holds, rounding once where the answer is below the smallest normal double, as a whole power SHALL be.
`Math.FusedMultiplyAdd`, its `double` spelling and `double.Lerp`, written over it, SHALL round their sum once, whatever
double the operands are.

#### Scenario: A whole power on an iPhone

- **WHEN** `Math.Pow(Math.PI, 12)` runs in Safari's engine
- **THEN** it answers `924269.1815233737`, as in .NET; it was `924269.1815233739`

#### Scenario: One over a root

- **WHEN** `Math.Pow(2, -0.5)` runs in the engine of Safari or of Firefox
- **THEN** it answers `0.7071067811865476`, as in .NET; it was `0.7071067811865475`

#### Scenario: A power of ten

- **WHEN** `Math.Pow(10, n)` runs for every n from 0 to 308
- **THEN** each one is the double its digits write

#### Scenario: One, to a power that is no number

- **WHEN** `Math.Pow(1, double.NaN)` runs
- **THEN** it answers 1, as in .NET; it was `NaN`

#### Scenario: A scale past what its power of two holds

- **WHEN** `Math.ScaleB(5E-324, 1074)` and `Math.ScaleB(0, 2000)` run
- **THEN** they answer 1 and 0, as in .NET; they were `Infinity` and `NaN`

#### Scenario: A power below the smallest normal double

- **WHEN** `Math.Pow(0.119, 336)` runs, whose answer holds 43 digits of the 53
- **THEN** it is the double nearest the power, `2.4197975233333E-311`; rounded to 53 digits and then to those it holds, it was the next one

#### Scenario: A multiply-add near the largest double

- **WHEN** `Math.FusedMultiplyAdd(1E301, 1, 0)`, `double.Lerp(1E301, 2E301, 0.5)` and `Math.FusedMultiplyAdd(1.5E308, 1.5, -1E308)` run
- **THEN** they answer `1E+301`, `1.5E+301` and `1.25E+308`, as in .NET; the first two were `NaN` and the third `Infinity`

#### Scenario: A multiply-add beside a middle

- **WHEN** `Math.FusedMultiplyAdd(a, b, 9007199254740994)` runs over 1 plus and 1 less 2 to the -30, whose product is just under 1
- **THEN** it answers `9007199254740994`; it was `9007199254740996`
