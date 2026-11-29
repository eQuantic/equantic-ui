## ADDED Requirements

### Requirement: A function that reaches itself declares its return

A method or a local function whose body reaches itself through its calls, directly or through other functions, SHALL
declare in its twin the return C# declares: a task as the promise of its argument, and a reference C# lets be null as
one that may be. A function that returns nothing SHALL say so only when its body is an expression of no value. Every
other return SHALL be left to inference.

#### Scenario: A method that calls itself

- **WHEN** a method returning `int` calls itself in its body
- **THEN** its twin declares `: number`, and the runtime's `tsc` reads the module without TS7023 or TS7022

#### Scenario: Two methods that call each other

- **WHEN** `IsEven` calls `IsOdd` and `IsOdd` calls `IsEven`
- **THEN** both twins declare `: boolean`

#### Scenario: A method that does not reach itself

- **WHEN** a method calls no function that calls it back
- **THEN** its twin declares no return

### Requirement: A parameter its body never reads takes an underscore

A parameter of a method, a local function, a lambda or an anonymous method that its body never reads SHALL cross with an
underscore in front of its name, in its place, so the function keeps its arity. The name SHALL meet no other name the
function holds, and a name that starts with an underscore SHALL keep it when nothing else holds it. An anonymous
method's parameters SHALL say their types.

#### Scenario: A lambda that ignores its argument

- **WHEN** an app writes `Action<bool> hear = hasFocus => _heard++`
- **THEN** its twin is `(_hasFocus: boolean) => …`, the runtime's `tsc` reads it without TS6133, and it runs as C# does

#### Scenario: Two discards

- **WHEN** a lambda is written `(_, _) => 7`
- **THEN** its parameters cross as `_` and `__`, and the lambda answers 7 as C# does
