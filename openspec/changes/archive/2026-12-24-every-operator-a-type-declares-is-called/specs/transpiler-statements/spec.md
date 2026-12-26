## MODIFIED Requirements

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
