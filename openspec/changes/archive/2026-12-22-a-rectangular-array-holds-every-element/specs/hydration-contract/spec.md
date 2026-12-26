# hydration-contract

## ADDED Requirements

### Requirement: A rectangular array crosses with its lengths

A component's value of a rectangular array type SHALL cross as the length of each dimension beside its elements, in the
order .NET enumerates them, and SHALL reach the browser's code as the class that holds one, each element hydrated by its
own type. An array with no element SHALL keep the length of every dimension.

#### Scenario: A grid a prefetch loaded

- **WHEN** a page's `PrefetchAsync` sets a rectangular field, and its `Build` reads an element, `Length` and `GetLength`
- **THEN** the browser's first build writes what the server wrote, where the document carried nothing of the field

#### Scenario: An array with no row

- **WHEN** a `new int[0, 3]` crosses
- **THEN** its `GetLength(1)` is 3 in the browser
