## ADDED Requirements

### Requirement: Every member a number crosses into as itself is held to the value C# made

Every public constructor parameter and every settable property of the vocabulary whose type is the target of a
conversion from a number marked `[ConversionPassesThrough]` SHALL be proven by a case of the runtime that builds its
twin as eqc emits it and holds the value the twin keeps to the value C#'s conversion makes. The members SHALL be derived
from the vocabulary, never listed, so that a member added later fails the guard until its case exists.

#### Scenario: A member without its case

- **WHEN** the vocabulary gains a node whose `Width` is a `SizeValue`, and `size-seams.spec.ts` has no case named for it
- **THEN** `SizeSeamsTests` fails, naming that member

#### Scenario: A twin that keeps the number

- **WHEN** a twin holds a number it was handed where C# holds a `SizeValue`
- **THEN** the member's case in `size-seams.spec.ts` fails

#### Scenario: A box capped at zero

- **WHEN** a component builds `new BoxStyle { MaxWidth = 0 }`
- **THEN** the browser's style holds a fixed size of zero, and lowers to `max-width: 0`, as the server's realizer
  writes it
