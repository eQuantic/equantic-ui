# transpiler-classes Specification

## Purpose
How eqc builds a plain class in the browser as C# builds it: its twin's constructor reaches every C#
constructor the class declares, starts the class's state in declaration order, before its base's
constructor where C# does, and a construction applies its object initializer once the constructor
returns.

## Requirements

### Requirement: Every constructor a class declares is reached or refused

A plain class's twin SHALL reach each constructor the class declares by the counts of arguments it
takes, its optional parameters counted, as a record's twin does, save the constructor only .NET's
serialization calls, `(SerializationInfo, StreamingContext)`, which SHALL be no branch of the twin, and
whose every call the browser would make, a `new`, or the `: base(…)`, `: this(…)` or base clause of a
constructor the twin writes, SHALL be refused with EQ1009. A constructor that does its own work (the primary one, or an
explicit one that does not chain with `: this(…)`) SHALL bind its parameters, start the class's
instance members, call its base's constructor with its own arguments and run its body. One that chains
with `: this(…)` SHALL evaluate the chain's arguments from the arguments that arrived, run the
constructor it chains to, and then its own body. Every argument of a chain, of a `: base(…)` and of a
base clause SHALL land in its parameter's place and be evaluated in the order it is written, a base
clause's where the primary constructor's parameters are in scope. eqc SHALL refuse with EQ1009, naming
it, a constructor that takes a count of arguments another constructor of the class takes too, and one
that chains to a constructor that chains in turn.

#### Scenario: A constructor that chains to another

- **WHEN** `class Money { public int Cents; public Money() : this(100) { } public Money(int c) { Cents = c; } }`
- **THEN** `new Money().Cents` is `100` and `new Money(5).Cents` is `5`, as in .NET

#### Scenario: A base's constructor with its arguments

- **WHEN** `class D0 : B0 { public D0(int x) : base(x * 2) { } }` over `class B0 { public int X; public B0(int x) { X = x; } }`
- **THEN** `new D0(3).X` is `6`, as in .NET

#### Scenario: A primary constructor

- **WHEN** `class Greeter(string name) { public string Hello() => "hi " + name; }`
- **THEN** `new Greeter("ada").Hello()` is `hi ada`, as in .NET

#### Scenario: A primary constructor with a base clause

- **WHEN** `class Sized(string label) : B0(label.Length) { public string Text => label; }`
- **THEN** `new Sized("abc").X` is `3` and `new Sized("abc").Text` is `abc`, as in .NET

#### Scenario: Two constructors of one count

- **WHEN** `class Pair { public Pair(int a) { } public Pair(string s) { } }`
- **THEN** the build fails with EQ1009, naming `Pair(string s)`

#### Scenario: Visual Studio's exception template

- **WHEN** `class TemplatedException : Exception` declares `()`, `(string)`, `(string, Exception)` and the
  protected `(SerializationInfo, StreamingContext)`, and
  `new TemplatedException("outer", new InvalidOperationException("inner"))`
- **THEN** it builds, and its `Message` is `outer` and its `InnerException`'s is `inner`, as in .NET,
  where the build refused the class with EQ1009

#### Scenario: A call of the serialization constructor

- **WHEN** `new Snap(info, context)` calls a public `Snap(SerializationInfo, StreamingContext)` beside
  `Snap(string, string)`, or a constructor of `class Passing : Base` calls a protected one with
  `: base(info, context)`
- **THEN** the build fails with EQ1009, naming the constructor called, where the twin ran
  `Snap(string, string)` and `Base(string, Exception)`

### Requirement: A class's instance members start in declaration order, before its base's constructor

A plain class's instance fields and auto-properties SHALL start as their declarations say, each its
initializer or its type's default, in declaration order, a field's and a property's alike, before the
body of the constructor that does its own work. A derived class's SHALL run before its base's
constructor, as C# runs them: each one that can do anything but read a value SHALL be evaluated
before the base's constructor is called, in declaration order, and assigned once it returns. A
constructor that chains with `: this(…)` SHALL run them once, through the constructor it chains to.

#### Scenario: A derived class's initializers before its base's

- **WHEN** `class Derived : Base0 { int d = Log("derived-init"); public string P { get; } = Log("derived-prop"); }` over
  `class Base0 { int b = Log("base-init"); public Base0() { Log("base-ctor"); } }`
- **THEN** `new Derived()` logs `derived-init derived-prop base-init base-ctor`, as in .NET

#### Scenario: A field's initializer and a property's in declaration order

- **WHEN** `class Plain { public static int N; public int A = ++N; public int B { get; set; } = ++N; }`
- **THEN** `new Plain()` holds `A` `1` and `B` `2`, as in .NET

### Requirement: A component's initializers run as C# runs them

A component's fields and auto-properties SHALL start as a plain class's do: a primary constructor's parameters SHALL
have the values they were given before any initializer runs, the initializers SHALL run in the order they are written,
a field's and a property's alike, and a component that derives from one of the app's or a library's own SHALL run them
before its base's constructor and before the arguments it hands it. What a member
that constructor calls writes SHALL stand. A parameter SHALL be held on the instance only where a member reads it, and
what an initializer steps SHALL be what the members read; a function an initializer makes SHALL read what a member or a
page's hydration wrote, and a delegate parameter it calls SHALL be the one the constructor was given. The
class SHALL start a member itself wherever none of this can be told, so a component of constants alone pays no
constructor for it.

#### Scenario: A field that reads a member of a parameter

- **WHEN** `class Greeting(Person person) : StatefulComponent` declares `private string _name = person.Name;`
- **THEN** `new Greeting(new Person("Ana"))` holds `Ana` in the browser, as the server drew it, where it threw

#### Scenario: A field that reads the parameter itself

- **WHEN** `class Plain(string name) : StatelessComponent` declares `private readonly string _name = name;`
- **THEN** `_name` is what `name` was given, where it was undefined, and the instance holds no `name`

#### Scenario: A parameter each initializer steps

- **WHEN** `class Counted(int count) : StatefulComponent` declares `private int _first = count++;`,
  `public int Second { get; } = count++;` and `private int _third = count;`, and a property reads `count`
- **THEN** `new Counted(4)` holds 4, 5 and 6, and reads 6 for `count`, as in .NET

#### Scenario: Fields and properties in the order they are written

- **WHEN** a component declares a property, a field and a property, each logging as it starts
- **THEN** the three log in that order, as in .NET, where the fields all logged first

#### Scenario: A delegate parameter an initializer calls

- **WHEN** `class Save(Action<string> onSave) : StatefulComponent` declares `private readonly Action _commit = () => onSave("saved");`
- **THEN** running `_commit` calls what `onSave` was given, where it threw

#### Scenario: Over a base of the app's own

- **WHEN** `class Card(int width) : Framed(width)` declares a field whose initializer logs, and `Framed`'s constructor logs
- **THEN** the field logs first, as in .NET

### Requirement: A class is built, then its object initializer is applied

`new C(…) { … }` for a plain class whose twin eqc writes SHALL call the constructor the call binds,
with its arguments in their parameters' places, and SHALL then apply the object initializer to what
it built, in the order it is written, as a record's is applied. A component's object initializer SHALL
stay its props, and a hand-written twin of the vocabulary SHALL take its config object as before.

#### Scenario: An initializer that reads what the constructor changed

- **WHEN** `class Plain { public static int N; public int A = ++N; public int B { get; set; } = ++N; }`
  and `Plain.N = 0; var c = new Plain { B = Plain.N };`
- **THEN** `c` holds `A` `1` and `B` `2`, and `Plain.N` is `2`, as in .NET

#### Scenario: An initializer's value after the constructor

- **WHEN** `class Ordered { public int X = Log("x-init"); public int Y { get; set; } = Log("y-init"); public Ordered() { Log("ctor"); } }`
  and `new Ordered { Y = Log("value") }`
- **THEN** it logs `x-init y-init ctor value`, as in .NET

### Requirement: A class's held parameter has a name of its own

A primary constructor's parameter that a member of a plain class reads outside an initializer SHALL
be held on each instance, as a struct's is, and eqc SHALL refuse with EQ1007, naming both, a held
parameter whose name lands on the name of another member of the class.

#### Scenario: A held parameter beside a property of its name

- **WHEN** `class Greeter(string name) { public string Name => name.ToUpper(); }`
- **THEN** the build fails with EQ1007, naming `Greeter(name)` and `Name`

#### Scenario: A parameter read only by an initializer

- **WHEN** `class Point(int x) { public int X { get; } = x; }`
- **THEN** the build succeeds and `new Point(3).X` is `3`, as in .NET

### Requirement: A transpiled vocabulary type is built as an app's type is

A type the runtime provides and transpiles from its C# SHALL be built by an app as the app's own types
are: the constructor the call binds, then the object initializer applied to what it built. Those are
the types of the two engines' assemblies, `eQuantic.UI.Code` and `eQuantic.UI.Sheet`, whose namespaces
say so, and the types of the vocabulary's own assembly marked `[TwinIsTranspiled]`. Its zero, its
indexer and its type test SHALL be those of a twin eqc writes. Every class, record and struct of the
folders the runtime transpiles out of the vocabulary's assembly SHALL carry the mark, and no other type,
held against the one list the runtime transpiles them by. A class of an app that extends such a type
SHALL import its base from the runtime, as it imports a hand-written twin's.

#### Scenario: A record struct and a record built with an initializer

- **WHEN** `new CellRef(1, 2) { Col = 3 }` and `new FieldError("name", "required") { Message = "too short" }`
- **THEN** the cell is `1|3` and the error's message is `too short`, as in .NET

#### Scenario: A class built with an initializer

- **WHEN** `new SheetController(10, 4) { Changed = edit => { } }` and `new SheetEdit { At = 3, Count = 2 }`
- **THEN** the controller holds its handler and the edit is `3|2`, as in .NET

#### Scenario: A record struct's zero

- **WHEN** `CellRef c = default;`
- **THEN** `c` is `0|0`, as in .NET

#### Scenario: A class of a folder the runtime transpiles, built with an initializer

- **WHEN** an app builds `new BuildOwner(build) { HoldsEveryArm = true }`, a class of the element tree
- **THEN** its module builds the owner with its constructor and sets `holdsEveryArm` on it, rather than handing
  the constructor a configuration it has no parameter for

#### Scenario: An app's recognizer over the vocabulary's

- **WHEN** an app declares `sealed class Tap : GestureRecognizer`
- **THEN** its module imports `GestureRecognizer` from `@equantic/runtime`, never from a sibling module

### Requirement: A class's state is written as a field, never through an accessor of its name

A plain class's twin SHALL hold each member of its instance state as the instance's own property,
defined before its constructor writes it, so that the constructor's write never reaches an accessor or
a method of the member's name along the chain, as C# writes a field and never a property. The order
the constructor writes them in SHALL stay the order `a-class-is-built-as-csharp-builds-it` gives it.

#### Scenario: A field beside the property that exposes it

- **WHEN** `class Tally { private int count; public int Count => count; public void Inc() => count++; }`
  is built with `new Tally()` and `Inc()` is called twice
- **THEN** `Count` answers `2`, as in .NET, and the construction does not throw

### Requirement: A component's constructor that chains runs the one it reaches

A component has one constructor in its twin, its widest. Where that one chains with `: this(…)`, the twin SHALL evaluate
the chain's arguments in the order they are written, start the component's members, run the base's constructor and the
body of the constructor it reaches, each parameter of that one a value of its own whatever name it has, and then run its
own body, through any number of chains. An `HtmlElement`'s SHALL do the same.

#### Scenario: What the reached constructor writes

- **WHEN** `class Card : StatelessComponent` declares `public string Title { get; set; } = "none";`,
  `public Card(string title) { Title = title; }` and `public Card(string title, int n) : this(title.Trim()) { N = n; }`
- **THEN** `new Card(" Hi ", 2)` holds `Hi` and 2, as in .NET, where the browser held `none`

#### Scenario: A wider constructor beside a primary one

- **WHEN** `class Card(string title) : StatelessComponent` declares `private string _heading = title;` and
  `public Card(string text, int size) : this(text) { }`
- **THEN** `new Card("Hi", 2)` starts `_heading` as `Hi`, where the browser threw

### Requirement: A base's constructor reads what its derived types started

C# starts a derived type's members before its base's constructor runs. Where a base's constructor can reach a member a
derived type supplies, by naming one that can be overridden, by calling a method that does, or by handing `this` over, a
component's, a class's and a record's twin SHALL write the derived types' first values on the instance before that
constructor's body runs, the values evaluated where C# evaluates them. A constructor that reaches none SHALL cost its
twin and the twins derived from it nothing. What a derived type handed SHALL NOT reach another instance, one built while
the base's constructor runs and one built after a constructor threw included.

#### Scenario: A property a base's constructor reads

- **WHEN** `Shell`'s constructor runs `Slug = Title.ToLowerInvariant();` over `public virtual string Title { get; } = "None"`,
  and `class Home() : Shell` declares `public override string Title { get; } = "Home"`
- **THEN** `new Home().Slug` answers `home`, as in .NET, where the browser threw at the `new`

#### Scenario: A method a base's constructor calls

- **WHEN** a base's constructor calls a virtual method, and the derived type's override reads a field its initializer starts
- **THEN** the override reads the value the initializer gave the field, as in .NET

#### Scenario: A constructor that reaches nothing a derived type supplies

- **WHEN** a base's constructor writes its own fields alone
- **THEN** the twins of the types derived from it are written as they were, and hand nothing over

### Requirement: A property that can be overridden keeps its value in a store of its own

A class's, a record's or a component's auto-property declared `virtual` or `override`, and its property with a
backing field and an accessor of its own (one that uses `field`, or that writes one accessor and leaves the other to
the compiler), SHALL keep its value in a store of its own that accessors on the twin's prototype read and
write, and the twin's constructor SHALL start the store, never the property: every read of the
property SHALL reach the most derived accessor, and no initializer SHALL reach an accessor that another
type declares. Each type of a chain that declares the property SHALL have a store beside its base's, as in C#: the
override's is named after its type too (`$kind` and `$kind$KDerived`), on the wire as in the twin. What a base's
constructor writes to the property SHALL stand, since C# starts every store before that constructor runs, and a
constructor's write of a property with no setter SHALL reach the store of the type that declares it, past every
override. An override that declares one accessor of a property whose base has both SHALL forward
the other to its base. A twin that keeps a store SHALL write it in JSON under its property's name,
read through the property.

#### Scenario: An auto-property over a computed one

- **WHEN** `class KDerived : KBase { public override string Kind { get; } = "derived"; }` over
  `class KBase { public virtual string Kind => "base"; public string Read() => Kind; }`
- **THEN** `new KDerived().Kind` and `new KDerived().Read()` answer `derived`, as in .NET

#### Scenario: What a base's constructor writes to an override

- **WHEN** `class Untitled(string title) : Shell(title)` declares `public override string Title { get; set; } = "Untitled";`
  and `Shell`'s constructor writes `Title = title`
- **THEN** `new Untitled("Ana").Title` answers `Ana`, and `base.Title` in it answers what `Shell` starts its own with, as in .NET

#### Scenario: A property with no setter, written by the base's constructor

- **WHEN** the property is `public virtual string Fixed { get; } = "fixed"`, overridden by one of the same form starting as `own`,
  and the base's constructor writes `Fixed = title`
- **THEN** `Fixed` answers `own` and `base.Fixed` answers the title, as in .NET

#### Scenario: A read and a write of a property with no setter

- **WHEN** `class Stepped(int w)` declares `public int W { get => field + 1; } = 3;` and its constructor runs `W = w; W++; W += 2;`
- **THEN** each step reads the property and writes its store: `new Stepped(10).W` answers 16, as in .NET

#### Scenario: A component's

- **WHEN** a component overrides `public virtual string Title => "App"` with `public override string Title { get; } = "Home"`
- **THEN** it is built and `Title` answers `Home`, as in .NET, where writing it threw

#### Scenario: An override of a narrower type, on the wire

- **WHEN** `class Home : Shell` declares `public override string Label { get; } = "narrow"` over `public virtual object Label { get; } = "plain"`
- **THEN** the server sends `plain` under `$label` and `narrow` under `$label$Home`, the stores the twin reads

#### Scenario: A computed override over an auto-property

- **WHEN** `class LDerived : LBase { public override string Kind => "derived"; }` over
  `class LBase { public virtual string Kind { get; set; } = "base"; public string Read() => Kind; }`
- **THEN** `new LDerived().Read()` and `((LBase)new LDerived()).Kind` answer `derived`, as in .NET

#### Scenario: An override that declares only a getter

- **WHEN** `class WDerived : WBase { public override string Kind => "d"; }` over
  `class WBase { public virtual string Kind { get; set; } = "b"; }`, and `d.Kind = "x"` is written
- **THEN** the write reaches the base's setter, and `d.Kind` and `((WBase)d).Kind` answer `d`, as in .NET

#### Scenario: An override that reads its base's

- **WHEN** `class PDerived : PBase { public override string Name { get => base.Name + "!"; set => base.Name = value; } }`
  over `class PBase { public virtual string Name { get; set; } = "p"; }`
- **THEN** `new PDerived().Name` answers `p!`, and after `Name = "z"` it answers `z!`, as in .NET

#### Scenario: The JSON of a twin with a store

- **WHEN** an instance of a twin that keeps `kind` in its store `$kind` beside its own `count` is
  serialized with `JSON.stringify`
- **THEN** the JSON holds `kind`, read through the property, and `count`, and no `$kind`

### Requirement: A field a case apart from a member keeps its own slot

A plain class's instance field whose twin name is another member's, a property, a method, an event or another field of its type or its bases, or a property, a method or an event of a type derived from it that its own source declares, however far down, an explicit interface implementation counted under the name of the member it implements, SHALL live in a slot of its own, its name with a `$` after it, and a slot an ancestor already holds SHALL be taken whatever the spellings, so a field that would meet one SHALL take a `$` more until its slot is free. Every read and write of the field SHALL reach that slot, a call of a delegate field, a read of a field called `Count` and a pattern's included: a property subpattern SHALL read the member the model binds it to, each one along an extended path, and a positional pattern over a `Deconstruct` the app wrote SHALL call it and read the parts it hands back, never the members its outs are named after, and a pattern-matching operation SHALL call it once for each value, as .NET does, across the arms of a switch and the alternatives of an `or`, in an initializer too. The other member SHALL keep its name. A member a type declares on the slot of a field a base of ANOTHER project holds SHALL fail the build with EQ1007, naming the member and the field, since that project's build writes the field's slot without reading the types derived from it elsewhere. A class with such a field SHALL be written to JSON as System.Text.Json writes it: the property, read through its getter once, and never the field. A STATIC field of a class, a static class, a record, a struct or a component, a constant's included, whose twin name a static member of its type or of its chain holds SHALL live in a slot of its own by the same rule, past the statics its ancestors hold and beside the statics the types its own source derives from it declare, every declaration, every initializer the type initializer orders and every access reaching that slot; a static and an instance member SHALL NOT move each other.

#### Scenario: A setter beside its field

- **WHEN** `int value;` stands beside `int Value { get => value; set => this.value = value * 2; }`, and `Value` is set to 3
- **THEN** `Value` reads 6, as in .NET

#### Scenario: A static setter beside its static field

- **WHEN** `static int count;` stands beside `static int Count { get => count; set => count = value * 2; }`, and `Count` is set to 3
- **THEN** `Count` reads 6, as in .NET, and so does a static field a type initializer starts
  (`static int count = Seed();`), a record's static, a constant beside a static property of its name, and a
  base's static beside a derived static method of its name

#### Scenario: A method beside a field

- **WHEN** `int size = 3;` stands beside `int Size() => size * 2`, and `Size()` is called
- **THEN** it answers 6, as in .NET

#### Scenario: A pattern naming the field

- **WHEN** `int value = 1;` stands beside `int Value => value * 10;`, and `this is { value: 1 }` is tested
- **THEN** it answers true, as in .NET, and so does a switch arm or a case label naming the field, `this is { value: var v }` binds 1, and `this is { next.value: 1 }` reads each field on its path in its slot

#### Scenario: A positional pattern through a Deconstruct the app wrote

- **WHEN** `Point` holds the fields `x` and `y` beside `int X => x * 10` and `int Y => y * 10`, its `Deconstruct(out int x, out int y)` hands back the fields, and `new Point(1, 2) is (1, 2)` is tested
- **THEN** it answers true, as in .NET: the pattern calls the `Deconstruct`, an extension's as well, and reads the parts it hands back

#### Scenario: A method forwarding to its delegate field

- **WHEN** `Func<int, bool> validate = n => n > 2;` stands beside `bool Validate(int n) => validate(n)`, and `Validate(3)` is called
- **THEN** it calls the delegate and answers true, as in .NET, and so does a call of the field through `this`, on another instance and through `?.`

#### Scenario: A field called Count

- **WHEN** `int Count = 2;` stands beside `int count() => Count * 3`, and `t.Count + t.count()` is read
- **THEN** it answers 8, as in .NET: the field is read in its slot, not as a collection's count

#### Scenario: A derived field beside an inherited one

- **WHEN** a class with `int value = 3;` derives from one with `public int Value = 2;`, or one with `int value = 4;` derives from one whose own `value` moved beside its property `Value`
- **THEN** each field keeps its own value, as in .NET: the derived field takes a `$` more than every slot its ancestors hold

#### Scenario: A Deconstruct with an effect

- **WHEN** a `Deconstruct` the app wrote counts its calls, and `new Tracked(1, 2) is (1, 2)` initializes a field, or a switch tests `(1, _)` and then `(var a, var b)`, or an `is` tests `(1, _) or (_, 4)`
- **THEN** each test calls it once, as in .NET

#### Scenario: A field beside an explicit interface implementation

- **WHEN** `int value = 3;` stands beside `int IReads.Value() => value * 10`, and `Value()` is called through `IReads`
- **THEN** it answers 30, as in .NET, and so does a field beside an explicit property, and a subscription to an explicit event leaves the field beside it its value

#### Scenario: The JSON of a class with a moved field

- **WHEN** an instance whose field moved is written to JSON
- **THEN** the property is written under its name, read through its getter once even where a moved field and the property's store both stand for it, and the field's slot is not written

#### Scenario: A member a derived class declares

- **WHEN** `class Holder { int amount = 1; public int Read() => amount; }` is derived by
  `class Shadow : Holder { public int Amount => 99; }`, and `s.Amount * 1000 + s.Read()` is read
- **THEN** it answers 99001, as in .NET, and so does a method declared two classes down and a property
  declared under a generic base

#### Scenario: A member landing on a field another project holds

- **WHEN** an app declares `class Shadow : Domain.Holder { public int Amount => 99; }`, and `Holder`,
  which holds `int amount`, is a class of a project the app references
- **THEN** the build fails with EQ1007 at the app's `Amount`, naming `Holder.amount`, and the same two
  classes in one project build, the field moved

### Requirement: A nested type is a module of its own, named by its owner

Every class, record and struct declared inside another type SHALL have a twin of its own, in a module
of its own, named by the chain of the types that contain it and its own name joined by `$`
(`Cart$Item`), which no C# type can take. Every reference to it, inside its owner or out, SHALL name
that twin: a construction, a type test, a static member, a default and an annotation alike. A nested
type of an owner that never crosses (`[ServerOnly]`, an attribute) SHALL have none, and
client code that reaches its twin SHALL be refused: one that builds it, tests for it, reads its statics,
takes its zero or calls an operator or a conversion its value brings, however the code names the type
(an alias, `using static`, inference). A module that would import such a twin SHALL report it rather
than import it. A nested type of an owner the runtime provides SHALL be the runtime's,
imported from it under its twin name. A record's text SHALL print its C# name, as .NET's does. The server SHALL name the page it serves by the
same rule, so a page declared inside a class loads the module the build wrote for it, and SHALL refuse to
map a page declared inside an owner that never crosses. An exception class of the app's is a class, so
it SHALL be an owner as any class is, and one declared inside another type SHALL be a class too, its
twin named by its owner.

#### Scenario: A nested class beside a top-level class of its name

- **WHEN** `class Item { public int Qty = 3; }` and `class Cart { private class Item { public int Qty = 9; } public int Size() => new Item().Qty; }`
- **THEN** `new Cart().Size()` is `9`, as in .NET

#### Scenario: A private nested class built by its owner

- **WHEN** `class Roster { private sealed class Row { public string Name = ""; } public static string First() { var r = new Row { Name = "Ada" }; return r.Name; } }`
- **THEN** `Roster.First()` is `Ada`, as in .NET

#### Scenario: A nested record beside a top-level record of its name

- **WHEN** `class Shop { public record Line(int Qty); }` and `record Line(string Text);`
- **THEN** `new Shop.Line(2).Qty` is `2`, `new Line("x").Text` is `x`, and `new Shop.Line(2)` prints `Line { Qty = 2 }`, as in .NET

#### Scenario: A nested static class of a plain class

- **WHEN** `class Calc { static class Ops { public static int Twice(int x) => x * 2; } public int Run(int x) => Ops.Twice(x); }`
- **THEN** `new Calc().Run(4)` is `8`, as in .NET

#### Scenario: A public nested type from outside its owner

- **WHEN** `class Outer { public class Inner { public int N = 4; } }` and `object o = new Outer.Inner();`
- **THEN** `((Outer.Inner)o).N` is `4` and `o is Outer.Inner` is true, as in .NET

#### Scenario: Two levels of nesting

- **WHEN** `class A { public class B { public class C { public int V = 1; } } }`
- **THEN** `new A.B.C().V` is `1`, as in .NET

#### Scenario: A nested type of a server-only owner

- **WHEN** `[ServerOnly] class Vault { public class Key { } }`
- **THEN** the build writes no module for `Key`, as it writes none for `Vault`, client code that builds a
  `Vault.Key` or tests for one is refused with EQ2010, and a page declared inside `Vault` has no route,
  and mapping it with `MapPage` fails at startup

#### Scenario: A kept-out nested type the syntax never names

- **WHEN** `[ServerOnly] class Vault` holds `Key`, `Pair` and `Amount`, and client code reads `K.Count` through
  `using K = Vault.Key;`, reads `Count` or calls `Make()` through `using static Vault.Key;`, asks for
  `default(Vault.Pair)`, declares a field of type `Vault.Pair`, or adds or converts a `Vault.Amount` that
  another class's method returns
- **THEN** each is refused with EQ2010, and no module imports a twin of `Vault`'s

#### Scenario: A nested type of a runtime-provided owner

- **WHEN** `[RuntimeProvided] class Kit { public class Part { } }` and client code builds a `Kit.Part`
- **THEN** the module imports `Kit$Part` from the runtime, which carries it as it carries
  `CodeBlock$CodeMetrics`, and the build writes no module for it

#### Scenario: A page declared inside a class

- **WHEN** `public static class Admin { [Page("/admin/users")] public class Users : StatelessComponent { … } }` is served
- **THEN** the page's configuration and its route name `Admin$Users`, the module the build wrote

#### Scenario: A nested component, tested and built by its twin

- **WHEN** `class Host { public class Page : StatelessComponent { … } }`, `object o = new Host.Page();` and `Host.Page p = new();`
- **THEN** `o is Host.Page` tests `Host$Page`, and both constructions build `Host$Page`, imported where it is used

#### Scenario: A component beside a nested class of its name

- **WHEN** `class Item : StatelessComponent { … }` and `class Cart { public class Item { } }`
- **THEN** `Item` is the component's module and `Cart$Item` a plain class's, neither taken for the other

#### Scenario: A nested type the syntax never names

- **WHEN** `Factory.Make() + Factory.Make()`, `-Factory.Make()` and `total += Factory.Make()` bind the operators of a
  nested `Outer.Amount` that no expression names, and `default(Alias)` is the zero of a nested struct through
  `using Alias = Outer.Pair;`
- **THEN** each module imports `Outer$Amount` and `Outer$Pair`, as it imports a twin the syntax names

#### Scenario: A nested type inside an array or a generic

- **WHEN** a member is typed `A.Inner[]`, `List<A.Inner>` or `Func<A.Inner, B.Inner>`, in a class or a record
- **THEN** its annotation names `A$Inner` and `B$Inner`, each where its type stands, and a top-level `Inner`
  beside them keeps its own name

#### Scenario: An exception class and what it declares

- **WHEN** `class Outer { public class Inner : Exception { public int Code = 5; } }` and
  `class Rejected : Exception { public record Reason(string Code); }`
- **THEN** `new Outer.Inner().Code` is `5`, built as `Outer$Inner`, and `new Rejected.Reason("r").Code` is
  `r`, built as `Rejected$Reason`, where the first was an `Error` with none of its members and the second
  was refused with EQ2010

### Requirement: A method that hides an inherited member holds a name of its own

A method that hides an inherited member, declared with `new` or with the same signature and no
`override`, SHALL hold a name of its own on its type's twin, and every call, method group, base call
and null-conditional call bound to it SHALL reach it by that name, so that a call bound to the hidden
member reaches the hidden one, as .NET's does: through the base type, the base's method answers, and
through the hiding type, the hiding one. An override of a method that hides one SHALL answer for that
method. A member of .NET's that the runtime reads by its name (`GetHashCode`, `ToString`, `Equals`)
SHALL be answered where the runtime reads it by the member, never by a method of the app's that hides
it. eqc SHALL refuse with EQ1007 a method that hides an inherited member and answers an interface's
member, which a call through the interface reaches by the hidden member's name. A method beside an
explicit interface implementation of its name SHALL hold a name of its own too, the explicit one
keeping the interface member's, and eqc SHALL refuse with EQ1007 one that also answers another
interface.

#### Scenario: A call through the base

- **WHEN** `class A { public virtual string Name() => "A"; }`,
  `class B : A { public new string Name() => "B"; }` and `A a = new B(); return a.Name() + new B().Name();`
- **THEN** it answers `AB`, as .NET does, where the build refused `B` with EQ1007

#### Scenario: An override of a virtual method that hides one

- **WHEN** `class D : B { public new virtual string Name() => "D"; }`,
  `class E : D { public override string Name() => "E" + base.Name(); }` and
  `var e = new E(); A a = e; B b = e; D d = e; return a.Name() + "|" + b.Name() + "|" + d.Name();`
- **THEN** it answers `A|B|ED`, as .NET does

#### Scenario: A method that hides GetHashCode

- **WHEN** `class Counter { public int Calls; public new int GetHashCode() => ++Calls; }` and
  `var c = new Counter(); object o = c; var h1 = o.GetHashCode(); var h2 = o.GetHashCode(); return (h1 == h2) + "|" + c.Calls;`
- **THEN** it answers `True|0`, object's identity hash, as .NET does, where the hiding method answered
  `False|2`

#### Scenario: A method that hides one and answers an interface

- **WHEN** `class Hiding : Base, INamed { public new string Name() => "hiding"; }` over
  `class Base { public string Name() => "base"; }` and `interface INamed { string Name(); }`
- **THEN** eqc refuses `Hiding` with EQ1007, naming the method and the interface

#### Scenario: A generic method that hides one over its own type parameter

- **WHEN** `class Gen { public virtual string F<T>(List<T> x) => "base"; }`,
  `class GenHiding : Gen { public new string F<U>(List<U> x) => "hiding"; }` and
  `Gen g = new GenHiding(); return g.F(new List<int>()) + new GenHiding().F(new List<int>());`
- **THEN** it answers `basehiding`, as .NET does, where the build refused `GenHiding` with EQ1007

#### Scenario: A public method beside an explicit implementation of its name

- **WHEN** `class Labeled : INamedThing { public string Name() => "own"; string INamedThing.Name() => "interface"; }`
  and `var l = new Labeled(); INamedThing n = l; return l.Name() + "|" + n.Name();`
- **THEN** it answers `own|interface`, as .NET does, where both calls answered the one written last

### Requirement: A class is a component by what it derives from

A class SHALL be transpiled as a component when its chain of base classes reaches a component's base, and
as a plain class when the compilation binds every base on its chain and none is a component's, whatever
its methods are called. Where a base on the chain does not bind (a reference the compilation lacks), a
class that declares `Build` or `Render` SHALL still be taken for a component, as nothing else says what it
is. The parser, which writes the twin, and the dependency resolver, which decides how it is imported, SHALL
give the same answer.

#### Scenario: A builder whose last step is Build

- **WHEN** `public sealed class NoteBuilder { public NoteBuilder(string said) { … } public VisualNode Build(bool announced) => … }`
  is transpiled with the project's compilation
- **THEN** its twin extends nothing and carries no component's type id, its `build` takes
  `announced: boolean`, and the resolver lists it among the plain classes

#### Scenario: A component over the component root itself

- **WHEN** `public sealed class Bare : UiComponent { public override VisualNode Build(ComponentContext context) => … }`
  is transpiled with the project's compilation
- **THEN** it is written as a component, `extends UiComponent` with its type id, and the resolver lists it
  among no plain classes

#### Scenario: A class of the app's named like the root

- **WHEN** `namespace App.Models { public class UiComponent { … } public sealed class Panel : UiComponent { … } }`
  is transpiled with the project's compilation
- **THEN** both are written as plain classes, with no component's type id, and the resolver lists both
  among the plain classes

#### Scenario: A class over a base the compilation cannot bind

- **WHEN** `public sealed class Legacy : MissingBase { public override VisualNode Build(ComponentContext context) => … }`
  is transpiled, and nothing the compilation reaches declares `MissingBase`
- **THEN** it is written as a component, and the resolver lists it among no plain classes

### Requirement: A member TypeScript reads as never null starts as a value TypeScript takes

A member whose start is C#'s null, or the `undefined` a vocabulary struct with no zero of its own starts
as, SHALL be said to be one where TypeScript reads the member as never null, so the runtime's strict build
takes the twin. A member that may be null SHALL keep its bare start.

#### Scenario: A struct with no zero of its own

- **WHEN** a class declares `public TypeStyle Code { get; }` and `public TypeStyle? Maybe { get; }`
- **THEN** its twin starts `this.code = undefined!;` and `this.maybe = null;`

### Requirement: A component's field of a struct with no zero twin is left as a property of one is

A component's instance or static field whose type is a vocabulary struct the twin cannot build a zero
for (`SizeValue`, `EdgeInsets`), declared with no initializer, SHALL hold that twin's own default as a
property of the same type does, and its module SHALL type-check: the instance field is declared with
no initializer and definitely assigned, and the static field with no initializer.

#### Scenario: An init setting backed by a struct field

- **WHEN** a component declares `private SizeValue _width;` and `public SizeValue Width { get => _width; init => _width = value; }`
- **THEN** its module declares `_width!: SizeValue;`, `tsc` accepts it, and a `Width` never set reads
  what an unset `SizeValue Width { get; init; }` read before

### Requirement: A runtime type compares as .NET compares it

`a.GetType() == b.GetType()`, `a.GetType() != b.GetType()`, and either one against `typeof(X)` in either
order, SHALL answer as .NET answers wherever the browser can tell the types apart: a value of a class or a
struct whose twin is a class of its own (the app's, the vocabulary's, the transpiled libraries'), and an
exception. The receivers SHALL be evaluated once, in the order they are written, and a null one SHALL
throw a NullReferenceException before the next is evaluated. A generic type's values SHALL be told apart
by their type arguments wherever the build marked them; a value built where its type arguments are known
only at run time carries no mark, and SHALL compare equal to every closed type of its own definition,
because the browser cannot tell which one it was built as. A receiver whose type does not let the browser tell
its runtime type apart (a number, a string, a bool, a char, an enum, an array, a tuple, a delegate,
`object`, an interface, or a type parameter with no class constraint that does) SHALL be refused with
EQ2004, and so SHALL a `typeof` of such a type and every other use of `GetType()`.

#### Scenario: Two values of one class and of two

- **WHEN** `class A : Node {}`, `class B : Node {}` and `Node x = new A(), y = new A(), z = new B();` are
  compared as `x.GetType() == y.GetType()` and `x.GetType() == z.GetType()`
- **THEN** they answer true and false, as in .NET, where the build failed with EQ2004

#### Scenario: A derived class against its base

- **WHEN** `class B : A {}` and `A a = new B();` is compared as `a.GetType() == typeof(A)` and
  `a.GetType() != typeof(B)`
- **THEN** both answer false, as in .NET

#### Scenario: Two closed types of one generic class

- **WHEN** `class BoxBase {}`, `class Box<T> : BoxBase {}` and `BoxBase x = new Box<int>(), y = new Box<string>(), z = new Box<int>();`
  are compared as `x.GetType() == y.GetType()` and `x.GetType() == z.GetType()`
- **THEN** they answer false and true, as in .NET

#### Scenario: Two exceptions

- **WHEN** `Exception e = new ArgumentException();` is compared as `e.GetType() == typeof(ArgumentException)`
  and `e.GetType() == typeof(Exception)`
- **THEN** they answer true and false, as in .NET

#### Scenario: A null receiver

- **WHEN** `Node x = null;` is compared as `x.GetType() == Make().GetType()`
- **THEN** it throws a NullReferenceException and `Make` is not called, as in .NET

#### Scenario: A receiver the browser cannot tell apart

- **WHEN** `object o = 1; o.GetType() == typeof(int)` is built
- **THEN** the build fails with EQ2004, naming the type the receiver is held as

### Requirement: A generic class built as a closed type keeps its type arguments

A generic class the app declares, built with `new` as the closed type C# names, SHALL be marked with its
type arguments as a generic record or struct is, so that what compares closed types (a runtime type's
comparison) tells `Box<int>` from `Box<string>`. Its equality, its text and its JSON SHALL NOT change.

#### Scenario: A mark that changes nothing else

- **WHEN** `class Box<T> { public T Value; }` and `new Box<int> { Value = 1 }` is built
- **THEN** its `Value`, its `Equals`, its `ToString` and its JSON answer as before, and its runtime type is
  not `Box<string>`'s

### Requirement: A partial member is one member of its twin

The two halves of a partial method, constructor, property, indexer or event SHALL be one member of the twin,
whichever stands first, written from the half that implements it by every emitter, a class's, a static class's, a record's, a struct's and a
component's: the defining half SHALL hold no slot of its own, start no value in a constructor, and be
neither compared, hashed, printed nor copied as a record's or a struct's state. The property SHALL start
as its initializer says, whichever half carries it, in the order the initializer stands among the type's
others. A partial method nobody implements SHALL be in no twin, and a call of it SHALL be dropped with its arguments, as C#
drops it, behind `?.` and in a lambda's body included. The default an argument left out takes SHALL be the one the defining
half states, for a constructor as for a method, an extension called on its receiver included, since C# reads none the implementing half states.

#### Scenario: A partial property's setter

- **WHEN** a class declares `public partial int Level { get; set; }` and
  `public partial int Level { get => field; set => field = value * 2; }`, and `Level` is set to 3
- **THEN** `Level` reads 6, as in .NET, and so does a static partial property and a record's, whose
  equality and text read the property once

#### Scenario: A partial property its defining half starts

- **WHEN** a static class declares `public static partial int Started { get; set; } = 5;` and
  `public static partial int Started { get => field; set => field = value; }`
- **THEN** `Started` reads 5, as in .NET, and so do a class's instance property and a record's, where each read 0

#### Scenario: A partial indexer

- **WHEN** a class declares `public partial int this[int i] { get; }` and
  `public partial int this[int i] { get => i * 2; }`, and `new Grid()[4]` is read
- **THEN** it answers 8, as in .NET, and the build reports no EQ1007

#### Scenario: A partial event

- **WHEN** a class declares `public partial event Action? Rung;` and its implementing half with `add`
  and `remove`
- **THEN** the twin holds no field named `rung`, and `bell.Rung += handler` runs its `add`, as in .NET

#### Scenario: A component's partial method, its defining half first

- **WHEN** a component declares `private static partial VisualNode Of(string label);`, then its implementing half, and calls
  `Of("a")` in `Build`
- **THEN** the twin holds the method and the page draws, where the browser called a method that was not there

#### Scenario: A partial method nobody implements

- **WHEN** a class declares `partial void Changed(int by);` alone and runs `Changed(++count); Changed(++count);`
- **THEN** `count` keeps its value and nothing throws, as in .NET

#### Scenario: A partial constructor's default

- **WHEN** a class declares `public partial Asked(int a = 5);` and `public partial Asked(int a) { A = a; }`, and `new Asked()` runs
- **THEN** `A` is 5, as in .NET, in a class, a record, a struct, a component and an `HtmlElement`

### Requirement: A class's TypeScript twin passes the runtime's type check

A class's twin, written as TypeScript, SHALL pass the runtime's strict `tsc` for every C# shape below, and SHALL
write the same JavaScript it wrote before. An abstract method SHALL be declared in its class's twin whatever its
accessibility. A downcast to a class with a twin SHALL keep its target's type for the checker, the target imported,
without checking the value. A class's module SHALL import every app type its text names, whether or not its compile
was handed a scan of the app. A parameter an alternate constructor may leave missing, a lambda stored in a static, a
value a derived type evaluates before its base's constructor, and a primary constructor's parameter that defaults to
null SHALL each hold the type C# declares for it. A generic class, a plain one, a record, a struct or a
component, SHALL declare its type parameters in TypeScript and none in plain JavaScript, and a record's members
SHALL name its own type by its closure. A type parameter constrained to a class that is not generic and has a twin
SHALL be declared `T extends` that class, the class imported, a nullable one (`ShapeBase?`) by its class, in TypeScript
only. A type parameter constrained to an interface that has a twin SHALL be declared `T extends` that interface, the
interface imported, in TypeScript only. Every in-source interface SHALL have a twin when its twin can be written: it
declares no type parameter and stands in no generic type, each member is an
instance property or method with no body, no member is static, an event or an indexer, it extends no
interface, and the build does not keep it on the server. Its twin SHALL be a module holding `export interface` with each member
under its twin's name and type, read-only where the property has no setter, and a value of the same name so a plain
import resolves, as a union's alias module holds; plain JavaScript SHALL write the value alone. A value typed as the
interface SHALL stay `any`. Any other constraint SHALL leave the parameter unconstrained. A cast
to a type parameter SHALL assert it in TypeScript, `(value as T)`, checking nothing, as a downcast checks nothing,
where TypeScript has the parameter in scope: a method's own, and a class's in an instance member of that class. A
local function's own, a class's in a static member, which TypeScript forbids to read it, and a class's in a type nested
in it, which is a module of its own, SHALL write the value alone, as before.

#### Scenario: A base calls its abstract members

- **WHEN** an abstract class's method calls a public, an internal, a private protected and a protected abstract method
- **THEN** its twin declares all four, and `tsc` takes the calls

#### Scenario: A downcast reaches a member only the target has

- **WHEN** a static method returns `((Square)shape).Side` for a parameter of the abstract type `Shape`
- **THEN** its module imports `Shape` and `Square`, writes `(shape as Square).side`, and `tsc` takes it

#### Scenario: A constructor chains to a wider one

- **WHEN** a class's one-parameter constructor chains with `: this(step, live: true)` to a private constructor that
  stores both parameters in members
- **THEN** `tsc` takes the stores

#### Scenario: A static comparison is a lambda

- **WHEN** a class declares `static readonly Comparison<Item> ByDepth = static (a, b) => a.Depth.CompareTo(b.Depth);`
- **THEN** `tsc` reports no parameter of an implicit `any`

#### Scenario: A derived class's field holds a list

- **WHEN** a class over a base declares `private List<string?> _items = new();` and a constructor calling `: base(name)`
- **THEN** the local its constructor evaluates the list into is declared `(string | null)[]`, and `tsc` takes it

#### Scenario: A primary constructor takes a string

- **WHEN** a class declares `class Base(string name)`
- **THEN** its twin's constructor is `constructor(name: string = null!)`, and `tsc` takes it

#### Scenario: A plain generic class, a record and a struct declare their type parameters

- **WHEN** an app or the library declares `class Factory<T>` storing a `Func<T>`, `record Pair<TKey>(TKey Key, int Rank)`
  and `struct Slot<TValue>` with a `TValue` field
- **THEN** their modules declare `class Factory<T>`, `class Pair<TKey>` and `class Slot<TValue>`; `Pair`'s `with` answers
  `Pair<TKey>`, `Slot`'s `with` and `$clone` answer `Slot<TValue>` and its static `$zero` answers `Slot<any>`; and `tsc`
  takes them

#### Scenario: Plain JavaScript declares no type parameters

- **WHEN** the same classes and a generic component are compiled with type annotations off
- **THEN** no class header carries a type parameter list, and the modules parse

#### Scenario: A type parameter constrained to a class

- **WHEN** `class Measured<T> where T : ShapeBase` reads `_shape.Area` on a `T`, and `record Tagged<T>(T Shape, string Tag)
  where T : ShapeBase` reads `Shape.Area`
- **THEN** their modules declare `class Measured<T extends ShapeBase>` and `class Tagged<T extends ShapeBase>`, import
  `ShapeBase`, and `tsc` takes the reads; it refused them with TS2339

#### Scenario: A cast to a type parameter

- **WHEN** `class Handler<T> where T : ShapeBase` holds an `Action<T>` and calls it with `(T)shape` for a `ShapeBase`
- **THEN** the twin writes `(shape as T)`, and `tsc` takes the call; it refused it with TS2345

#### Scenario: A cast to a type parameter TypeScript cannot see

- **WHEN** the same class's static member returns `(T)value`, and an instance member's local function
  `static TOut Cast<TOut>(object held) => (TOut)held` casts to its own parameter
- **THEN** both write the value alone, and `tsc` takes them; asserted, it refused them with TS2302 and TS2304

#### Scenario: A nullable class constraint and a type nested in a generic one

- **WHEN** `class Maybe<T> where T : ShapeBase?` reads `_shape?.Area`, and `class Owner<T>` declares a nested `class Held`
  whose instance member returns `(T)value`
- **THEN** `Maybe`'s header is `Maybe<T extends ShapeBase>` and imports `ShapeBase`, `Held` writes the value alone, plain
  JavaScript imports no class only a constraint names, and `tsc` takes them

#### Scenario: A type parameter constrained to an interface

- **WHEN** `interface IShaped { int Area { get; } string Describe(string unit); }` and
  `class Measured<T> where T : IShaped` reads `_shape.Area` and calls `_shape.Describe("cm")` on a `T`
- **THEN** the build writes a module `IShaped` holding `export interface IShaped { readonly area: number;
  describe(unit: string): string; }`, `Measured`'s header is `Measured<T extends IShaped>` with
  `import { IShaped }`, and the runtime's `tsc` takes the reads; it refused them with TS2339

#### Scenario: An interface whose twin cannot be written

- **WHEN** a type parameter is constrained to a generic interface, to one with a static member, a default member, an
  event or an indexer, or to one that extends another interface, an in-source one or the BCL's
- **THEN** no module is written for it and the class header declares the parameter unconstrained, as before

#### Scenario: A constraint with no twin

- **WHEN** a type parameter is constrained to `struct`, `class`, `new()` or `notnull`
- **THEN** its class header declares it unconstrained, as before

### Requirement: A component's store a property guards with field starts as C# starts it

A component's instance property that keeps its store through `field` SHALL have that store start, when the component is built, as C# starts the backing field: the property's initializer, written to the store without its setter, or its type's zero, a reference's null included.

#### Scenario: A component built with no configuration

- **WHEN** a component declares `public int Level { get => field; set => field = value * 2; }` and `public string Label { get => field; set => field = value; }`, and is built with nothing written to either
- **THEN** `Level` reads 0 and `Label` reads null, as in .NET; they read undefined

#### Scenario: An initializer past the setter

- **WHEN** a component declares `public int Start { get => field; set => field = value + 1; } = 5`
- **THEN** `Start` reads 5, as in .NET, and 2 after `Start = 1`

### Requirement: A downcast to a type of the runtime keeps its type whichever class declares the member

A downcast to a type the runtime carries a twin of SHALL keep its target's type for the checker, whichever class declares the member the cast reaches, and SHALL write the value alone only where that type is itself the server's (`[ServerOnly]`).

#### Scenario: A member inherited from a base the server keeps

- **WHEN** code reads `((Pressable)node).Child`, `Child` declared on `SingleChildNode`, a `[ServerOnly]` base
- **THEN** the twin writes `(node as Pressable).child`, `Pressable` imported from the runtime; it wrote `node.child`

#### Scenario: A flex node's children

- **WHEN** code reads `((Row)node).Children` and `((Column)node).Children`, declared on `FlexNode`
- **THEN** the twin writes `(node as Row).children` and `(node as Column).children`

#### Scenario: A cast to the server's own base

- **WHEN** code casts to `FlexNode`, itself `[ServerOnly]`
- **THEN** the twin writes the value alone, as it did

### Requirement: An event's accessors are called as C# calls them

A subscription to an event, `+=`, SHALL run the event's add accessor and an unsubscription, `-=`, its remove
accessor, as C# compiles them: a field-like event's composes its invocation list, and an event declared with `add`
and `remove` accessors, an explicit interface's included, SHALL run its own, whether the subscription binds the
event through its type or through an interface. An event declared with accessors in a class, a static class, a
record, a struct or a component, a primitive and an abstract base among the components, SHALL run its own, an
explicit interface's and a static one included. An accessor marked `[ServerOnly]` SHALL stay on the server,
written into no twin, and a subscription from client code that calls it SHALL be refused with EQ2010; a
`[ServerAction]` on an accessor is refused where it is declared (EQ2019), in every type, and makes no action.
`+=` and `-=` on a delegate, a field,
a local or a property of one, SHALL compose its invocation list as on an event.

#### Scenario: A handler subscribed through an interface's explicit event

- **WHEN** `Bell` implements `event Action IRinger.Rung { add => _rung += value; remove => _rung -= value; }`,
  a handler adding 100 is subscribed through an `IRinger`, and the bell rings
- **THEN** the handler runs, as in .NET

#### Scenario: A field-like event behind the same interface

- **WHEN** `Chime` implements `IRinger.Rung` as `public event Action? Rung;`, and a handler is subscribed through an `IRinger`
- **THEN** the handler runs when the chime rings

#### Scenario: A class event's own accessors

- **WHEN** an event's `add` keeps its handlers in a list and counts them, two handlers are subscribed and one removed
- **THEN** the posts reach the handlers the list holds, and the count is .NET's

#### Scenario: A record's event with accessors

- **WHEN** `record Signal(int Id)` declares `event Action Fired { add => _fired += value; remove => _fired -= value; }`,
  and the code runs `var count = 0; var s = new Signal(1); Action add = () => count++; s.Fired += add;
  s.Fired += () => count += 10; s.Fire(); s.Fired -= add; s.Fire(); return count;`
- **THEN** it answers 21, as in .NET, where it threw

#### Scenario: A struct's event with accessors

- **WHEN** `struct Pulse` declares `event Action<int> Beat` with the same accessors, two handlers adding `n` and
  `n * 10` are subscribed, the pulse fires 2, the first handler is removed, and it fires 3
- **THEN** it answers 52, as in .NET, where it threw

#### Scenario: A component's event with accessors

- **WHEN** a `StatefulComponent` `Meter` declares `event Action<int> Moved` with the same accessors, and the same
  subscriptions, moves and removal run on a `new Meter()`
- **THEN** it answers 52, as in .NET, where it threw

#### Scenario: An abstract component base's event with accessors

- **WHEN** `abstract class Gauge : StatefulComponent` holds only a protected delegate and `event Action<int> Read`
  with accessors, and the same subscriptions, raises and removal run on a `Dial : Gauge`
- **THEN** it answers 52, as in .NET, where it threw

#### Scenario: A primitive component's event with accessors

- **WHEN** `Lamp : HtmlElement` declares `event Action<int> Lit` with accessors, and the same subscriptions run
- **THEN** it answers 52, as in .NET

#### Scenario: An event's accessor that stays on the server

- **WHEN** a class, a record, a struct and a component each declare an event whose `remove` is `[ServerOnly]` and
  reads the file system, and client code subscribes with `+=`
- **THEN** the build accepts every module, no twin holds the server-only body, and the handlers run as in .NET

#### Scenario: A subscription that calls an accessor kept on the server

- **WHEN** client code writes `s.Fired -= a` where `Fired`'s `remove` is `[ServerOnly]`, on a class, a record, a
  struct or a component
- **THEN** the build refuses it with EQ2010

#### Scenario: A null-conditional subscription to an event with accessors

- **WHEN** a class's, a record's and a component's event declared with accessors is subscribed and unsubscribed
  through `x?.E += h` and `x?.E -= h`, with `x` non-null and with `x` null
- **THEN** a non-null receiver's accessors run as in .NET, and a null receiver subscribes nothing and evaluates the
  handler never

### Requirement: An array of an enum is typed as the enum crosses

A field, a static's accessors or a local typed as an array of an enum, at any depth, SHALL be annotated with
what the enum crosses as in the browser: a vocabulary enum's `$<Enum>Value` union, imported from the runtime,
and an app's own enum's member string, so the runtime's strict `tsc` takes the twin.

#### Scenario: A static array of a vocabulary enum

- **WHEN** a class declares `private static readonly TypeRole[] Roles = [TypeRole.BodyM];`
- **THEN** its twin's accessors are typed `$TypeRoleValue[]`, and its module imports `$TypeRoleValue` from the runtime

#### Scenario: An array of an app's enum

- **WHEN** a class declares `private static readonly Shade[] Shades = [Shade.Light];`, `Shade` being an enum of the app's
- **THEN** its twin's accessors are typed `string[]`

### Requirement: A type test against an interface asks what the value's class declares

A type test against an interface (`is`, `as`, a type pattern, a switch arm) SHALL answer what .NET answers off the type: whether the value's class implements the interface, its bases included, whatever members the value has. The twin of a class, a record, a struct and a component SHALL declare the interfaces a test can ask for, which are an interface of the app's own or of a project it references, one of an assembly the runtime carries transpiled whole, and `IDisposable`. A test against any other interface SHALL be refused with EQ2015.

#### Scenario: A class that implements the interface and one that does not

- **WHEN** `object o = new Square(); return o is IShape;` and `object o = new Plain(); return o is IShape;` run, where `Square` implements `IShape` and `Plain` only has its member
- **THEN** they answer true and false, as .NET does

#### Scenario: Through a base, a record and a boxed struct

- **WHEN** a type pattern `IShape s` meets a class derived from one that implements `IShape`, a positional record that implements it, and a boxed struct that implements it
- **THEN** each binds, and its `Sides` is what .NET reads

#### Scenario: A Dispose that is not IDisposable's

- **WHEN** `(o as IDisposable)?.Dispose()` runs over a class that implements `IDisposable` and over one that only has a `Dispose` method
- **THEN** the first is disposed and the second is not, as in .NET

#### Scenario: A test the browser cannot answer

- **WHEN** a program tests `o is IComparable`, `o is IEnumerable`, `o is IEnumerable<int>` or `o is IBox<int>`
- **THEN** the build refuses it with EQ2015

### Requirement: Every member a component's twin holds is written on every component path

A component's twin SHALL hold the indexers, the statics that initialize in order, and the properties with
a body and the static auto-properties its type declares, whichever kind of component it is: a concrete
component, an abstract base however few members it declares, and a primitive one (deriving from
`HtmlElement`). An indexer SHALL be its twin's `item` and `setItem`, and a static that initializes in order
SHALL start as .NET starts it. A concrete component's twin SHALL keep the members it writes today, in the
same order.

#### Scenario: An abstract component base's indexer

- **WHEN** `abstract class Grid : StatelessComponent` declares only `protected int[] _c = new int[3];` and
  `public int this[int i] { get => _c[i]; set => _c[i] = value * 2; }`, `class Cells : Grid` declares `Build`,
  and the code runs `var c = new Cells(); c[1] = 4; var y = (c[2] = 5); return c[1] * 100 + c[2] + y;`
- **THEN** it answers `815`, as in .NET, where the browser threw "item is not a function"

#### Scenario: A primitive component's indexer

- **WHEN** `class Strip : HtmlElement` declares `public int this[int i] { get => i * 10; set => Last = value + i; }`
  and `public int Last { get; set; }`, and the code runs `var s = new Strip(); s[3] = 4; return s[2] + s.Last;`
- **THEN** it answers `27`, as in .NET, where the browser threw

#### Scenario: An abstract component base's statics that initialize in order

- **WHEN** `abstract class Board : StatelessComponent` declares only
  `protected static readonly int[] Seed = new[] { 1, 2, 3 };`, `class Tiles : Board` declares
  `public int At(int i) => Seed[i];`, and the code runs `return new Tiles().At(1);`
- **THEN** it answers `2`, as in .NET, where the base's twin held no `seed` and the browser threw

#### Scenario: A primitive component's bodied and static properties

- **WHEN** `Strip` also declares `public int Twice => Last * 2;` and `public static int Count { get; set; } = 7;`,
  and the code runs `var s = new Strip { Last = 3 }; return s.Twice + Strip.Count;`
- **THEN** it answers `13`, as in .NET, where the browser answered `NaN`

#### Scenario: A concrete component's twin is unchanged

- **WHEN** the shared components, charts and spreadsheets are transpiled
- **THEN** every pinned module is byte for byte what it was

### Requirement: A type named like an enum's union is its own

A vocabulary enum's union SHALL be named, in every module eqc writes, with a character C# cannot spell
(`$DensityValue` for `Density`), so a type of any name an app or the vocabulary declares beside the enum
SHALL be that type, imported from its own module, and never taken for the union. Every top-level non-flags enum
of the vocabulary's assemblies SHALL have its union, an internal one included, since a twin imports the union of
whatever enum its C# names. A `file` enum, whose metadata name no code can say, SHALL have none. A twin SHALL name
a union only for an enum that has one: a nested enum, which is its owner's, and a `file` enum SHALL cross as the
member string they are.

#### Scenario: An app's record named like the union

- **WHEN** an app declares `record DensityValue(int Rows)` and a component whose constructor takes a
  `Density` and a `DensityValue`
- **THEN** the component's module imports `DensityValue` from the app's module and `$DensityValue` from
  the runtime, and it builds and runs as .NET runs it, with type annotations on and off

#### Scenario: An internal enum has its union

- **WHEN** an assembly holds an internal top-level enum, a `file` enum and a public class with a nested enum
- **THEN** the generator's list of unions holds the internal enum, and neither the `file` one nor the nested one

#### Scenario: A twin names no union the runtime does not write

- **WHEN** a class of the vocabulary holds a field of a private nested enum, one of a `file` enum, one of an internal
  top-level enum, and a static array of a public top-level enum
- **THEN** the nested and the `file` fields are annotated `string`, the internal one `$HeldValue`, the array
  `$ProbeErrorValue[]`, and the module imports no union but those two

### Requirement: A named argument and an initializer both reach the twin

A construction that hands its object initializer to the twin as the constructor's trailing config SHALL
place each argument in the parameter the bound tree binds it to, fill the parameters no argument reached
with their defaults counted from the arguments emitted, and pass the initializer in the config slot, so a
named argument beside an initializer keeps both.

#### Scenario: A vocabulary record with a named argument and an initializer

- **WHEN** a component builds `new TextRun(code, Mono: true) { StyleOverride = new TypeStyle(13, …) }`
- **THEN** the twin receives the content, no color and `mono` in its positional parameters and the
  initializer in its config, and the run's `Mono` and its `StyleOverride` are what .NET reads

#### Scenario: Every argument named, out of order

- **WHEN** `new TextRun(Mono: true, Content: "x") { Italic = true }` is built
- **THEN** the twin's content is `"x"`, its `mono` is true and its `italic` is true, as in .NET

### Requirement: A hand-written twin's config takes every member its C# class lets an initializer set

An object initializer on a vocabulary type whose twin the runtime writes by hand SHALL pass the runtime's strict
`tsc` for every member the C# class lets it set, and the twin SHALL hold each value it sets. The config each such
twin's constructor takes, a named interface or a literal written in place, SHALL hold the C# class's public
settable members, those its constructor also takes as parameters included, and nothing C# does not have, but for
the members `vocabulary-config.baseline.txt` names with a reason, a list that may only shrink. A config typed as a
record of anything (`EqConfig`) takes every member.

#### Scenario: A box style's foreground

- **WHEN** a module eqc writes builds `new BoxStyle { Foreground = new ColorToken(Color.Black) }`
- **THEN** the runtime's `tsc` takes it, and the twin's `foreground` holds that token

#### Scenario: A node's config written in place

- **WHEN** a module eqc writes builds `new Group(child) { Label = "Totals", Bookmark = "totals", AlignSelf = CrossAlign.Center, GridSpan = 2 }`
- **THEN** the runtime's `tsc` takes it, and the twin holds `bookmark` `totals`, `alignSelf` `center` and
  `gridSpan` `2`

#### Scenario: A spacer's fixed length

- **WHEN** a module eqc writes builds `new Spacer { FixedLength = 8 }`
- **THEN** the runtime's `tsc` takes it, and the twin's `fixedLength` is `8`

#### Scenario: A member the constructor also takes

- **WHEN** a module eqc writes builds `new Image("a.png", 1, 2) { Label = "Chart" }` and
  `new Group(first) { Child = second }`
- **THEN** the runtime's `tsc` takes both, the image's `label` is `Chart` and the group's `child` is `second`, as
  in .NET, where the initializer runs after the constructor

#### Scenario: Every config of the mirror

- **WHEN** the suite reads every config a class of the hand-written mirror takes, and the C# type of that class
- **THEN** no member differs either way but those the baseline names, and an entry of the baseline that no longer
  differs fails the suite

### Requirement: An HtmlElement subclass runs its constructor as C# does

A class deriving from `HtmlElement` SHALL run its constructor's body in the browser, a block's or an arrow's. Its
parameters SHALL keep their C# defaults, a primary constructor's parameters SHALL be held on each instance, and an
initializer beside the arguments SHALL be applied after the constructor, so every member it reads is what .NET reads.

#### Scenario: An explicit constructor and its default

- **WHEN** `Chip(string label, int size = 2) { _label = label; _size = size; }` is built as `new Chip("a", 5)` and
  `new Chip("b")`, and `Says()` returns `_label + "|" + _size`
- **THEN** they read `a|5` and `b|2`, as in .NET

#### Scenario: A primary constructor

- **WHEN** `class Tag(string label, int size = 2) : HtmlElement` is built as `new Tag("e", 9)`, and `Says()` returns
  `label + "|" + size`
- **THEN** it reads `e|9`, as in .NET

#### Scenario: An arrow constructor feeds what Render builds

- **WHEN** `Blocky(string text) => _text = text;` is built as `new Blocky("g")`, and `Render()` returns
  `new HtmlNode { Tag = "p", TextContent = _text }`
- **THEN** the node's tag is `p` and its text is `g`, as in .NET

### Requirement: A component's dependency leaves no slot before its initializer

A construction of a component whose constructor takes a dependency, built with an object initializer, SHALL pass
its other arguments in the parameters the twin's constructor keeps, fill the kept parameters no argument reached
with their own defaults, and pass the initializer in the config slot after them, so the component holds what .NET
builds whichever way its arguments are written.

#### Scenario: A named argument after the dependency

- **WHEN** a component is built with `new Quark(null, mood: "x") { Size = 3 }`, for
  `Quark(IClock? clock, string mood = "calm")` with `int Size { get; init; }`
- **THEN** it reads `Mood` `x` and `Size` `3`, as in .NET

#### Scenario: No argument after the dependency

- **WHEN** it is built with `new Quark(null) { Size = 5 }`
- **THEN** it reads `Mood` `calm` and `Size` `5`, as in .NET

#### Scenario: The dependency in the middle

- **WHEN** a component is built with `new Middle("a", null) { Tone = "warm" }`, for
  `Middle(string before, IClock? clock, int after = 3)`
- **THEN** it reads `Before` `a`, `After` `3` and `Tone` `warm`, as in .NET

### Requirement: A runtime library's generic, built by an app, keeps its type arguments

A closed construction of a generic class, record or struct the runtime library twins SHALL be marked with its
type arguments wherever an app writes it, as one the app's source declares is, though the app reads that
generic from metadata. A generic the runtime maps to JavaScript's own types, and a construction whose type
arguments are known only at run time, SHALL stay unmarked.

#### Scenario: A factory of the framework's over an app's type

- **WHEN** an app builds `new GestureRecognizerFactoryWithHandlers<HoldThenDrag>(…)`, the factory read from
  the framework's assembly
- **THEN** the value is marked with `HoldThenDrag`, so its runtime type is not that of a factory over another
  type, as in .NET

#### Scenario: A collection of the BCL's

- **WHEN** an app builds `new List<int>()`
- **THEN** it crosses as before, a JavaScript array with no mark

### Requirement: A static generic class keeps one set of statics per closed type

A static generic class SHALL keep one set of statics per closed type, as C# does: each closed type SHALL hold its own
fields and run its type initializer, its static constructor included, on its own first use. The runtime SHALL keep one
object per closed type, made from the class the first time it is used, and the class's static members SHALL read their
statics through the closed type they were reached through. Code outside the class SHALL reach the closed type it names.
The twin SHALL declare no type parameters, since TypeScript refuses a static member that reads them, and SHALL pass the
runtime's `tsc`. A static member reached through a type argument known only at run time SHALL be refused (EQ2018).

#### Scenario: Two closed types hold their own statics

- **WHEN** an app calls `Cache<int>.Keep(1)`, `Cache<int>.Keep(2)` and `Cache<string>.Keep("a")`
- **THEN** `Cache<int>.Hits` is 2, `Cache<string>.Hits` is 1, and each closed type's static constructor ran once, as
  .NET answers, with type annotations and without

#### Scenario: The twin passes tsc

- **WHEN** a static generic class's static members name its type parameter, and another class calls two of its closed types
- **THEN** the class's module declares no type parameters, the other's imports it, and the runtime's `tsc` takes both

#### Scenario: A type argument known only at run time

- **WHEN** a generic method calls `Cache<U>.Keep(u)`
- **THEN** the build refuses it with EQ2018, naming `Cache<U>`

### Requirement: A primary constructor's parameter a method reads is held, however the method reads it

A class's or a struct's primary-constructor parameter that a method, an accessor or a lambda reads SHALL be held by each instance of its twin, whether the read is in a statement, in a local's initializer or in a lambda's body, and the member SHALL answer what .NET answers. A parameter read only by the initializers of the type's properties and fields SHALL stay the constructor's, held by nothing.

#### Scenario: A parameter read only in a local's initializer

- **WHEN** `class Columns(int count) { public int Width(int total) { var each = total / count; return each; } }` is built with 4 and asked for `Width(100)`
- **THEN** the twin answers 25, as .NET does, where it read `this.count` as undefined

#### Scenario: A parameter read only by a lambda a local holds

- **WHEN** `class Tiles(int gap)` reads `gap` only in a lambda a local holds, `Func<int, int> step = k => k * gap`, and `new Tiles(5).Span(3)` is asked
- **THEN** the twin answers 15, as .NET does

#### Scenario: A parameter read by a property's initializer and a local's

- **WHEN** `class Sized2(int side) { public int Size { get; } = side; public int Twice() { var t = side * 2; return t; } }` is built with 7
- **THEN** `Size` is 7 and `Twice()` is 14, as .NET answers

### Requirement: A component may derive from an abstract component of its own

The build SHALL write a component that derives from an abstract component of the app's or the library's own as C# runs
it: the derived component's constructor SHALL hand its base's constructor the arguments of its `: base(…)`, and the
abstract component SHALL be an abstract class whose `Build`, when it declares none, stays abstract for the subclass to
implement.

#### Scenario: The base's constructor receives its arguments

- **WHEN** `NameBox : SheetView` declares `public NameBox(Controller controller) : base(controller)`
- **THEN** its twin's constructor hands `super` the controller, and the base holds it

#### Scenario: The base stays abstract

- **WHEN** `SheetView : StatefulComponent` is abstract and declares no `Build`
- **THEN** its twin is an abstract class with no `build` of its own, and `NameBox`'s twin implements it

#### Scenario: The runtime's views share it

- **WHEN** the spreadsheet's grid and bars derive from `SheetView`
- **THEN** the runtime's strict `tsc` accepts their twins

### Requirement: A generic method declares its type parameters in TypeScript alone

A generic method SHALL declare its type parameters in TypeScript and none in plain JavaScript, where they are a syntax
error that keeps the module from loading, whatever type declares it: a component, a class, a record, a struct or a
static class.

#### Scenario: A component's generic method in plain JavaScript

- **WHEN** a component declares `static T Same<T>(T value)` and its file is compiled in plain JavaScript
- **THEN** the method is written `static same(value)`, the module loads, and a call answers what .NET answers

#### Scenario: The same method in TypeScript

- **WHEN** the same file is compiled in TypeScript
- **THEN** the method is written `static same<T>(value: T)`

### Requirement: A static is one, whichever class names it

A static of a class or a record SHALL be one, whichever derived type the C# names it through and however that name is
spelled: a write, a call, a subscription and an accessor of the app's own that keeps a store reach the one the type that
declares it holds. A class or a record that can be derived from SHALL therefore write each static C# can write (a field that
is not `readonly`, a property that has a setter or keeps a store, a field-like event) as an accessor pair over the type's
own slot, which a derived type inherits to write as well as to read. A static of a type nothing can derive from, one only
the initialization writes, and one whose writes are private and which its own class names as its own, SHALL stay a field
where nothing else orders the type's statics. A static that a derived
type declares again with `new` SHALL be that type's own. A static of a generic class that is not static SHALL stay where the
derived type's name finds it, since .NET keeps one for each closed type and the class has one twin (#2813).

The store of a type's own static SHALL be on that type from the start, at its type's zero where nothing else starts it, so
its first write never reaches the one a base holds under the same name. A static named `Name` or `Length`, two names every
JavaScript class has of its own, SHALL be handed on by the twin of each type that derives from the one that declares it.

#### Scenario: A write through a derived class's name

- **WHEN** `class Bag { public static string? Shared; }` and `class Kid : Bag { }`, and `Bag.Shared = ""; Kid.Shared += "a";`
  runs
- **THEN** `Bag.Shared` and `Kid.Shared` are both `a`, as .NET answers, where `Bag.Shared` stayed empty

#### Scenario: An event subscribed to through a derived class's name

- **WHEN** `Bag` declares `static event Action<int>? Rang` and `static void Ring(int n) => Rang?.Invoke(n)`, a handler is
  added through `Kid.Rang`, and `Bag.Ring(3)` runs
- **THEN** the handler hears 3

#### Scenario: A static the derived class hides

- **WHEN** `Grandkid : Kid` declares `public new static int Count = 40`, and `Grandkid.Count++; Kid.Count++;` runs
- **THEN** `Grandkid.Count` is 41 and `Bag.Count` is 1

#### Scenario: A base whose module reaches the derived class

- **WHEN** `abstract record Shape(int N) { public static int Made = 2; public static Shape Default => new Circle(4); }`,
  `record Circle(int N) : Shape(N)`, and a page reads `Circle.Made`
- **THEN** the page loads and reads 2, its module naming `Circle` as the C# does

#### Scenario: Two classes over two closings of a generic base

- **WHEN** `Users : Store<Users>` and `Orders : Store<Orders>` run `Users.Hits++; Users.Hits++; Orders.Hits++;` over
  `Store<T>`'s `static int Hits`
- **THEN** `Users.Hits` is 2 and `Orders.Hits` is 1, as .NET answers

#### Scenario: A local spelled as the base

- **WHEN** `int Bag = 5; Kid.Count = 2; return Kid.Count + Bag;` runs
- **THEN** it answers 7, as .NET does

#### Scenario: A property that keeps a store

- **WHEN** `Bag` declares `static int Twice { get; set => field = value * 2; }`, and `Kid.Twice = 3;` runs
- **THEN** `Bag.Twice` and `Kid.Twice` are both 6

#### Scenario: A derived class's own store

- **WHEN** `Bag` declares `static string Label => field ??= "bag"`, a sealed `Kid : Bag` declares
  `new static string Label => field ??= "kid"`, and `Kid.Label` is read before `Bag.Label`
- **THEN** they are `kid` and `bag`, as .NET answers

#### Scenario: A static every JavaScript class has a name for

- **WHEN** `Bag` declares `static string Name = "b"` and `static int Length(string text)`, and `Kid.Name = "x"` runs
- **THEN** `Bag.Name` is `x`, and `Kid.Length("abc")` is 3, where the write threw and the call was of a number

### Requirement: A component takes what its caller assigns, whatever it declares

The twin of a component that can be constructed SHALL have a constructor that applies the object initializer the caller wrote,
or the key its factory hands it, once the component's own members have started, whether or not the component declares a
constructor, a property or a field.

#### Scenario: A component that declares only its Build

- **WHEN** a page constructs `new Rule { Key = "k", GlobalKey = held, Bookmark = "b" }` of a `Rule` that declares nothing but `Build`
- **THEN** the component holds the three in the browser, as in .NET, where it held none

#### Scenario: Through its factory

- **WHEN** a page writes `Rule(key: "k")`
- **THEN** the component's key is `k` in the browser

#### Scenario: A component with fields alone

- **WHEN** a page constructs `new Knob { Level = 3 }` of a component whose only members are fields
- **THEN** `Level` is 3 once the component is built, over what the field starts as

### Requirement: An event a type overrides starts before its base's constructor runs

The store of a field-like event a class, a record or a component overrides SHALL start, with its first value where it has one, before the
constructor of its base runs, as a field's does, so a handler that constructor adds SHALL stay in it.

#### Scenario: A handler a base's constructor adds

- **WHEN** `Bell`'s constructor runs `Rang += () => Heard++;` over a virtual event, `Loud : Bell` overrides the event and raises it, and
  `var l = new Loud(); l.Ring(); return l.Heard;` runs
- **THEN** it answers 1, as in .NET

### Requirement: A partial type is one module, written from every declaration of it

eqc SHALL write one module for a type declared `partial`, whatever number of declarations it has and whichever files hold them, with the
members, the attributes, the interfaces and the base class of all of them. What a type starts SHALL run in the order C# runs it: declaration by
declaration, and in each from top to bottom. The names a declaration writes SHALL be read by the usings of its own file, and what they name
SHALL be imported. The build SHALL tell what it refuses at the file and the line of the declaration it is about.

#### Scenario: A page whose Build is in another file

- **WHEN** one file declares `partial class Home : StatefulComponent` with its fields, and another `partial class Home` with its `Build`
- **THEN** the build writes one module `Home`, which extends the component and draws, with nothing said

#### Scenario: A class in two files

- **WHEN** `partial class T { public int A() => 1; }` and `partial class T { public int B() => A() + 2; }` stand in two files, and code
  reads `new T().A() + new T().B()`
- **THEN** it answers 4, as in .NET, where the page threw `a is not a function`

#### Scenario: What a type starts

- **WHEN** three declarations of a class hold field initializers that write to a log, and the second holds its constructor
- **THEN** the log holds them declaration by declaration, and the constructor's body last

#### Scenario: A half that reads a file

- **WHEN** a page reaches a class whose second declaration, in a file of its own, holds a method that calls `File.Exists`, with no mark
- **THEN** the build fails with EQ2112 at that file and that line

#### Scenario: Two overloads of a static class in two files

- **WHEN** two declarations of a static class each hold a method `A`, over an `int` and over a `string`, and a page calls any function of it
- **THEN** the build fails with EQ1007, once, naming both

#### Scenario: A save of one half

- **WHEN** a body changes in one file of a type while the build is served
- **THEN** the module is written again with it
