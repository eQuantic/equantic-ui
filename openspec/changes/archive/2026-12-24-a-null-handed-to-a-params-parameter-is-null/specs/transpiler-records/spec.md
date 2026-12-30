# transpiler-records

## MODIFIED Requirements

### Requirement: A construction that skips a member leaves it to the constructor

A construction SHALL call the twin's constructor with the arguments of the C# constructor the call
binds, as the bound tree binds them: each in its parameter's place and evaluated in the order it is
written, a skipped optional parameter left to the constructor's default, an array passed whole to a
`params` parameter as it is, named or not, and the elements a call lists for one packed into its array. It SHALL
apply an object initializer to what the constructor built, once the constructor has returned, element by element in source order: an
assignment sets the member, a nested collection initializer adds each element to the collection the
member holds through the `Add` the bound tree binds (an extension's through its home, a collection's
own as every call to it lowers, a dictionary's pair and an `ICollection<T>` member's included), a nested
object initializer assigns into the object the member holds, and an entry is written through the
type's indexer. Every part of the initializer SHALL be evaluated in the caller's own function, in the
order C# evaluates it, so an `await` in an element, a value or a key runs in the method it was written
in, each element is applied before the next one's parts are evaluated, and the member an element
adds to or assigns into is read before that element's parts, as C# applies them. A struct's
zero (`default`, an array's slot, an OrDefault, and `new S()` through the implicit parameterless
constructor) SHALL be built without its constructor, running no initializer, no constructor and no
static constructor, a transpiled struct's from another assembly included, and a generic struct's
holding the zero of each of its type arguments (`default(Pair<int>).First` is 0).

#### Scenario: An object initializer sets one member

- **WHEN** `new Fields { N = 3 }` is built
- **THEN** its `Log` is `"x"` and its `N` is 3

#### Scenario: The object initializer's value is read after the initializers ran

- **WHEN** `var c = new Counted { B = Counted.N };`
- **THEN** `c.A` is `1` and `c.B` is `2`, as in .NET

#### Scenario: A nested collection initializer adds to what the member holds

- **WHEN** `record RBox { public List<int> Items { get; init; } = new() { 0 }; }` is built with
  `new RBox { Items = { 1, 2 } }`, or a class with the same member is
- **THEN** `Items.Count` answers `3`, as in .NET, and a dictionary member written `Map = { ["a"] = 1 }`
  keeps the entry it was initialized with

#### Scenario: A nested object initializer assigns into the member's object

- **WHEN** `var o = new ROuter { Inner = { Items = { 5 }, N = 3 } };` where `ROuter.Inner` is
  initialized with `new()` and `RInner.Items` with `new() { 1 }`
- **THEN** `o.Inner.Items.Count` is `2` and `o.Inner.N` is `3`

#### Scenario: A struct's zero

- **WHEN** `struct Tally { public int N; public Tally() { N = 3; } }` and
  `record struct Reading(int Id) { public string Unit { get; init; } = "kg"; }`
- **THEN** `new Tally().N` is `3`, `default(Tally).N` is `0`, `new Reading().Unit` is null and an
  array's `Reading` slot's `Unit` is null, as in .NET

#### Scenario: A params parameter

- **WHEN** `record Bag(params int[] Items) { public int Count => Items.Length; }`
- **THEN** `new Bag(1, 2, 3).Count` is `3`, `new Bag(new[] { 4, 5 }).Count` is `2` and `new Bag().Count` is `0`

#### Scenario: An awaited element

- **WHEN** an async method builds `new Holder { Items = { await G(), 4 } }`, where `G` yields and answers `3`
- **THEN** `Items.Count` is `2` and `Items[0]` is `3`, as in .NET, and the module parses

#### Scenario: An element is applied before the next is evaluated

- **WHEN** `record RLast` publishes itself in `RLast.Last` from its constructor, and is built with
  `new RLast { A = 1, B = RLast.Last.A }` or `new RLast { Items = { 1, RLast.Last.Items.Count } }`
- **THEN** `B` is `1` and `Items` is `1, 1`, as in .NET

#### Scenario: A member is read before the parts of the element that adds to it

- **WHEN** `GBox.Items` and `GBox.Inner` log their reads, and
  `new GBox { Items = { Note("a "), Note("b ") }, Inner = { N = Note("n ") } }` is built
- **THEN** the log is `get a get b inner n `, as in .NET

#### Scenario: Named arguments out of the signature's order, and a params array by name

- **WHEN** `record Pair(int A, int B)` is built with `new Pair(B: Log("b", 2), A: Log("a", 1))`, and
  `record Bag(int Tag, params int[] Items)` with `new Bag(1, Items: arr)` over a three-element array
- **THEN** the log reads `ba`, the pair holds `1` and `2`, and the bag's `Count` is `3`, as in .NET

#### Scenario: A struct's zero runs nothing

- **WHEN** `record struct P(int X, int Y) { public P(int a = 1) : this(a, a) { } }`, `struct Pair<T> { public int Count; }`
  and `struct Meter0 { public int V; static Meter0() { Log.Note("cctor "); } }`
- **THEN** `default(P)`, `new P()` and an array's slot are `(0, 0)`, `new Pair<string>()` is a zero whose `Count`
  steps to `1`, and neither `new Meter0()`, `default(Meter0)` nor an array of it runs the static
  constructor, as in .NET

#### Scenario: A struct of another assembly

- **WHEN** an app reads `default(CodeCollapse).Placeholder`, where the code engine's
  `record struct CodeCollapse(int FirstLine, int LastLine, bool Placeholder = true, string? Label = null)` is metadata
- **THEN** it is false, as in .NET, and so is an array's slot's and a `new CodeCollapse()`'s
