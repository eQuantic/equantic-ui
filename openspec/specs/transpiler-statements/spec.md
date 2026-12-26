# transpiler-statements Specification

## Purpose
How a statement's own semantics cross to the browser where JavaScript's statement of the same name
means something else: a lock's expression, a for loop's variable, a delegate called as a value.

## Requirements

### Requirement: A lock runs its expression

A `lock` statement SHALL evaluate its expression once, before its body, unless the expression only
reads a local, a parameter, a field or `this`.

#### Scenario: A gate made by a call

- **WHEN** browser-side code locks on `Gate()`, which counts its calls
- **THEN** `Gate` has been called once when the body runs, as in .NET

### Requirement: A for loop's variable is one per loop

A variable a `for` statement declares SHALL be one variable for the whole loop, so a closure created
in any iteration reads its current value, as .NET's does. A variable its initializer declares (`out
var n`) SHALL be one for the whole loop too, declared before the code that assigns it.

#### Scenario: Three closures

- **WHEN** a loop over `i` from 0 to 2 adds `() => i` to a list, and the three are called after it
- **THEN** they answer `3`, `3` and `3`, as in .NET

#### Scenario: An initializer's out variable

- **WHEN** a loop is written `for (int i = Seed(out var n); i < n; i++)`, `Seed` setting `n` to `2`,
  and adds `() => i * 10 + n` to a list
- **THEN** the two closures answer `22` each, as in .NET

### Requirement: A delegate value is called as the value its expression gives

A delegate invoked through any expression but a bare name (`fs[0]()`, `Make()()`, `box.Done()`, `pair.Item1()`) SHALL call
the value the expression gives. One a member holds SHALL be read as that member is, a tuple's item included, by its name
and by `ItemN`.

#### Scenario: A delegate from a list

- **WHEN** browser-side code calls `ops[1](ops[0](3))` over a local array of two lambdas
- **THEN** it answers what .NET answers

#### Scenario: A delegate in a tuple's item

- **WHEN** browser-side code calls `t.F(4)` and `t.Item1(4)` over `(Func<int, int> F, int N) t`
- **THEN** both answer what .NET answers, where the call was `t.f(4)` over an array and threw

### Requirement: A new object is a value of its own

`new object()` SHALL be a fresh value equal only to itself.

#### Scenario: Two objects

- **WHEN** browser-side code compares two `new object()` with `==`
- **THEN** the answer is `false`, as in .NET

### Requirement: A local function's out parameter reaches its caller

A local function with an `out` or `ref` parameter SHALL follow the callee contract every call site
unwraps, as a method's and a lambda's do: the out leaves the signature, and the function hands its
value and each out back in one object.

#### Scenario: A measuring helper

- **WHEN** a local function `int Measure(string s, out int length)` sets `length = s.Length` and is
  called as `Measure("abc", out var n)`
- **THEN** `n` is `3`, as in .NET

### Requirement: A declared variable keeps the type C# declared

A variable a local declaration or a `for` head declares SHALL be written with the type C# declared wherever TypeScript would infer a narrower one from its initializer: a type C# declared nullable, a `this` initializer, which TypeScript types as the class's polymorphic `this`, and a wider declared type.

#### Scenario: A for head that walks up from this

- **WHEN** a method declares `for (EmittedChain? at = this; at != null; at = at.Parent) depth++;`
- **THEN** the twin writes `for (let at: EmittedChain | null = this; …)`, and the runtime's `tsc` accepts it, where `let at = this` fails with TS2322

### Requirement: A using with no declaration writes the same module on every compile

A `using` whose resource is an expression and no declaration, `using (Open())`, SHALL hold the resource under one
fixed name the C# source cannot spell, in the block its lowering opens, so the same C# SHALL write the same module on
every compile, and a nested one SHALL hold and dispose its own.

#### Scenario: Two compiles of one using

- **WHEN** the same `using ((IDisposable?)null) { … }` is compiled twice
- **THEN** both write the same module, holding the resource as `const $disposable`; a name drawn from a fresh `Guid`
  wrote another one each time

#### Scenario: Two nested resources with no name

- **WHEN** `using (new Res(log, "a")) using (new Res(log, "b")) { log.Add("body"); }` runs
- **THEN** the log reads `body,b,a`, as in .NET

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
