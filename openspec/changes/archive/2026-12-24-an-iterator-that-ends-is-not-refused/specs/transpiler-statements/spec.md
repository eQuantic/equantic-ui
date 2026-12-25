## MODIFIED Requirements

### Requirement: A body that yields answers its sequence, whatever declares it

A method, an accessor, an operator or a local function whose own body yields SHALL answer the sequence its yields make,
in order, up to its end or its `yield break`. The body SHALL run when it is called, not as its sequence is read. What a
lambda or a local function inside it yields or returns SHALL be that function's, and the outer body SHALL go on filling
its own sequence after it. A variable of the app's own SHALL keep its value whatever it is named: a parameter of the
function, read or not, one it captures, and the variable of a loop, whether or not the loop converts its element. A body
that yields and holds a loop that runs and never ends SHALL be refused with EQ2005, whatever declares it and whether or not
that loop is the one that yields, and C#'s own flow graph SHALL say whether one does: a `break` leaves the loop it is written
in or the one its label names, a condition whose operands are constants, a pattern's and a `case`'s included, has the answer
they give, and what that answer keeps from running leaves nothing. A loop that throws, by a statement, by an expression or in
a `finally`, SHALL end unless a `catch` inside it is sure to take what it throws: one with no filter, of its type or of a base
of it. A throw the loop runs once, in what a `for` starts from, ends nothing, and neither does the arm that closes a `switch`
expression by taking every value, `_ => throw …`, `var other => throw …` or, over an `int`, `int other => throw …`, which says
that no value is left. An arm that takes all but a null, `{ } other => throw …` over a `string`, is a way out. A method the
loop calls is not read: one that only ends by what that method throws is refused, unless a `catch` around the call leaves the
loop, whether it is written inside the loop or around it. A loop with a `catch` around it that calls nothing, and runs nothing
else that can throw, is not left by it. A body the compiler has no model of is not asked.

#### Scenario: A local function that yields

- **WHEN** `var most = 3; IEnumerable<int> Upto(int n) { for (var i = 0; ; i++) { if (i > n || i == most) yield break; yield return i; } }`
  is read as `string.Join(",", Upto(10))`
- **THEN** it answers `0,1,2`, as .NET does, where the module did not load

#### Scenario: One iterator inside another

- **WHEN** `IEnumerable<int> Outer() { yield return 1; IEnumerable<int> Inner() { yield return 2; yield return 3; } foreach (var x in Inner()) yield return x * 10; yield return 4; }`
  is read as `string.Join(",", Outer())`
- **THEN** it answers `1,20,30,4`, as .NET does

#### Scenario: A loop inside it that converts its element

- **WHEN** `public IEnumerable<long> Of(int[] xs) { foreach (long seq in xs) yield return seq; }` is read as
  `string.Join(",", Of(new[] { 1, 2 }))`
- **THEN** it answers `1,2`, as .NET does

#### Scenario: An operator that yields

- **WHEN** `public record Pair(int A, int B)` declares
  `public static IEnumerable<int> operator *(Pair p, int times) { for (var i = 0; i < times; i++) { yield return p.A; yield return p.B; } }`
  and `string.Join(",", new Pair(1, 2) * 2)` runs
- **THEN** it answers `1,2,1,2`, as .NET does

#### Scenario: A variable named `_seq`

- **WHEN** `IEnumerable<int> Parts(int _seq) { yield return 1; yield return _seq; }` is read as `string.Join(",", Parts(7))`
- **THEN** it answers `1,7`, as .NET does

#### Scenario: A parameter the body never reads

- **WHEN** `IEnumerable<int> Of(int seq) { yield return 1; yield return 2; }` is read as `string.Join(",", Of(7))`
- **THEN** it answers `1,2`, as .NET does, where the module did not load

#### Scenario: A local function that never ends

- **WHEN** `IEnumerable<int> Naturals() { var i = 0; while (true) yield return i++; }` is declared inside a method
- **THEN** the build refuses it with EQ2005

#### Scenario: A loop left by its label, or by a throw

- **WHEN** `outer: while (true) { for (var i = 0; ; i++) { if (i == 2) break outer; yield return i; } }` is an iterator's body, or
  `while (true) yield return xs[i++] ?? throw new InvalidOperationException();`
- **THEN** each builds, and answers `0,1` and .NET's exception

#### Scenario: A break that is another loop's

- **WHEN** an iterator's body is `while (true) { foreach (var (a, b) in pairs) { if (a == 1) break; } yield return 1; }`
- **THEN** the build refuses it with EQ2005, where it built and the tab hung

#### Scenario: A throw a catch may not take

- **WHEN** an iterator's body is `while (true) { try { if (i == 2) throw new InvalidOperationException("done"); } catch (FormatException) { } yield return i++; }`
- **THEN** it builds, and the browser answers .NET's exception

#### Scenario: A loop that ends by what a method throws, inside a `try`

- **WHEN** an iterator's body is
  `try { while (true) read.Add(left.Dequeue()); } catch (InvalidOperationException) { } foreach (var x in read) yield return x;`
- **THEN** it builds and answers what the queue held, as .NET does, while `try { while (true) i++; } catch (Exception) { }` in its
  place is refused with EQ2005

#### Scenario: A throw in a `finally`

- **WHEN** an iterator's body is
  `while (true) { try { yield return n; } finally { if (n++ > 2) throw new InvalidOperationException("done"); } }`
- **THEN** it builds, and the browser answers .NET's exception

#### Scenario: An iterator declared inside a `try` or a `foreach` of the method around it

- **WHEN** `foreach (var x in xs) { IEnumerable<int> Twice() { yield return x; yield return x; } total += Twice().Sum(); }` runs
- **THEN** it builds and answers as .NET does, since what is around the method's code is not the iterator's

#### Scenario: A switch expression that names every value

- **WHEN** an iterator's body is `while (true) yield return (i++ % 2) switch { 0 => "a", 1 => "b", _ => throw new InvalidOperationException() };`
- **THEN** the build refuses it with EQ2005, since the arm that never runs ends nothing
