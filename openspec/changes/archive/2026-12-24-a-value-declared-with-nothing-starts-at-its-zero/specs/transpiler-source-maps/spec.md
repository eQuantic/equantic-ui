# Spec delta

## MODIFIED Requirements

### Requirement: A body a lowering wraps maps statement by statement

The statements of a body the transpiler wraps in code of its own SHALL each map to their own C# line:
an iterator's body, which fills the buffer it returns. So SHALL a method's, a lambda's and a local function's
body with an `out` or a `ref` parameter, which nothing wraps. The lines the wrapper adds SHALL map to the declaration whose body it wraps.

#### Scenario: A method with an out parameter

- **WHEN** `public bool TryHalf(int value, out int half) { var doubled = value * 2; half = doubled / 4; return value % 2 == 0; }`
  is compiled, with a `ref` method, a lambda with an `out` parameter and a local function with one beside it
- **THEN** the map leads each statement of every body to its own C# line, where the first shared
  the wrapper's line and none had a segment

#### Scenario: A frame thrown inside a body with an out parameter

- **WHEN** a statement inside `TryHalf(int value, out int half)` throws, in the module a build bundles
  with the embedded Bun
- **THEN** the top frame leads, through the composed map, to the statement that threw, where it led to
  the method's head, and the caller's frame to the call

#### Scenario: An iterator's buffer

- **WHEN** `public IEnumerable<int> Evens(int limit)` yields from a loop, and is compiled
- **THEN** the buffer the body fills and the return of it map to the method's declaration, and each
  statement of the body to its own line, where the buffer's two lines had no segment
