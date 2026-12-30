## ADDED Requirements

### Requirement: A record writes its text through the PrintMembers it declares

A record that declares `PrintMembers(StringBuilder)`, and a record derived from one, SHALL write its text as C# does: its name, `{ `, what `PrintMembers` appends, a
space where it answers true, and `}`. A record of that chain that declares none SHALL print its base's first and its own members after, and a `base.PrintMembers(builder)`
SHALL append what the base's prints and answer whether it printed any, over a base that declares none too. A record that declares `ToString` SHALL keep it. A
record whose own code calls the `PrintMembers` C# writes SHALL find it. A `PrintMembers` of another shape is the app's own method, which the text SHALL NOT
call and which SHALL be called as any other.

#### Scenario: A member kept out of the text

- **WHEN** `record Secret(string Key) { protected virtual bool PrintMembers(StringBuilder b) { b.Append("***"); return true; } }` and `record Kept(string Key, int N) : Secret(Key)`
- **THEN** `new Secret("k")` prints `Secret { *** }` and `new Kept("k", 2)` prints `Kept { ***, N = 2 }`, as in .NET; they printed the key

#### Scenario: A method of the same name and another shape

- **WHEN** `record Shaped(int A) { public string PrintMembers(int depth) => "d" + depth; public string Say() => PrintMembers(2); }`
- **THEN** `new Shaped(1).Say()` answers `d2` and `new Shaped(1)` prints `Shaped { A = 1 }`, as in .NET

#### Scenario: One that prints nothing

- **WHEN** `record None(string Key) { protected virtual bool PrintMembers(StringBuilder b) => false; }`
- **THEN** `new None("k")` prints `None { }`, as in .NET

#### Scenario: A base that declares none

- **WHEN** `record Mid(int A, int B) : Low(A, 0.1f)` overrides it with `b.Append('['); var any = base.PrintMembers(b); b.Append(']'); return any;` over `record Low(int A, float F)`
- **THEN** `new Mid(1, 2)` prints `Mid { [A = 1, F = 0.1] }`, as in .NET
