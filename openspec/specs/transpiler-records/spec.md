# transpiler-records Specification

## Purpose
How eqc builds the twin of a record, a struct or a class: its constructor, and what each member
starts as.

## Requirements

### Requirement: A member starts as its declaration says

A twin's constructor SHALL be the C# constructor: it SHALL take that constructor's parameters, give
each member the value its declaration gives it (the positional parameter it is made from, or a
property's or a field's initializer, converted as the expression it is, or its type's default when it
declares none), run every initializer on every construction in declaration order, and then run the
constructor's body. A derived record's initializers SHALL run before its base's constructor, as in
.NET.

#### Scenario: A field initializer

- **WHEN** `record Fields { public string Log = "x"; }` is built with `new Fields()`
- **THEN** its `Log` is `"x"`, as in .NET

#### Scenario: A decimal and a long property

- **WHEN** `record Props { public decimal Price { get; init; } = 1.5m; public long Count { get; init; } = 5; }`
- **THEN** `(new Props().Price + 1m).ToString()` answers `2.5` and `(new Props().Count + 1L).ToString()` answers `6`

#### Scenario: A fresh collection per construction

- **WHEN** a property is initialized with `= new()` and two instances are built
- **THEN** adding to one instance's collection leaves the other's empty

#### Scenario: Every initializer runs, whatever the object initializer sets

- **WHEN** `record Counted { public static int N; public int A = ++N; public int B { get; init; } = ++N; }`
  is built with `new Counted { B = 10 }`
- **THEN** `Counted.N` is `2`, `A` is `1` and `B` is `10`, as in .NET

#### Scenario: A derived record's initializers run before its base's constructor

- **WHEN** `record Base0 { public int P = Log.Note("base-init "); public Base0() { Log.Note("base-ctor "); } }`
  and `record Derived(int X) : Base0 { public int Q = Log.Note("derived-init "); }` are built with `new Derived(1)`
- **THEN** the log reads `derived-init base-init base-ctor `, as in .NET

#### Scenario: An explicit constructor's body

- **WHEN** `record ExplicitCtor { public int A { get; init; } public int B = 7; public ExplicitCtor(int a) { A = a * 2; } }`
- **THEN** `new ExplicitCtor(3).A` answers `6` and its `B` answers `7`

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

### Requirement: A default and a base clause read the constructor's parameters

A member default and a base clause's arguments SHALL read a primary-constructor parameter as that
parameter, before any member of the instance is set.

#### Scenario: An initializer reads a positional parameter

- **WHEN** `record Tagged(int Id) { public string Tag = "#" + Id; }`
- **THEN** `new Tagged(4).Tag` answers `#4`

#### Scenario: A base clause computes from a parameter

- **WHEN** `record Offset(int X) : Measure(X + 1)` with `record Measure(int Value)`
- **THEN** `new Offset(3).Value` answers 4, and building it throws nothing

### Requirement: A record's and a struct's members lower as a class's do

A record's and a struct's method, operator, conversion and computed property SHALL be lowered
through the same lowering as a class's members, their own and a default an interface supplies: an
async method SHALL run as an async function, an iterator SHALL return its sequence, an `out` or
`ref` parameter SHALL be the caller's variable, and a variable an expression body's pattern binds SHALL
be declared before its use. A parameter SHALL be declared by the name every reference to it uses.
Whether a method is async SHALL be decided by its `async` modifier or its return type's symbol, never
by the type's name, and a getter that yields SHALL return its sequence.

#### Scenario: An async method and an iterator

- **WHEN** `record R(int V)` declares `async Task<int> Own() => await Task.FromResult(V);` and
  `IEnumerable<int> Mine() { yield return V; yield return V + 1; }`
- **THEN** `await new R(3).Own()` answers 3 and `string.Join(",", new R(3).Mine())` answers `3,4`, as in .NET

#### Scenario: A pattern variable in an expression body

- **WHEN** `struct SE` declares `public override bool Equals(object o) => o is SE m && m.V == V;`
- **THEN** `new SE(1).Equals(new SE(1))` answers true, and `List<SE>.Remove(new SE(1))` removes it

#### Scenario: A return type named like a task

- **WHEN** `record R(int V)` declares `TaskItem First() => new TaskItem(V);` with `record TaskItem(int N)`
- **THEN** `new R(4).First().N` answers 4, the method not being async

#### Scenario: A reserved parameter name

- **WHEN** a record's method takes `int package` or `int @class`
- **THEN** it runs, the parameter declared as `package$` or `class$`, the name every use of it has

### Requirement: A record's twin says what C# declares

A record's twin SHALL annotate a nullable delegate as a function that may be missing, and SHALL
import every runtime name its annotations use, `Decimal` included.

#### Scenario: A record with a fold label and an amount

- **WHEN** a record has a `decimal Amount`, a method returning `(decimal Net, decimal Tax)`, and a
  parameter `Func<int, string>? label`
- **THEN** its module imports `Decimal`, the method is annotated `[Decimal, Decimal]`, and the
  parameter `((value: number) => string) | null`

#### Scenario: A tuple holding an enum

- **WHEN** a record's method returns `(Side Side, int Line)`, `Side` an enum of the app
- **THEN** it is annotated `[string, number]`, the member string the enum crosses as

### Requirement: Every deconstruction reads a record or a struct through its Deconstruct

A deconstruction SHALL bind each part the way the bound tree says .NET does, in every shape it takes:
a declaration (`var (a, b) = p`, `(var a, var b) = p`), an assignment (`(a, b) = p`), a mixed one
(`(var a, b) = p`) and a `foreach (var (a, b) in ps)`. A tuple and a dictionary's pair SHALL bind by
position. Any other value SHALL bind through the `Deconstruct` each level calls: a record's own and a
BCL type's by the members its out parameters name, and one the app wrote by calling it. A nested
deconstruction SHALL bind each level by its own type, and a discard SHALL bind nothing.

#### Scenario: Existing locals

- **WHEN** browser-side code declares `int a, b;` and writes `(a, b) = new Point(1, 2)`
- **THEN** `a` is `1` and `b` is `2`, as in .NET

#### Scenario: A declaration written as a tuple, and a loop

- **WHEN** browser-side code writes `(var a, var b) = new Point(1, 2)`, or sums `a * 10 + b` over
  `foreach (var (a, b) in new[] { new Point(1, 2), new Point(3, 4) })`
- **THEN** it reads `12`, and the loop's sum is `46`, as in .NET

#### Scenario: A struct's own Deconstruct

- **WHEN** a struct's `Deconstruct(out double celsius, out double fahrenheit)` computes the second
  part, and browser-side code writes `var (c, f) = new Temperature(100)`
- **THEN** `c + f` is `312`, as in .NET

#### Scenario: A nested deconstruction

- **WHEN** browser-side code writes `var ((x1, y1), (x2, y2)) = new Line(new Point(1, 2), new Point(3, 4))`
- **THEN** the four names hold `1`, `2`, `3` and `4`, as in .NET

### Requirement: A static field store lives on the type

A static property whose accessors use `field` SHALL keep its store on the type, in a component, a
plain class and a record alike, and a record SHALL carry such a property with its accessors.

#### Scenario: A record's halving setter

- **WHEN** browser-side code sets `Shapes.Half = 9` on a record declaring
  `public static int Half { get; set => field = value / 2; }` and reads it back
- **THEN** it reads `4`, as in .NET

### Requirement: A static store starts as its declaration says

A static property's store SHALL start as its initializer, written into the store directly, or as its
type's default when it declares none, in a component, a plain class and a record alike, before any
code writes it.

#### Scenario: An initializer behind a doubling setter

- **WHEN** a class declares `public static int Total { get; set => field = value * 2; } = 5;`
- **THEN** reading `Total` before any write answers `5`, as in .NET

#### Scenario: No initializer

- **WHEN** a component declares `public static int Hits { get; set; }`
- **THEN** reading `Hits` before any write answers `0`, as in .NET

### Requirement: A copy runs nothing

A `with` expression SHALL copy the record's members and then set the members it names, running no
initializer and no constructor, as .NET's copy does, through the twin's own copy for a struct and for a
record whose twin eqc writes in a namespace of the vocabulary. A record whose chain declares a copy
constructor SHALL be copied through it, as C#'s `with` is: a level whose copy constructor is
synthesized copies its own members after its base's step, and a declared one starts the level's
members at their zero, runs its base's step with what its `: base(…)` passes, and then its body. An
assignment to `this` in a struct SHALL copy the value's state onto the instance.

#### Scenario: A with over a counted record

- **WHEN** `var s = new Counted(); var t = s with { A = 5 };`
- **THEN** `Counted.N` is `2`, `t.A` is `5` and `t.B` is `2`, as in .NET

#### Scenario: A with over a struct and over the code engine's record

- **WHEN** `struct Pt { public int X; public int Y; public int Sum() => X + Y; }` is copied with `a with { Y = 5 }`,
  and `CodeLanguageRules.Default with { LineComment = "--", IndentWidth = 2 }`
- **THEN** the copy's `Sum()` answers, and the rules hold `--` and `2` while `CodeLanguageRules.Default` keeps `4`

#### Scenario: An assignment to this

- **WHEN** `struct P5 { public int X, Y; public P5(int x) { this = default; X = x; } public void Reset() { this = new P5(9); } }`
- **THEN** `new P5(3)` holds `3` and `0`, and `Reset()` leaves `9` and `0`, as in .NET

#### Scenario: A declared copy constructor over a base that declares one

- **WHEN** `record Base1 { public int B = 7; public int Copied; protected Base1(Base1 o) { Copied = o.B + 100; } }`
  and `record Derived1 : Base1 { public int D = 3; protected Derived1(Derived1 o) : base(o) { D = o.D * 10; } }`,
  and `x.B = 1; var y = x with { };` over a `new Derived1()`
- **THEN** `y` holds `B = 0`, `Copied = 101` and `D = 30`, as in .NET

#### Scenario: A deep copy a copy constructor writes

- **WHEN** a record's copy constructor builds its own list from the original's, and the copy's list is added to
- **THEN** the original's list keeps its count

### Requirement: Every constructor a record or a struct declares is reached or refused

A twin SHALL reach each constructor a record or a struct declares by the counts of arguments it
takes, its optional parameters counted. A constructor that does its own work (the primary one, or an
explicit one that does not chain with `: this(…)`) SHALL bind its parameters, set the members, call
its base's constructor with its own arguments and run its body. One that chains with `: this(…)` SHALL
evaluate the chain's arguments from the arguments that arrived, give a parameter the chain leaves out
its default, run the constructor it chains to, and then its own body, even when that constructor's
body returns early. Every argument of a chain and of a base's constructor SHALL land in its
parameter's place and be evaluated in the order it is written, a base clause's where the primary
constructor's parameters are in scope, and a variable an argument declares (`out var n`) SHALL be
declared where it is evaluated. A constructor's parameters SHALL be variables its body may assign. A
record's copy constructor is no branch, and `new` never reaches it. eqc SHALL refuse with EQ1009,
naming it, a constructor that takes a count of arguments another constructor takes too, one that
chains to a constructor that chains in turn, and one that chains `: this()` to a struct's implicit
constructor beside constructors of its own.

#### Scenario: An alternate with an optional parameter

- **WHEN** `record Box3(int A, int B, int C) { public Box3(int a, int b = 5) : this(a, b, 0) { } }`
- **THEN** `new Box3(1)` prints `Box3 { A = 1, B = 5, C = 0 }`, `new Box3(1, 2)` sets `B` to `2`, and
  `new Box3(1, 2, 3)` reaches the primary constructor

#### Scenario: A parameter the chain leaves out

- **WHEN** `record Opt(int A, int B = 4, int C = 6) { public Opt(string s, string t, string u, string v) : this(s.Length, C: t.Length) { } }`
- **THEN** `new Opt("ab", "c", "d", "e")` prints `Opt { A = 2, B = 4, C = 1 }`, as in .NET

#### Scenario: Two constructors of one count

- **WHEN** `record Pair(int A, int B)` declares `Pair(int a) : this(a, a)` and `Pair(string s) : this(s.Length, 0)`
- **THEN** the build fails with EQ1009, naming `Pair(string s)`

#### Scenario: Two constructors with bodies

- **WHEN** `struct Money { public decimal A; public string C; public Money(decimal a) { A = a; C = "EUR"; } public Money(decimal a, string c) { A = a; C = c; } }`
- **THEN** `new Money(1.5m)` holds `1.5` and `EUR`, `new Money(2m, "USD")` holds `2` and `USD`, and
  `default(Money).C` is null, as in .NET

#### Scenario: A derived record's constructors, each with its base's arguments

- **WHEN** `record Rect : Shape` declares `Rect(int side) : base("square")`, `Rect(int w, int h) : base("rect" + (w * h))`
  and `Rect() : this(1)`, over `record Shape(string Kind)`, each logging its initializers and bodies
- **THEN** `new Rect(2).Kind` is `square`, `new Rect(2, 3).Kind` is `rect6`, `new Rect().W` is `1`, and the
  log of initializers, base constructors and bodies reads as .NET's

#### Scenario: A root that returns early

- **WHEN** `record Early` declares `Early(int a) { A = a; if (a < 0) return; Trail += "body "; }` and
  `Early() : this(-1) { Trail += "alt"; }`
- **THEN** `new Early().Trail` is `alt`, as in .NET

#### Scenario: Two constructors with bodies and one count

- **WHEN** `record Twins` declares `Twins(int a) { A = a; }` and `Twins(string s) { A = s.Length; }`
- **THEN** the build fails with EQ1009, naming `Twins(string s)`

#### Scenario: A base's arguments by name, and a base clause naming a constant

- **WHEN** `record Square : Shape { public Square() : base("square", Color: "red") { } }` over
  `record Shape(string Kind, int Sides = 0, string Color = "black")`, and
  `record Circle3(double Radius) : Shape3(DefaultKind)` with `public const string DefaultKind = "circle";`
- **THEN** `new Square()` holds `Sides` `0` and `Color` `red`, and `new Circle3(1).Kind` is `circle`, as in .NET

#### Scenario: A chain's out variable, and a parameter the body assigns

- **WHEN** `record Size(int W, int H) { public Size(string text) : this(int.TryParse(text, out var n) ? n : 0, n) { } }`
  and `record Tag(string Name) { public Tag(string raw, bool trim) : this(raw) { raw = raw.Trim(); Clean = raw; } … }`
- **THEN** `new Size("4")` is `4` by `4`, and `new Tag(" x ", true).Clean` is `x`, as in .NET

#### Scenario: A record's own copy constructor

- **WHEN** `record Doc { public Doc(int capacity) { … } protected Doc(Doc original) { … } }`
- **THEN** the build succeeds and `new Doc(2)` runs the first one

### Requirement: A record compares and prints as .NET does

A record's equality SHALL compare its runtime type, what its base compares, and every instance field
it declares, a private one, a property's store and a field-like event's delegate included. Its text SHALL name the members .NET's
`PrintMembers` writes, in its order: its base's members first, then the properties its positional
parameters make, then its public fields and its public properties with a getter, whatever the
getter's own accessibility, in declaration order, a computed one included and an override of a property
its base prints left to the base, each once, and `Name { }` for a record with none.

#### Scenario: A derived record against its base

- **WHEN** `record Animal(string Name);` and `record Dog(string Name, string Breed) : Animal(Name);`
- **THEN** `new Animal("a") == new Dog("a", "b")` is false, `new Dog("a", "b") == new Dog("a", "b")`
  is true, and `new Dog("Rex", "Lab")` prints `Dog { Name = Rex, Breed = Lab }`

#### Scenario: A record with no member

- **WHEN** `record Unit;`
- **THEN** `new Unit()` prints `Unit { }`

#### Scenario: A private field and a computed property

- **WHEN** `record Secret(int Shown) { private int _hidden = Shown * 2; public int Hidden => _hidden; }`
- **THEN** `new Secret(2)` prints `Secret { Shown = 2, Hidden = 4 }` and equals `new Secret(2)`

#### Scenario: A getter of its own accessibility, and an override

- **WHEN** `record R { public int Hidden { private get; set; } = 3; public int Shown { get; set; } = 4; }`, and
  `record Derived : Base { public override int V { get; init; } = 2; public int W { get; init; } = 3; }` over
  `record Base { public virtual int V { get; init; } = 1; }`
- **THEN** `new R()` prints `R { Hidden = 3, Shown = 4 }` and `new Derived()` prints `Derived { V = 2, W = 3 }`, as in .NET

### Requirement: A value whose type writes no text writes its full name

A plain class or a plain struct whose type declares no `ToString`, and derives none from a base the app
declares, SHALL write its type's full name as its text, as `Object.ToString` and `ValueType.ToString`
do: its namespace, then the types it is nested in and its own name, joined by `+`. A record SHALL keep
the text it synthesizes, and a type that declares `ToString`, or derives it, SHALL keep its own. A
generic type is outside this requirement: its name carries type arguments the browser does not hold.

#### Scenario: A plain struct and a plain class

- **WHEN** `public struct Pt { public int X; }` and `public class Plain { }` are declared in `My.App`
- **THEN** `new My.App.Pt().ToString()` writes `My.App.Pt` and `new My.App.Plain().ToString()` writes
  `My.App.Plain`, where the twins wrote `Pt { X = 0 }` and `[object Object]`

#### Scenario: A nested struct

- **WHEN** `public class Outer { public struct In { public int Y; } }` is declared in `My.App`
- **THEN** `new My.App.Outer.In().ToString()` writes `My.App.Outer+In`

#### Scenario: A class over a base that writes its own text

- **WHEN** `class Named { public override string ToString() => "named"; }` and `class FromNamed : Named { }`
- **THEN** both write `named`, and a class over a plain base writes its own full name

### Requirement: A positional parameter whose property the record declares is one member

A member a record's body declares under a positional parameter's name SHALL replace the property the
record would have made of that parameter: the twin SHALL hold, compare, copy, print and deconstruct it
once, as the declared member, which the parameter initializes.

#### Scenario: A settable property over a parameter

- **WHEN** `sealed record Box(int X, int Y) { public int X { get; set; } = X; }`
- **THEN** its module loads, `new Box(1, 2)` prints `Box { Y = 2, X = 1 }`, setting `X` to `5` reads
  back `5`, and `var (x, y) = new Box(3, 4)` binds `3` and `4`

### Requirement: Every record and struct has a twin, and a plain class a module

eqc SHALL write a twin for every record and every struct whatever it declares, a record that declares
only methods, only an indexer or nothing included, and a module for every top-level plain class whatever
it declares, so that every module naming such a type imports one that exists. A partial declaration
that declares nothing beside another declaration of its type (alone, it is the whole type, and gets
its twin or its module), a static class, a nested class, a class marked `[ServerOnly]` or
`[RuntimeProvided]`, and a class whose chain of bases reaches an attribute, an exception or a type that
never crosses SHALL get no plain-class module, and no module SHALL import one for them. The chain of
base classes decides, by symbol, an interface never on it, not the name a class or its base has, and the
parser and the resolver read one rule. A name SHALL be a module wherever any declaration of it is one:
a nested class or a refused class of a component's name leaves the component's import as it is. A
record or a struct marked `[ServerOnly]`, or a record over one, SHALL get no twin.

#### Scenario: A partial type declared once and empty

- **WHEN** `public partial class Hollow { }` and `public partial struct Lone { }` are each the only
  declaration of their type
- **THEN** `new Hollow() is Hollow` is true, and `default(Lone)` and `new Lone()` are `Lone`s, as in .NET

#### Scenario: A record with only a method, extended

- **WHEN** `record Animal { public string Kind() => "animal"; }` and `record Dog : Animal;`
- **THEN** `new Dog() is Animal` is true and `new Dog().Kind()` answers `animal`, as in .NET

#### Scenario: A class with no member

- **WHEN** `class Mute : IGreeting { }` where `IGreeting` declares `string Greet() => "hello";`, and
  another module constructs it
- **THEN** that module imports `./Mute`, the module exists, and `((IGreeting)new Mute()).Greet()`
  answers `hello`, as in .NET

#### Scenario: An exception three levels down

- **WHEN** `class Failure : Exception { }`, `class Retry : Failure { }` and `class LastRetry : Retry { }`,
  across files, and `class Underline : Mark { }` over `class Mark : System.Attribute { }`
- **THEN** none of them gets a module and no module imports one, while `class FakeException { }`,
  which derives from no exception, gets its own

#### Scenario: A component beside a nested class of its name

- **WHEN** a component `Header` and `class Api { public class Header { } }` in another file
- **THEN** a module that builds `new Header()` imports `./Header`

#### Scenario: A class over an interface named like an attribute, and a server-only struct

- **WHEN** `class ColorAttribute : IProductAttribute { }` over `interface IProductAttribute { }`, and
  `[ServerOnly] struct TokenHasher` over HMACSHA256
- **THEN** `ColorAttribute` gets a module that its users import, and `TokenHasher` gets no twin and no diagnostic

### Requirement: An instance indexer reaches its twin

An instance indexer of a type whose twin eqc writes SHALL be its twin's `item` method for the getter
and `setItem` for the setter, which answers the value it wrote, and every element access bound to it
SHALL call them: a read, a write, a compound assignment, a step of any type, a coalescing
assignment, a null-conditional access, a deconstruction's target, a key from the end (`^n`, at the count
its type names) and an object initializer's entry, its receiver and keys evaluated once each, each key
in its parameter's place, an omitted optional key as its default and a `params` key packed as C# packs
it. An assignment through it SHALL answer the value it assigned, whatever the setter does with its copy.
eqc SHALL refuse with EQ1007 a second indexer, or any member the twin holds on `item` or `setItem`
beside one, in the same type; an explicit implementation of an interface's indexer holds those names,
and the type's own indexer beside it takes names of its own.

#### Scenario: A computed indexer

- **WHEN** `record Grid { public int this[int i] => i * 2; }` and `record Board { public int this[int r, int c] => r * 10 + c; }`
- **THEN** `new Grid()[3]` answers `6` and `new Board()[2, 3]` answers `23`

#### Scenario: A setter that returns early, a compound and a step

- **WHEN** an indexer's setter counts its calls and returns early for a negative value
- **THEN** `c[2] = 1; c[2] += 5; c[2]++; ++c[2];` leaves `c[2]` at `8` with four calls, and
  `var y = (c[1] = -1);` answers `-1`, as in .NET

#### Scenario: Two indexers

- **WHEN** a class declares `this[int i]` and `this[string s]`
- **THEN** the build fails with EQ1007, naming the indexer

#### Scenario: An optional key, a named key and a key from the end

- **WHEN** `this[int row, int col = 0]` is written with `g[1] = 5` and read with `g[col: 1, row: 2]`, and
  `r[^1]` reads and writes a type with `Count` and `this[int]`
- **THEN** each reaches the cell .NET reaches

#### Scenario: A step of an enum, a swap and a clamping setter

- **WHEN** an indexer of an enum is stepped with `m[0]++`, `(g[0], g[1]) = (g[1], g[0])` swaps two entries,
  and a setter that clamps its `value` is assigned with `var y = (g[0] = 250)`
- **THEN** the module loads, each answers as in .NET, and `y` is `250`

### Requirement: A type's statics initialize as .NET runs them

A type whose statics can observe one another (an initializer that is not a constant, or a static
constructor) SHALL start every static at its type's zero, then run the initializers in declaration
order, then the static constructor's body, once, the first time one of its statics is read or written;
a record, a struct, a class, a static class and a component alike. A type that declares a static
constructor SHALL run it before its first instance and the first use of any of its static members, a
method, a computed property and an operator included. A static with no initializer SHALL hold its
type's zero in a type of any kind. The statics SHALL initialize in declaration order across fields,
properties and field-like events. The static constructor's body SHALL run in a function of its own after
the initializers, a re-entrant access during the initialization seeing what C# sees, and a failure SHALL
be kept and thrown as a TypeInitializationException at every use. A static whose initializer C# folds to
a constant SHALL be its value. A component's static constructor SHALL never be its instance constructor.

#### Scenario: An initializer reads a static declared after it

- **WHEN** `record Chain { public static int A = B + 1; public static int B = 2; }`
- **THEN** `Chain.A` is `1` and `Chain.B` is `2`, as in .NET

#### Scenario: A static instance built before a static it reads

- **WHEN** `record Early { public static Early First = new(); public static int Seed = 3; public int Value = Seed * 2; }`
- **THEN** `Early.First.Value` is `0` and `new Early().Value` is `6`, as in .NET

#### Scenario: A static the static constructor sets

- **WHEN** `class Catalog { public static List<string> Names; public static int Size { get; private set; } static Catalog() { Names = new List<string> { "a", "b" }; Size = Names.Count; } }`
- **THEN** `Catalog.Size` read first answers `2`, and `Catalog.Names[1]` answers `b`

#### Scenario: A static method and the first instance

- **WHEN** `class Pinger { static Pinger() { Log.Note("cctor "); } public static int Ping() { Log.Note("ping "); return 1; } }`
  and `class Maker { static Maker() { Log.Note("cctor "); } public Maker() { Log.Note("ctor "); } }`
- **THEN** two calls of `Pinger.Ping()` log `cctor ping ping ` and two `new Maker()` log `cctor ctor ctor `, as in .NET

#### Scenario: Two types whose statics read each other

- **WHEN** `class Ping { public static int A = Pong.B + 1; }` and `class Pong { public static int B = Ping.A + 10; }`,
  and `Ping.A` is read first
- **THEN** `Ping.A` is `11` and `Pong.B` is `10`, as in .NET

#### Scenario: A static constructor that returns early, and one that throws

- **WHEN** `static Config() { Seen = "cctor"; if (X > 0) return; Seen = "late"; }`, and a static whose initializer throws
- **THEN** `Config.X` reads `5` and `Seen` `cctor`, and every read of the other type throws a
  TypeInitializationException, as in .NET

#### Scenario: A property before a field, and a constant read before it is declared

- **WHEN** `static int Base { get; } = Compute();` above `static readonly int Doubled = Base * 2;`, and
  `static readonly int Max = Default * 2;` above `const int Default = 50;`
- **THEN** `Doubled` is twice `Base`, and `Max` is `100`, as in .NET

### Requirement: A record's or a struct's members on one name are refused

A record's or a struct's twin holds the state of each instance as properties of its own and its
methods and computed properties on its prototype, one member per name. eqc SHALL refuse with EQ1007,
naming both, two instance members of a record or a struct that land on one name: two states, or a
state and a method or a computed property. A member the body declares under a positional parameter's
own name is that parameter's property, one member. An abstract property SHALL hold no state, and a
primary constructor's parameter of a class or a struct SHALL be held by an instance only when a member
reads it outside an initializer.

#### Scenario: A captured parameter and a property of its name

- **WHEN** `struct S(int x) { public int X { get; } = x * 2; public int Raw() => x; }`, or
  `readonly struct Money(decimal amount) { public decimal Amount => amount; }`
- **THEN** the build fails with EQ1007, naming both members

#### Scenario: A parameter read only by an initializer, and an abstract property

- **WHEN** `readonly struct Point2(int x, int y) { public int X { get; } = x; public int Y { get; } = y; }`, and
  `record Circle2(double R) : Shape2 { public override string Name => "circle"; }` over
  `abstract record Shape2 { public abstract string Name { get; } }`
- **THEN** both build, `new Point2(3, 4)` holds `3` and `4`, and `new Circle2(2).Name` is `circle`, as in .NET

### Requirement: A deconstruction's part is converted to its target's type and written by what its target is

A deconstruction SHALL write each part as C# writes it: converted to its target's type through the
conversion the bound tree names for that part, and written by what the target is. A dictionary's
entry SHALL be written by its class, its receiver and key evaluated before the value, and a part a
declaration or a loop converts SHALL be declared in its own type. A deconstruction whose parts need
neither SHALL keep its destructuring.

#### Scenario: A dictionary's entries as targets

- **WHEN** browser-side code writes `(map["a"], map["b"]) = new Point(1, 2)` over a
  `Dictionary<string, int>`
- **THEN** `map["a"]` is `1` and `map["b"]` is `2`, as in .NET, where the module did not parse

#### Scenario: An int part into a long

- **WHEN** browser-side code writes `long total; int n; (total, n) = new Point(1, 2);` and then
  `(total + 1L).ToString()`
- **THEN** it answers `2`, as in .NET, where the long arithmetic threw

#### Scenario: A converted declaration and a converted loop

- **WHEN** browser-side code writes `(long t, int m) = pair` for an `(int, int)` pair, and sums
  `a * 10 + b` over `foreach ((long a, int b) in pairs)`
- **THEN** both compute in long, as in .NET

### Requirement: A record's property that can be overridden or uses field keeps a store of its own

A record's or a struct's auto-property declared `virtual` or `override`, and its property with a
backing field and an accessor of its own (one that uses `field`, or that writes one accessor and
leaves the other to the compiler), SHALL keep its value in a store of its own that accessors on the
twin's prototype read and write, the twin's constructor starting the store and never the property, and
an override that declares one accessor of a property whose base has both SHALL forward the other to its
base. The store SHALL be what the record's equality compares and its hash combines, as .NET compares
a backing field, what a struct's zero zeroes, and what `with` copies before it writes the members the
patch names through their setters. A twin that keeps a store SHALL write it in JSON under its
property's name.

#### Scenario: An auto-property over a computed one, and the reverse

- **WHEN** `record RDerived : RBase { public override string Kind { get; } = "derived"; }` over
  `record RBase { public virtual string Kind => "base"; public string Read() => Kind; }`, and
  `record RDerived2 : RBase2 { public override string Kind => "derived"; }` over
  `record RBase2 { public virtual string Kind { get; init; } = "base"; public string Read() => Kind; }`
- **THEN** both build, and `Kind` and `Read()` answer `derived` on each, as in .NET

#### Scenario: A with over a computed override

- **WHEN** `var a = new RDerived2(); var b = a with { Kind = "x" };`
- **THEN** `a == b` is false, `b.Read()` answers `derived` and `a == new RDerived2()` is true, as in .NET

#### Scenario: A property that uses field

- **WHEN** `record FRec { public int X { get; set => field = value * 2; } }` is built with
  `new FRec { X = 5 }` and copied with `with { X = 7 }`, and
  `record GRec { public int X { get => field + 1; set => field = value; } }` is built with `new GRec()`
- **THEN** the first holds `10` and its copy `14`, and prints `FRec { X = 10 }`, and `new GRec().X`
  answers `1`, as in .NET

#### Scenario: A struct's property that uses field

- **WHEN** `struct FSt { public int X { get; set => field = value * 2; } }` is built with
  `new FSt { X = 5 }`, and `FSt z = default;`
- **THEN** the first holds `10` and `z.X` is `0`, as in .NET

### Requirement: A member is compared by its type's default comparer

A record's and a struct's equality, and a value tuple's `Equals`, SHALL compare each member as
`EqualityComparer<T>.Default` compares its type: an array, a class and an interface no tuple
implements (a collection's, an app's) by reference or their own `Equals`, and a tuple holding an array
element by element with each element's own comparer. A tuple's `Equals(object)` SHALL find a tuple of
another arity unequal, and a null `Nullable` pair SHALL be equal only to another.

#### Scenario: An array member

- **WHEN** `new Items(new[] { 1 }) == new Items(new[] { 1 })` is computed for `record Items(int[] Values)`
- **THEN** it is false, as in .NET, where the arrays were compared element by element

#### Scenario: A tuple holding an array

- **WHEN** `(new[] { 1 }, 1).Equals((new[] { 1 }, 1))` is computed
- **THEN** it is false, as in .NET

#### Scenario: A collection behind its interface

- **WHEN** `new Viewed(new List<int> { 1 }) == new Viewed(new List<int> { 1 })` is computed for
  `record Viewed(IReadOnlyList<int> Values)`
- **THEN** it is false, as in .NET, where the lists were compared element by element

#### Scenario: A tuple of another arity

- **WHEN** `(a, 1).Equals((object)(a, 1, 2))` is computed
- **THEN** it is false, as in .NET, where the elements past the receiver's were not read

#### Scenario: A null pair

- **WHEN** `new Paired(null) == new Paired(null)` is computed for `record Paired(KeyValuePair<int, int[]>? Value)`
- **THEN** it is true, as in .NET, where reading the null pair threw

### Requirement: A generic record equals only a value of its own closed type

A generic record's or struct's equality SHALL compare the closed type a value was built as, as .NET
compares a record's EqualityContract, wherever C# names the type arguments at the construction; `with`
SHALL keep the closed type of the value it copies. A value whose type arguments the build cannot know
(built inside generic code) SHALL NOT be taken for another type.

#### Scenario: One value under two type arguments

- **WHEN** `record Box<T>(T Value);` and `new Box<int>(1).Equals((object)new Box<double>(1))` runs
- **THEN** it answers false, as in .NET, and so does a `List<object>` holding the first asked to
  `Contains` the second, and `(new Box<int>(1) with { Value = 2 })` against `new Box<double>(2)`

#### Scenario: A generic struct

- **WHEN** `record struct Pair<T>(T A);` and `new Pair<int>(1).Equals((object)new Pair<double>(1))` runs
- **THEN** it answers false, as in .NET

#### Scenario: One closed type under two spellings

- **WHEN** `new Box<(int A, int B)>((1, 2)).Equals((object)new Box<(int, int)>((1, 2)))` runs
- **THEN** it answers true, as in .NET, whose closed type erases a tuple's element names (and takes
  `dynamic` as `object`)

#### Scenario: A target-typed construction

- **WHEN** `Box<int> box = new(1);` is compared with `new Box<double>(1)`
- **THEN** it answers false, as in .NET

#### Scenario: One closed type

- **WHEN** `new Box<int>(1)` is compared with `new Box<int>(1)`, and with a `Box<int>` built by
  `Make.Boxed(1)`, a generic method
- **THEN** both answer true, as in .NET

### Requirement: A mutable struct and a value tuple are copied where C# copies them

A value tuple, and a struct of the compilation that is not readonly, SHALL behave as values: a write of
a member through one name, or a member of the value's own that writes its state, SHALL NOT show
through any other name the value was assigned, passed, returned or boxed to. The twin SHALL copy on
write: before such a write, the variable, parameter, field or array element that holds the value is
given a copy of it, each value along the path first. `this` SHALL be copied where it leaves its struct's
member for a variable, an argument, a return or a boxing, and a mutating call on a property's or a
call's result SHALL run on a copy. A capture SHALL read the variable, as a C# closure does. A write
through a readonly field outside its constructor, an `in` or `ref` parameter, or a path whose evaluation
has effects is done in place.

A member that writes the value's own state is a method, a property's getter, an accessor of an indexer or an accessor of an
event. Run on a value C# only reads where it stands, it SHALL run on a copy each time and leave that value as it was: a
readonly field outside its constructor, an `in` or `ref readonly` parameter, the value a `?.` over a nullable found, a field
of a value inside one of these or inside a `foreach` or a `using` variable, and, in a readonly member of a struct, a field of
`this`. A field of an object one of these holds is that object's, and is written. Run on a `foreach` or a `using` variable
itself, it SHALL write that variable, as C# does, and leave what the variable was given from as it was.

A pattern-matching operation that runs such a member, a getter a property pattern reads or the `Deconstruct` a positional one
calls, SHALL run it on a copy of each value of the type its patterns reach, one for the whole operation, which every pattern
and every binding of it reads, and SHALL leave what the value was reached through as it was. A local or a parameter by value
that an `is` tests by name, or a `switch` expression whose guards are constants, SHALL be written by it, as the C# compiler
does, and no other name of its value SHALL be. The receiver of an extension block is one of those parameters, and so is a
primary constructor's that no member keeps, in an initializer or a base's argument. One the instance keeps is tested as a
copy, and so is `this`. A value matched as an interface or an `object` is a box, one for the whole operation, and what its
members write SHALL stay in it. A value handed by value to a body that is generic over its type and constrained to an
interface SHALL be a copy, as a `T`, a `T?`, one of the values a call lists for its `params` or the receiver of a member of
an extension block, and so SHALL a nullable one that is handed as it is. An expression that itself
writes a value, a call of a member that does or an assignment, SHALL give each value it writes its own copy first, whoever
takes what it answers: a pattern, such a body, or a variable that keeps it.

#### Scenario: A pattern over what a writing method answers

- **WHEN** `var other = holder.Own; holder.Own.Grown() is (13, 14)` runs, where `Grown()` adds 10 to its struct and answers a
  new one
- **THEN** `other` keeps its value, `holder.Own` holds 11 where it held 1, and the pattern asks the value `Grown()` answered

#### Scenario: A tuple and a struct assigned to another variable

- **WHEN** `var u = t; t.Item1 = 9;` over `var t = (1, 2);`, and `var b = a; a.X = 9;` over a mutable struct
- **THEN** `u.Item1` stays `1` and `b.X` keeps its value, as in .NET

#### Scenario: An argument and a mutating method

- **WHEN** a method writes a field of the struct it is passed, and `c.Move(4)` writes `c` after `var d = c;`
- **THEN** the caller's struct keeps its value, and `d` keeps the value `c` had

#### Scenario: A value inside a value, an array element and a class's field

- **WHEN** `l.A.X = 5` after `var m = l;`, `arr[0].X = 7` after `var p = arr[0];`, and `h.P.X = 3` after `var q = h.P;`
- **THEN** `m.A.X`, `p.X` and `q.X` keep their values, as in .NET

#### Scenario: this leaving its member

- **WHEN** `public int Snap() { var copy = this; V = 5; return copy.V; }` runs on a value whose `V` is `1`
- **THEN** it answers `1`, and the value holds `5`

#### Scenario: A method that writes a value inside one that is only read

- **WHEN** `line.A.Up()` runs twice over `foreach (var line in all)`, or over a readonly field `line`, `Up` being
  `int Up() => ++V;` and `A.V` being 1
- **THEN** both calls answer 2 and `A.V` is still 1, as in .NET; the browser answered 2 and 3

#### Scenario: A method that writes a field of this, in a readonly member

- **WHEN** `readonly int Peeked() => A.Up() + A.V;` runs over an `A.V` of 1
- **THEN** it answers 3 and `A.V` is still 1, as in .NET

#### Scenario: A getter that writes its struct

- **WHEN** `var b = a; var n = b.Next;` runs over `public int Next { get { Value++; return Value; } }` and an `a.Value` of 1
- **THEN** `a.Value` is 1, `b.Value` 2 and `n` 2, as in .NET, where the browser changed `a` too

#### Scenario: An indexer's accessor and an event's

- **WHEN** `var b = a;` is followed by `b[2]` over an indexer whose getter counts its reads, by `b[2] = 5`, or by
  `b.Rung += Answer`
- **THEN** `a` keeps what it held

#### Scenario: A loop's variable that its own method writes

- **WHEN** `foreach (var one in cells) { one.Up(); text += one.Up(); }` runs, `Up` being `int Up() => ++Value;` and each
  `Value` being 1
- **THEN** each second call answers 3 and every element of `cells` still holds 1, as in .NET, where the browser answered 2

#### Scenario: A nullable's value

- **WHEN** `maybe?.Up()` runs twice over a `Cell?` whose `Value` is 1
- **THEN** both answer 2 and `maybe` still holds 1, as in .NET

#### Scenario: A pattern that reaches a value

- **WHEN** `holder is { Own: { Next: 2, Again: 3 } }` runs over an `Own.Value` of 1 and two getters that each add 1 to `Value`
- **THEN** it is true and `holder.Own.Value` is still 1, as in .NET, where the browser left 3 there

#### Scenario: A pattern that tests a local

- **WHEN** `var o = c; var found = c is (3, 4);` runs over a `c.Value` of 1 and a `Deconstruct` that adds 2 to `Value` and answers
  it and the next number
- **THEN** `found` is true, `c.Value` is 3 and `o.Value` is still 1, as in .NET

#### Scenario: A pattern over this, and over a parameter

- **WHEN** `public bool Look() => this is { Next: 2 };` runs over a `Value` of 1, and `class Spent(Cell cell) { public int Seen =
  cell is (3, 4) ? cell.Value : 0; }` is made from a cell whose `Value` is 1
- **THEN** `Look` answers true each time and `Value` is still 1, `Seen` is 3, and the caller's cell still holds 1, as in .NET

#### Scenario: A pattern that reads a value through its interface

- **WHEN** `cell is ICounted { Next: 2 } and Cell { Value: 1 }` runs over a `Value` of 1 and a getter that adds 1
- **THEN** it is false, since both patterns read one box, and `cell.Value` is still 1, as in .NET

### Requirement: A value tuple prints as .NET does

A value tuple's text SHALL be the text `ValueTuple.ToString` writes: its elements between parentheses,
separated by `, `, each as its type's `ToString` writes it in the culture in force (a float in its own
digits, an enum by its member's name, a bool as `True`, a nested tuple and an anonymous object by their
own text, and an array, a list, a dictionary, a set or a delegate, whose text is `Object.ToString`'s, by
its type's name, `System.Int32[]`, as the same value writes itself in every route into text), a null
element as nothing, and a tuple of eight elements or more flat, as .NET writes the
elements it nests in `Rest`. It SHALL be that text wherever C# writes the value into text: `ToString()`
and its method group, an interpolation hole, one with an alignment or a format included, which a tuple
ignores as it is not `IFormattable`, a concatenation, `string.Concat`, `string.Join`, `string.Format`, a
`StringBuilder`, `Convert.ToString`, and a record's, a tuple's or an anonymous object's member. An empty
`Nullable` tuple SHALL write nothing. A tuple's `Equals` method group SHALL compare as its call does, and
a `Nullable` tuple's `Equals` SHALL be its value's, an empty one equal only to null. A tuple's
`Equals(object)` SHALL find a value unequal whose type, before C# boxed it, is another tuple type (other
element types: a byte and an int, an int and a double, a string and a char) or any other type a tuple
cannot be, both values still evaluated, while the same type under other element names SHALL be the same
type. A value held only as `object`, or handed to the method group's delegate, is outside this: the
browser holds it as an array and compares its elements.

#### Scenario: A pair, wherever it is written

- **WHEN** `var t = (1, 2);` is written by `t.ToString()`, `$"{t}"`, `"" + t` and `string.Concat(t, "!")`
- **THEN** they write `(1, 2)`, `(1, 2)`, `(1, 2)` and `(1, 2)!`, as in .NET; the browser wrote `1,2`

#### Scenario: A null element and a nested tuple

- **WHEN** `("a", none, 1).ToString()` runs with `string? none = null`, and `(1, (2, (3, "x"))).ToString()`
- **THEN** they write `(a, , 1)` and `(1, (2, (3, x)))`, as in .NET

#### Scenario: Each element in the culture

- **WHEN** `(1.5, 2.50m, new DateTime(2024, 1, 2, 3, 4, 5), -3, 0.1f, -5L).ToString()` runs on a pt-BR page
- **THEN** it writes `(1,5, 2,50, 02/01/2024 03:04:05, -3, 0,1, -5)`, as in .NET; the browser wrote the
  invariant numbers, the float in the double's digits

#### Scenario: Eight elements and more

- **WHEN** `(1, 2, 3, 4, 5, 6, 7, 8, 9).ToString()` runs
- **THEN** it writes `(1, 2, 3, 4, 5, 6, 7, 8, 9)`, as in .NET

#### Scenario: The pairs Zip answers

- **WHEN** `string.Join(";", new[] { 1, 2 }.Zip(new[] { "a", "b" }))` runs
- **THEN** it writes `(1, a);(2, b)`, as in .NET

#### Scenario: An aligned and a formatted hole

- **WHEN** `$"[{t,10}]|[{t:N2}]"` runs over `var t = (1.5, "a");`
- **THEN** it writes `[  (1.5, a)]|[(1.5, a)]`, as in .NET

#### Scenario: A record's member

- **WHEN** `new Segment((1, 2), "s").ToString()` runs for `record Segment((int, int) Ends, string Name);`
- **THEN** it writes `Segment { Ends = (1, 2), Name = s }`, as in .NET

#### Scenario: A tuple of other element types, and an array as an element

- **WHEN** `((byte)1, 2).Equals((object)(1, 2))`, `(1, 2).Equals((object)(1.0, 2.0))` and `p.Equals((object)(1, 2))`
  run with `(int X, int Y) p = (1, 2);`, and `(xs, 3).ToString()` with `var xs = new[] { 1, 2 };`
- **THEN** they answer false, false and true, and write `(System.Int32[], 3)`, as in .NET; the browser
  answered true twice and wrote `(1,2, 3)`

#### Scenario: The Equals method group and a Nullable tuple

- **WHEN** `Func<object?, bool> eq = t.Equals;` is made over `var t = (xs, 1);` with `var xs = new[] { 1 };`,
  and `n.Equals((1, 2))` and `none.Equals(null)` run over `(int, int)? n = (1, 2), none = null;`
- **THEN** `eq((xs, 1))` is true, `eq((new[] { 1 }, 1))` false, and both `Equals` calls true, as in .NET;
  the browser threw making the delegate and calling the `Nullable` tuple's `Equals`

### Requirement: An anonymous object compares and prints as .NET does

An anonymous object's `Equals`, a call or a method group, SHALL compare as the `Equals` C# writes for an
anonymous type: each member by its type's default comparer, and only another anonymous object of the
same members in the same order can be equal to it, so an anonymous object of other members or of the
same members in another order, a record with the same members, a tuple and null SHALL be unequal, and so
SHALL an anonymous object of the same names whose type, before C# boxed it, holds members of other types
(a byte and an int), both values still evaluated; one held only as `object`, or handed to the method
group's delegate, is outside this. Its `Equals` and `ToString` calls SHALL throw .NET's
`NullReferenceException` through null, the `Equals` after its argument is evaluated, and so SHALL making
the delegate of either method group, while a hole and a concatenation of a null one write nothing. Its
`==` SHALL stay reference equality, and its `GetHashCode` SHALL hash equal objects equal. As a key of a
set or a dictionary, and to `Distinct` and `GroupBy`, equal anonymous objects SHALL be one key. Its text SHALL
be the text C# writes for an anonymous type: `{ R = 255, Name = a }`, its members under their C# names
in the order they are declared, each as its type writes it in the culture in force, a null one as
nothing, and `{ }` for none, wherever C# writes the value into text, as a tuple's text is.

#### Scenario: The reported row

- **WHEN** `a.Equals((object)new { R = (byte)255 })` and `a.Equals((object)new { R = (byte)254 })` run over
  `var a = new { R = (byte)255 };`
- **THEN** they answer true and false, as in .NET; the browser threw `equals is not a function`

#### Scenario: Another member set

- **WHEN** `new { R = 1 }.Equals(new { G = 1 })`, `new { R = 1 }.Equals(new { R = 1, G = 2 })` and
  `new { R = 1, G = 2 }.Equals(new { G = 2, R = 1 })` run
- **THEN** each answers false, as in .NET

#### Scenario: Another member type, and a call through null

- **WHEN** `new { A = (byte)1 }.Equals(new { A = 1 })` runs, and `a.Equals(F())`, `a.ToString()` and
  `Func<string> f = a.ToString;` run after `a = null!;`
- **THEN** the first answers false, `F` runs and the `Equals` throws `NullReferenceException`, and so do
  the `ToString` and making the delegate, as in .NET; the browser answered true, true, `""` and made the
  delegate

#### Scenario: A member compared by its type

- **WHEN** `new { A = xs }.Equals(new { A = xs })` and `new { A = new[] { 1 } }.Equals(new { A = new[] { 1 } })`
  run with `var xs = new[] { 1 };`
- **THEN** they answer true and false, as in .NET, which compares an array by reference

#### Scenario: A record with the same members

- **WHEN** `new { X = 1, Y = 2 }.Equals(new Point(1, 2))` runs for `record Point(int X, int Y);`
- **THEN** it answers false, as in .NET

#### Scenario: Reference equality and the hash

- **WHEN** `a == b`, `a == a` and `a.GetHashCode() == b.GetHashCode()` run over `var a = new { R = 1 };`
  and `var b = new { R = 1 };`
- **THEN** they answer false, true and true, as in .NET

#### Scenario: As a key

- **WHEN** a `HashSet` holding `new { R = 1 }` twice, `Distinct()` over the same two and `GroupBy` by an
  anonymous key run
- **THEN** the two are one element, one distinct value and one group, as in .NET; `Distinct` kept both in
  the browser, through a JavaScript `Set` that compares by reference

#### Scenario: Its text

- **WHEN** `new { R = 255, Name = "a" }.ToString()`, `new { }.ToString()` and `new { x, p.Name }.ToString()`
  run with `var x = 1;` and `var p = new { Name = "n" };`
- **THEN** they write `{ R = 255, Name = a }`, `{ }` and `{ x = 1, Name = n }`, as in .NET; the browser
  wrote `[object Object]`

#### Scenario: Its members in the culture

- **WHEN** `new { D = -1.5, M = 2.50m }.ToString()` runs on a pt-BR page
- **THEN** it writes `{ D = -1,5, M = 2,50 }`, as in .NET

### Requirement: A generic value keeps its closed type wherever it is made

A generic record or struct SHALL carry its closed type where generic code builds it, a generic method's and a generic class's member included, where it is a struct's zero (a `default`, a field's and an array's element), and where it is rebuilt from the wire, so it is never equal to a value of another type argument.

#### Scenario: Built in generic code

- **WHEN** a program evaluates `Make.Boxed(1).Equals((object)new Box<double>(1))`, where `Boxed<T>(T value) => new Box<T>(value)`
- **THEN** the answer is False, as in .NET

#### Scenario: A struct's zero

- **WHEN** a program evaluates `default(Pair<int>).Equals((object)new Pair<double>(0))` and `default(Pair<int>).Equals((object)new Pair<int>(0))`
- **THEN** the answers are False and True, as in .NET

### Requirement: A hydrated value holds what the wire does not carry

A record that declares a field, that declares a property which is not public, or that overrides a property its base keeps a value of, SHALL be rebuilt from the wire through its constructor, its primary one or the one `System.Text.Json` would call, and a struct from its zero, before the payload's members are adopted, so a hydrated value equals the same value built in the browser and its private state answers. A private field the server changed SHALL NOT cross.

#### Scenario: A record that overrides a stored property

- **WHEN** a page prefetches `new Square()`, a record that overrides `public virtual string Kind { get; init; } = "shape";`
  with `= "square"`
- **THEN** after hydration it equals `new Square()`, as in .NET, where the base's value was missing

#### Scenario: A record with private fields

- **WHEN** a page's state holds `record Product(int Id, string Name) { private int _views; private string _tag = Name + "!"; }`
- **THEN** after hydration it equals `new Product(1, "x")`, its hash is that value's, and its private fields hold what their initializers say

### Requirement: A dictionary's key hydrates as a value

A dictionary keyed by a record or a struct SHALL arrive with each key on its twin, so the browser finds it by a key built there.

#### Scenario: A record key

- **WHEN** a page prefetches `Dictionary<Point, int> { [new Point(1, 2)] = 5 }` and reads `d[new Point(1, 2)]`
- **THEN** the first build in the browser reads 5, as the server drew

### Requirement: A twin writes the JSON the server's serializer writes

A twin that holds a field, private state or a parameter of a primary constructor SHALL write in JSON only what `System.Text.Json` writes under `EqJson.Options`: public instance properties with a public getter, what `[JsonInclude]` adds and `[JsonIgnore]` takes out, each under its twin's name, which is the wire's, and read through its member.

#### Scenario: A public field

- **WHEN** a server action receives a class with `public int Total = 7;`
- **THEN** its JSON is `{}`, as the server writes it

### Requirement: A value declared with no value is filled a member at a time

A local, a `for` loop's variable and an `out` parameter inside its method, of a value tuple or of a struct of the
compilation that is not readonly, declared with no value, SHALL start as their type's zero, so that C#'s member by member
assignment writes into a value. Each declaration a loop runs again SHALL start as a value of its own. A local of any other
type SHALL be written as before, since C# assigns it whole before it is read.

#### Scenario: A struct and a tuple filled a member at a time

- **WHEN** `Cell c; c.Value = 3;` and `(int A, string B) t; t.A = 1; t.B = "x";` run
- **THEN** `c.Value` is 3 and `t` is `(1, x)`, as in .NET, where the browser threw

#### Scenario: A value inside a value

- **WHEN** `Outer o; o.Inner.Value = 1;` runs
- **THEN** `o.Inner.Value` is 1

#### Scenario: An out parameter

- **WHEN** `void Make(out Point p) { p.X = 3; p.Y = 4; }` is called as `Make(out var made)`
- **THEN** `made` holds 3 and 4

### Requirement: A deconstruction's target inside a value is written where its variable stands

A deconstruction's target that names a member of a mutable struct or of a tuple SHALL be written in the variable, field or
array element that holds the value when that target is written, after the targets before it. The receiver and the index that
reach the variable SHALL be evaluated first, in the order the targets are written, and once each. The write SHALL change no
other name that holds the value, the source of the deconstruction and the value an earlier target took included.

#### Scenario: A member of a value an earlier target replaced

- **WHEN** `(cell, cell.Value) = (put.At, 5)` runs over a `put.At` whose `Value` is 1
- **THEN** `cell.Value` is 5 and `put.At.Value` is 1, as in .NET, where the browser left `cell.Value` at 1

#### Scenario: A tuple's element after the tuple

- **WHEN** `(t, t.A) = (other, 5)` runs over `other` of `(1, 2)`
- **THEN** `t` is `(5, 2)` and `other` is `(1, 2)`

#### Scenario: A value read before it is written

- **WHEN** `(a.X, b) = (5, a)` runs over an `a` whose `X` is 1
- **THEN** `b.X` is 1 and `a.X` is 5

#### Scenario: An index another target moves

- **WHEN** `(i, cells[i].Value) = (1, 5)` runs with `i` at 0
- **THEN** `cells[0].Value` is 5, since the element is reached before `i` is written

#### Scenario: An element counted from the end

- **WHEN** `(cells[^1], cells[^1].Value) = (put.At, 5)` runs over a `put.At` whose `Value` is 1, and so does
  `put.Deconstruct(out cells[^1], out cells[^1].Value)` over a record that holds the two
- **THEN** the element's `Value` is 5 and `put.At.Value` is 1

#### Scenario: A field of the base

- **WHEN** a derived type runs `(base.At.X, base.At.Y) = (3, 4)` over a field `At` its base declares
- **THEN** the module loads, and `At` holds 3 and 4, read as `At` or as `base.At`

### Requirement: A struct's own value is written in place

`this`, which a member of a struct can assign, SHALL be written as a deconstruction's target, as an `out`, as a `ref` and by
an operator of the struct's own (`this += by`). Where the member gives it away, to a variable, an argument, a collection, a
delegate or a pattern's name, through a conditional or a switch expression included, it SHALL give a copy.

#### Scenario: A deconstruction's target

- **WHEN** a struct's method runs `(this, n) = (other, 1)`
- **THEN** the module loads, and the value the method was called on holds what `other` holds

#### Scenario: Swapped with another

- **WHEN** `public void Trade(ref Turn other) => Refs.Swap(ref this, ref other);` runs as `a.Trade(ref b)`
- **THEN** `a` holds what `b` held and `b` what `a` held, though a body generic over the type cannot copy what it keeps

#### Scenario: Kept by the method it is handed to

- **WHEN** a struct's method runs `Hold(ref this); Value = 90;` and `Hold` keeps its `ref Cell c` in a static
- **THEN** the static keeps the value from before the 90

### Requirement: A property the base keeps is read and written through base

An auto-property of the base's that no override can reach, read or written as `base.Level`, SHALL be this object's own, as a
field named through `base` is.

#### Scenario: Read and written

- **WHEN** a derived type runs `var before = base.Level; base.Level = 5;` over a `Level` that starts at 4
- **THEN** `before` is 4 and `Level` is 5, where the browser read `undefined`

### Requirement: A local a switch's section declares belongs to the switch

A local a section of a `switch` declares, by a declaration or by a deconstruction, SHALL be one variable for every section of
it, as C# scopes it: another section may assign it and read it, and so may a local function a section declares, which every
section may call. A constant a section declares SHALL be read by every section.

#### Scenario: Assigned by another section

- **WHEN** `switch (n) { case 1: int c = 1; return c; case 2: c = 5; return c; default: return 0; }` runs with `n` at 2
- **THEN** it answers 5, where the browser threw

#### Scenario: Two variables a deconstruction declares

- **WHEN** `switch (n) { case 1: var (a, b) = (3, 4); return a * 10 + b; case 2: a = 5; b = 6; return a * 10 + b; default: return 0; }`
  runs with `n` at 2
- **THEN** it answers 56

### Requirement: A chained constructor and its body have one variable

A parameter of a constructor its `: this(…)` writes, or holds in a lambda, and a variable the chain declares SHALL be the
variables the constructor's own body reads and writes.

#### Scenario: A value's parameter handed to another constructor of the type

- **WHEN** `public Rooted(Cell c) : this(ref c, 5) { Seen = Seen * 10 + c.Value; }` runs over a constructor that writes
  `c.Value = to` and sets `Seen` to it
- **THEN** `Seen` is 55, and the variable the caller passed by value keeps its own

#### Scenario: A lambda of the chain

- **WHEN** `public Held(int n) : this(() => n, n++) { n = 9; Seen = Seen * 10 + Read(); }` runs over 1, the constructor it
  chains to keeping the lambda in `Read` and 1 in `Seen`
- **THEN** `Seen` is 19, where the browser answered 12

#### Scenario: A variable the chain declares

- **WHEN** `public Outs(string text) : this(out var q, 5) { Seen += q; }` runs over a constructor that writes 5 to its `out`
  and 100 to `Seen`
- **THEN** `Seen` ends in 105, where the browser threw

### Requirement: A struct's method and its variable's name write one value

A member of a struct that runs on a static, a field of an object or an element of an array, or on a value one of them holds,
runs on that variable. What the member writes by the variable's own name SHALL be written to its `this`, and what it writes
to `this` SHALL be read by the name: an assignment of a member or of the whole value, a compound, a step, a deconstruction,
an `out`, a `ref` and a write behind `?.` alike. Where the name is another variable's, or the member runs on another value of
that type, each SHALL keep its own. What the member reads by the name and keeps SHALL be a copy, and so SHALL the old value a
step answers and what an assignment by the name answers, taken before a conversion of the type's own runs on it. What code
outside the member reads of a variable that a member of the type writes by its name, and keeps, stores or answers, SHALL be a
copy too: in an initializer, by the name a pattern gives it, as an operand an operator may answer, and as what a body generic
over the type answers of its own storage. A variable no member names SHALL be read with no copy, and a place that holds no
value yet SHALL be read as that. A member that writes only by the name writes its value, one marked `readonly` included, so
every other name of the value keeps what it held.

A local function every call of which runs before the member is done is part of it. One handed on, called by a lambda, or that
awaits writes the variable as any other code does. What code outside the struct, or a static member of it, writes to that
variable while the member runs is not covered.

#### Scenario: A static written while its method runs

- **WHEN** `public void Shared() { Value++; Holder.At.Value += 10; Value++; }` runs as `Holder.At.Shared()` over a `Value` of 1
- **THEN** `Holder.At.Value` is 13, as in .NET, where the browser answered 12

#### Scenario: What an assignment by the name answers, through the type's own conversion

- **WHEN** `public double Save(Deg next) { return Last = next; }` runs over a struct with an implicit conversion to `double`
- **THEN** it answers the number `next` converts to, where taking the copy after the conversion threw

#### Scenario: What another method answers of the variable meanwhile

- **WHEN** a method runs `Holder.At = next; var kept = Holder.Current(); Value++;` on `Holder.At`, and `Current()` answers
  `Holder.At`
- **THEN** `kept` holds what `next` held, and `Holder.At` one more

#### Scenario: What a class made meanwhile keeps

- **WHEN** a method runs `Holder.At = next; var kept = new Snapshot(); Value++;` on `Holder.At`, over
  `class Snapshot { public Cell Kept = Holder.At; }`
- **THEN** `kept.Kept` holds what `next` held

#### Scenario: A container that was given none

- **WHEN** `bool TryGet(out Vec found) { found = Slot.Value; return Slot.Has; }` reads a `Slot<Vec>` whose `T Value = default!`
  nobody assigned, and a member of `Vec` writes `Slot<Vec>.Value` by name
- **THEN** it answers false, and nothing throws

#### Scenario: Another value of the type

- **WHEN** the same method runs on a local whose `Value` is 100
- **THEN** the local holds 102 and `Holder.At.Value` is 11

#### Scenario: The whole value

- **WHEN** a method runs `Value++; Holder.At = new Cell { Value = 50 }; Value++;` on `Holder.At`
- **THEN** `Holder.At.Value` is 51

#### Scenario: An element of an array, of a rectangular one too

- **WHEN** `cells[1].Element(cells, 1)` and `grid[1, 0].Cross(grid, 1, 0)` each run `Value++`, add 10 to the element by its
  indexes and run `Value++` again, over a `Value` of 1
- **THEN** each element holds 13, and called with another index each element keeps its own writes

#### Scenario: A local function that runs later

- **WHEN** a method runs `Value++; void Add() { Holder.At.Value += 10; } Holder.Then = () => Add(); Value++;` on `Holder.At`,
  `var kept = Holder.At;` follows, and `Holder.Then()` runs
- **THEN** `kept.Value` is 3 and `Holder.At.Value` 13, as in .NET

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

### Requirement: A base's text is the base's, or the name of what the object is

`base.ToString()` SHALL answer the text the app's base writes, a record's synthesized one included, and where no base of the app's
says one, the full name of what the object is, as `Object.ToString` and `ValueType.ToString` answer it: a class derived from the one
that asks answers its own. The text C# writes for a record SHALL be the base's name over the members of what the object is, or over
what a `PrintMembers` of the app's appends for it, since the one it calls is virtual. A record over one whose `ToString` is sealed SHALL have that one's text, since C# writes it none
of its own. In a generic type, whose name carries type arguments the browser does not hold, in a component, and over a class of
.NET's that writes a text of its own, an exception, it SHALL fail the build with EQ1004, which says to write the text, and so SHALL
a generic type derived from one whose text is its name. An abstract generic type SHALL be written, since no object is ever one, and
what a member kept on the server asks its base SHALL refuse nothing. `base.Equals` and `base.GetHashCode` SHALL answer as `Object`
and `ValueType` answer them: a struct's compares its fields, and never asks the `Equals` the struct wrote over it, and the
`Equals(object)` C# writes for a record compares what the object is, since the `Equals` it calls is virtual.

#### Scenario: A class with no base of the app's

- **WHEN** `class Quoted { public override string ToString() => "[" + base.ToString() + "]"; }` and `class OverQuoted : Quoted { }`
  are declared in `My.App`
- **THEN** their texts are `[My.App.Quoted]` and `[My.App.OverQuoted]`, where the bundle failed on a `super` handed on as a value

#### Scenario: A base that writes its own

- **WHEN** a record `OverRec(int B) : Rec(B)`, over `Rec(int A)`, overrides `ToString` with `"of " + base.ToString()`
- **THEN** `new OverRec(2)` writes `of Rec { A = 2, B = 2 }`

#### Scenario: A record over one whose text is sealed

- **WHEN** a record `Last(string N) : OverSealed(0.1f)` is written, over `OverSealed(float W) : Rec(1)`, which seals
  `ToString() => base.ToString() + "!"`
- **THEN** `new Last("n")` writes `Rec { A = 1, W = 0.1, N = n }!`, where it wrote a text of its own

#### Scenario: A base's text over a PrintMembers of the app's

- **WHEN** `record Closed(int A) : Low(A)` seals `ToString() => "of " + base.ToString()`, and `record Under(int A) : Closed(A)` declares a `PrintMembers` that appends `under`
- **THEN** `new Under(1)` writes `of Low { under }`, as in .NET

#### Scenario: A record that asks its base whether another is equal

- **WHEN** a record `Upper(int A, int B) : Lower(A)` writes `public bool Same(object o) => base.Equals(o);`
- **THEN** `new Upper(1, 2).Same(new Upper(1, 3))` is false, where it was true

#### Scenario: A struct whose Equals asks its base

- **WHEN** a struct `Pair` writes `public override bool Equals(object? other) => base.Equals(other);`
- **THEN** two of the same fields are equal and two of different ones are not, where the call ran the stack out
