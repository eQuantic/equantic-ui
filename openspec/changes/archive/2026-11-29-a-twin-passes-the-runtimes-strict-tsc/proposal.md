## Why

Closes #1991 and #1992, two Bugs under #1587, found by #1897, whose focus manager is written once in C# and
transpiled into the runtime. Both are one family: a twin the runtime's strict `tsc` refuses.

- **A function that reaches itself (#1991).** `FocusManager.Landing` calls itself, and `PastEdge` does too. A twin
  leaves a method's return to inference, and TypeScript cannot infer a return that depends on the function itself, so
  `tsc` refused it (TS7023, and TS7022 for a local its result initializes). Two methods that call each other, and a
  local function that calls itself, were refused the same way.
- **A parameter nobody reads (#1992).** An app writes `onFocusChange: hasFocus => _heard++`. A method's unread
  parameter already took an underscore, which `noUnusedParameters` leaves alone, but a lambda, an anonymous method and a
  local function kept the name, and `tsc` refused it (TS6133). An anonymous method's parameters also said no type
  (TS7006), and two discards, `(_, _) => 0`, crossed with one name twice, which no module parses.

## What Changes

Nothing an app writes changes. Its twins now pass the runtime's strict `tsc`.

- **A function that reaches itself declares its return.** `Recursion` reads each function's calls once a compilation
  and answers whether a method or a local function reaches itself, directly or through others. Such a function's twin
  declares the return C# declares, by the one rule `MethodLowering.Returns` gives a class's, a component's, a record's and
  a struct's methods:
  - a task as the promise of its argument;
  - a reference C# lets be null as one that may be (`NullableReturn`);
  - a function that returns nothing says it only when its body is an expression of no value, since from a block
    TypeScript infers it without asking the function.

  Every other return is still left to inference.
- **A parameter the body never reads takes an underscore** and keeps its place, in a method, a component's method, a
  local function, a lambda and an anonymous method, by one rule (`UnreadParameters`), where there were three. The
  underscore meets no name the function holds, and a name that starts with one keeps it, so `(_, _)` is `_` and `__`.
  An anonymous method's parameters say their types as a lambda's do.

The runtime's transpiled components change where one of their methods reaches itself: ten returns are declared,
and one unread parameter is `_` where it was `__`.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `transpiler-expressions`: a function that reaches itself declares its return, and a parameter its body never reads
  crosses with an underscore in its place.

## Impact

- `ATwinPassesTheStrictTscTests` holds each case's twin: direct and mutual recursion, the app's own type and a nullable
  one, an async method, a method that returns nothing, a recursive local function, each unread parameter and the
  underscore's collisions. On main 14 of its 16 fail; the two that pass are the guards against saying too much.
- `AFunctionTheStrictTscReadsConformanceTests` runs each shape on both sides. On main the two discards fail.
- The `EmittedWalk` shape holds every case where the runtime's `tsc` reads it, and on main `tsc` refuses it with
  TS7023, TS7022, TS6133 and TS7006.
