# client-boundary Specification

## Purpose
Which code the build reads as client code, what it refuses there, and what it never refuses because it
never crosses: what a page's module holds is exactly what the build checks.

## Requirements

### Requirement: The build reads the code that crosses as client code, and nothing else

The build SHALL check against the client boundary exactly the code a module holds: every member of a
component its twin holds, a stateless component's as much as a stateful one's, and every class, record
and static class that becomes a module. It SHALL NOT check code that never crosses: the body of a
component's `[ServerAction]`, whose twin is a stub written from its signature, a method, an operator or a
conversion marked `[ServerOnly]`, whatever type declares it, an extension block's member included, and a
class marked `[ServerOnly]`. Such a member SHALL be no member of any twin, and what it names SHALL be neither
imported nor refused by a module. Client code that calls such a member, explicitly or through a pattern
(`Deconstruct` in deconstruction or a positional pattern, `Dispose` in `using`, and `GetEnumerator`
with the `MoveNext`, `Current` and `Dispose` of the enumerator it answers wherever the sequence is
read: a `foreach`, a spread `[.. xs]` and a LINQ operator over it), takes it as a method group, bare or
qualified, or applies such an operator or
conversion SHALL fail the build with EQ2010 where it does: a binary, a unary or a compound operator, an
increment, a tuple equality, and a conversion, implicit, spelled as a cast, a foreach's element or a
deconstruction's part.

#### Scenario: A Server Action that reads a file

- **WHEN** a stateful or a stateless page declares `[ServerAction] public Task<bool> Archived() => Task.FromResult(File.Exists(Path.Combine(Path.GetTempPath(), "receipt-1.txt")));`, expression-bodied or block-bodied
- **THEN** the build succeeds, and the page's module holds the action's stub and no name of `File` or `Path`

#### Scenario: A server-only member of a page

- **WHEN** a page declares `[ServerOnly] public bool Warm() => File.Exists("x");`, or a block-bodied one that builds an `HttpClient` and sleeps a `Thread`
- **THEN** the build succeeds, and the page's module holds no member of that name

#### Scenario: A server-only class beside a page in its file

- **WHEN** a page's file declares `[ServerOnly] public static class Disk { public static bool Has(string p) => File.Exists(p); }`
- **THEN** the build succeeds, and writes no module for `Disk`

#### Scenario: A server-only member of a class, a static class or a record

- **WHEN** a class, a static class or a record declares a `[ServerOnly]` method or operator that reads a file
- **THEN** the build succeeds, and its twin holds no such member

#### Scenario: A server-only member of an extension block

- **WHEN** a static class's `extension(string s)` block declares `[ServerOnly] public string Shout() => s + "!";`, or one that reads a file, beside a member that crosses
- **THEN** the build succeeds and the class's twin holds no such member, where the literal body was written into it and the one that reads a file refused (EQ2112); a page that calls `"x".Shout()` fails the build with one EQ2010 at the call, where it built and called `Exts.shout('x')`

#### Scenario: A server-only operator or conversion that client code applies

- **WHEN** a class or a record struct declares `[ServerOnly]` conversions and operators, and a page writes `Amount a = 7`, `(Amount)"abc"`, passes `3` to an `Amount` parameter, writes `a += b`, `(a, 1) == (b, 1)`, `foreach (Amount a in new[] { 1, 2 })` or `(Amount b, int m) = Pair()`
- **THEN** each fails the build with one EQ2010 at the page, where each built and called a static no twin carries (`Amount.fromInt(7)`), as `a + b`, `-a`, `a++` and `a == b` already failed

#### Scenario: A server-only pattern method that client code calls implicitly

- **WHEN** a class declares a `[ServerOnly]` `Deconstruct`, `GetEnumerator` or `Dispose`, and a page writes `var (a, b) = new Pair()`, `(a, b) = new Pair()`, `foreach (var (a, b) in new[] { new Pair() })`, `foreach (var x in new Bag())`, `[.. new Bag()]`, `using (new Lease()) { }` or `using var lease = new Lease();`
- **THEN** each fails the build with one EQ2010 at the page naming the method, where each built and called a method no twin carries

#### Scenario: A server-only method taken as a bare method group

- **WHEN** a class or a page declares `[ServerOnly] string Read()` and takes `Read` as a bare method group, or a class takes as one its own virtual `Read`, which a subclass overrides with a `[ServerOnly]` method
- **THEN** the build fails with one EQ2010 at the group, where it built and wrote `this.read.bind(this)`, as its call and its group through `this.` already failed; a bare group of a method that crosses, and of a virtual in a type no `[ServerOnly]` override can be, builds

#### Scenario: A framework host-only type read by a Server Action

- **WHEN** a page's Server Action returns `Task.FromResult(Matrix2D.Identity.M11)`
- **THEN** the build succeeds, where it was refused with EQ2010 as a type position of the page

#### Scenario: A server-only member of the enumerator a sequence answers

- **WHEN** a class's `GetEnumerator` answers an enumerator whose `MoveNext` is `[ServerOnly]`, or one whose `Dispose` is, and a page spreads the class into an array, `[.. bag]`
- **THEN** each fails the build with one EQ2010 at the page naming that member, where the module would call a member no twin carries

#### Scenario: A LINQ operator over a sequence whose iteration stays on the server

- **WHEN** a class's `GetEnumerator` is `[ServerOnly]`, and a page writes `new Bag().ToArray()`, or `new[] { 1 }.Concat(new Bag())`, which hands the class to an operator as the sequence it reads
- **THEN** each fails the build with one EQ2010 at the page naming `GetEnumerator`, and the array the second starts from is not told

### Requirement: A call through a contract a server-only method fulfils is refused where it is written

Client code whose call or method group binds to an interface member, or to a method that can be
overridden, SHALL fail the build with EQ2010 at that site, naming the method, when a `[ServerOnly]`
method of a type that crosses implements or overrides that member and the call's receiver can be that
type: the receiver's declared type, or for a bare call the type the call is declared in, is that type
or a type it derives from or implements, with matching type arguments when the type implements or
derives from a closed generic (`Bag : IEnumerable<int>`). A covariant parameter matches a receiver's
type argument that the type's own argument converts to by reference (`StringSource : ISource<string>`
behind `ISource<object>`), and a contravariant one a receiver's type argument that converts to the
type's own (`ObjectSink : ISink<object>` behind `ISink<string>`). A receiver whose type is not known, a
type parameter, SHALL be taken to be any. The contracts SHALL be the whole build's, the app's and every
referenced project's, so a project's call through its own contract, which the app fulfils on the server,
is refused where the project writes it. A call bound to a method that is not `[ServerOnly]`, a call
through `base`, a call whose receiver no such type can be, a contract only types that never cross
fulfil on the server, a contract no client code calls, and server code SHALL build. Each site SHALL be
told once, a call through `?.` where the source writes it.

#### Scenario: A call through an interface

- **WHEN** `Circle : IShape` declares `[ServerOnly] public double Area()` and a stateless or a stateful page shows `((IShape)new Circle()).Area().ToString()`, or calls `Area` on an `IShape` parameter in a block body, through a constraint `where T : IShape`, as a method group or through `?.`
- **THEN** the build fails with one EQ2010 at the page naming `Circle.Area`, in the app as in a referenced project, where it built and the browser threw a TypeError

#### Scenario: A call through a base

- **WHEN** `Derived : Named` declares `[ServerOnly] public override string Name()` and a page shows `((Named)new Derived()).Name()`
- **THEN** the build fails with one EQ2010 at the page naming `Derived.Name`, where the browser ran `Named`'s method and answered "base" where .NET answers "derived"

#### Scenario: An explicit implementation and one a base declares

- **WHEN** a page shows `((IPriced)new Gem()).Price()` over `[ServerOnly] double IPriced.Price()`, or `((IRound)new Disc()).Radius()` over `Disc : Round, IRound`, whose base `Round` declares a `[ServerOnly] Radius()`
- **THEN** each fails the build with one EQ2010 at the page, naming `Gem.Price` and `Round.Radius`

#### Scenario: A module a page reaches

- **WHEN** a class's `Told() => Name() + "!"` calls its own virtual, which a subclass overrides with a `[ServerOnly]` method, or a referenced project's `Paint(IShape shape) => shape.Area().ToString()` is handed the app's `Circle`, whose `Area` is `[ServerOnly]`
- **THEN** the build fails with one EQ2010 in the class's file, or in the project's

#### Scenario: A call that can reach no server-only method

- **WHEN** a page shows `new Square().Area()`; `new Plain().Name()` over another override that is not `[ServerOnly]`; `new Loud().Name()`, whose override calls `base.Name()`; `new Mute().Name()` or `new Echo().Twice()`, which calls `Name()` bare, over siblings of `Derived` that do not override it; `((ISealed)new Open()).Seal()` where only a `[ServerOnly]` class and an attribute keep their `Seal` on the server; iterates `IEnumerable<string>` where `Bag : IEnumerable<int>` declares a `[ServerOnly]` `GetEnumerator`; implements a contract with a `[ServerOnly]` method no client code calls; or calls through the contract from a Server Action or a `[ServerOnly]` member
- **THEN** the build succeeds

#### Scenario: A call through a variant interface

- **WHEN** a `[ServerOnly]` method implements `ISource<out T>.Read` on `StringSource : ISource<string>`, or `ISink<in T>.Accept` on `ObjectSink : ISink<object>`, and a page calls `source.Read()` on an `ISource<object>` or `sink.Accept("a")` on an `ISink<string>`
- **THEN** each fails the build with one EQ2010 at the page naming the method

#### Scenario: A receiver variance cannot reach

- **WHEN** the same page calls `Read()` on an `ISource<int>`, which no `ISource<string>` converts to, or `Take("x")` on an `INarrowSink<object>`, which only a `StringSink : INarrowSink<string>` fulfils on the server
- **THEN** the build succeeds

### Requirement: A comparison that reaches a server-only Equals is refused where it is written

Client code that calls `EqualityComparer<T>.Default.Equals`, `Nullable.Equals`, or `Equals` on a struct or a
nullable struct value, each of which asks the value's own equality, SHALL fail the build with one EQ2010 where
the call is written when that equality is marked `[ServerOnly]`, which no twin holds, naming it as a call bound
to it names it: an `Equals(object)` override the value's type declares or inherits, and a typed `Equals`
answering the type's `IEquatable<T>`, which the default comparer asks first and a record's synthesized
`Equals(object)` asks. Where the type does not say whose equality its value answers, a base class that
overrides nothing, an interface, `object` or a type parameter, whose comparer asks the type argument's
`IEquatable<T>` too, the comparison SHALL be refused as a call through the contract it reaches is. A
comparison that can reach no such member SHALL build.

#### Scenario: The default comparer over a class whose Equals is server-only

- **WHEN** a sealed class overrides `Equals(object)` with a `[ServerOnly]` method that answers false, and a page
  calls `EqualityComparer<Vaulted>.Default.Equals(c, c)`, or the same over a class that inherits such an
  override, or over a class whose typed `Equals` answering `IEquatable<T>` is `[ServerOnly]`
- **THEN** each fails the build with one EQ2010 at the call naming the method, as `c.Equals(c)` does, where it
  built, fell back to identity and answered True

#### Scenario: A comparison that may reach one

- **WHEN** `Closed : Open` overrides `Equals(object)` with a `[ServerOnly]` method where `Open` overrides
  nothing, and a page calls `EqualityComparer<Open>.Default.Equals(x, x)`, or the same through an interface
  `Closed` implements, `object` or a type parameter of generic code
- **THEN** each fails the build with one EQ2010 at the call, saying `'object.Equals' may reach 'Closed.Equals'`,
  and generic code in a build whose one server-only equality is a typed one is refused through
  `IEquatable<T>.Equals`

#### Scenario: A struct whose equality is server-only

- **WHEN** a struct overrides `Equals(object)` with a `[ServerOnly]` method, or a record struct's typed `Equals`
  is `[ServerOnly]`, and a page calls `v.Equals(v)`, `a.Equals(b)` over two nullable values,
  `Nullable.Equals(a, b)` or the default comparer of the struct or of its nullable values
- **THEN** each fails the build with one EQ2010 at the call naming the method, where it built and compared the
  struct's members, or called a typed method no twin carries

#### Scenario: A comparison that can reach none

- **WHEN** the same build compares a sealed class with no override and a struct with no `Equals` of its own by
  their default comparer, two nullable values of that struct by `Equals` and `Nullable.Equals`, and two `int`s
  by theirs
- **THEN** each builds and lowers as it did

### Requirement: Client code that reaches an API only a server has is refused once, where it is written

Client code that calls, reads, constructs, groups or extends a member of an API only a server has SHALL
fail the build at that site, with the code of the API: `EQ2112` for `System.IO`, `EQ2102` for
`Microsoft.EntityFrameworkCore` and `System.Data`, `EQ2103` for `System.Net.Http` and
`System.Net.Sockets`, `EQ2104` for `Thread`, `Monitor`, `Mutex` and `Semaphore` of `System.Threading`,
`EQ2105` for `Process` of `System.Diagnostics`, `EQ2106` for `System.Runtime.InteropServices` and
`EQ2107` for `System.Reflection.Emit`. The API SHALL be decided by the namespace of the type that
declares the member, a whole namespace or a type of one, and never by a prefix of the type's name. An
exception type of those namespaces SHALL NOT be refused: it is a value the browser builds and tests by
its type names. Each site SHALL be told once, never also as a member with no translation (EQ2004).

#### Scenario: A call in a stateless page

- **WHEN** a stateless page's Build shows `File.Exists("x") ? "y" : "n"`
- **THEN** the build fails with one EQ2112 at the call, where it was EQ2004

#### Scenario: A construction, a read and a method group

- **WHEN** a page passes `new FileInfo("x")` to a method, shows `Path.DirectorySeparatorChar.ToString()`, or holds `Func<string, bool> Has = File.Exists`
- **THEN** each fails the build with one EQ2112 at the site, where each built and named a class the browser does not have

#### Scenario: A member of a page that crosses

- **WHEN** a field's initializer, a lambda, a private method or a local function of a page calls `File.Exists`
- **THEN** the build fails with one EQ2112 there

#### Scenario: A class a page reaches

- **WHEN** a class, a static class or a record of the app calls `File.Exists`
- **THEN** the build fails with one EQ2112 at the class's file, where it was EQ2004

#### Scenario: An extension and a call through using static

- **WHEN** a page calls `client.GetFromJsonAsync<int>("x")` on an `HttpClient`, or `Exists("x")` under `using static System.IO.File`
- **THEN** the build fails with one EQ2103, or one EQ2112, at the call

#### Scenario: What is no server API

- **WHEN** a page subscribes to an `IObservable<int>`, throws and catches an `IOException`, and holds a field of type `FileInfo?`
- **THEN** none is refused as a server API: the `Subscribe` call is EQ2004, a member with no translation, and the rest builds

#### Scenario: A read through a conditional access

- **WHEN** a page reads `info?.Exists` of a `FileInfo?`
- **THEN** the build fails with one EQ2112 on the line that writes it, where it was told at the file's first line

### Requirement: A type the build writes no module for is refused where client code names it

A type of source, the app's or a referenced project's, for which the build writes no module because it
or a class it derives from is marked `[ServerOnly]` or is an attribute, or because it is declared inside
such a type, SHALL fail the build with EQ2010 at every site where client code writes its name: a call, a
static read, a name qualified by its namespace, a name with its type arguments, `using static`, a method group, a construction, an
operator, an extension's home, a type test, an `as`, a struct's zero, a local's annotation, a member's
annotation in a class or a record, and a Server Action's answer or parameter. Each site SHALL be told
once. A position the module writes as nothing SHALL be free: a component's field or parameter, which is
annotated `any`, a cast, a list of the type, a reference type's zero, the `nameof` operator, a string
literal that holds its name, a type argument of a component's or a class's base list, which a twin
does not write, and a dictionary's key or value type, which a stub annotates `any` as it does the
dictionary. An instance member of such a type read off a value,
which no twin holds, SHALL fail the build with EQ2010 at the read, naming the member, unless the value's
expression holds a refusal already. A component SHALL cross whatever it is marked, where it is not
declared inside a type that never crosses, except one marked `[ServerOnly]` over a class the browser has nothing of, which no
module could extend.

#### Scenario: The app's own server-only class

- **WHEN** the app declares `[ServerOnly] public static class Vault { public static string Key() => "k"; }` and a stateless or a stateful page shows `Vault.Key()`, in an expression body or a block
- **THEN** the build fails with one EQ2010 at the page, where it built and the browser threw `Vault is not defined`

#### Scenario: Every way of naming it

- **WHEN** a page names the app's `[ServerOnly]` types through `App.Model.Vault.Key()`, `Vault.Name`, `new Ledger()`, `Ledger.Open()`, `Key()` under `using static`, `Func<string> f = Vault.Key`, `"x".Sealed()` over a `[ServerOnly]` extension class, `new Secret("x")` of a `[ServerOnly]` record, `new Savings()` over a `[ServerOnly]` base, `o is Ledger`, `o as Ledger`, `default(Amount)` of a `[ServerOnly]` struct, a field of that struct, a local `Ledger? held`, `@nameof(Vault.Key())` of a method named `nameof`, or a Server Action that answers or takes a `Secret`
- **THEN** each fails the build with one EQ2010 at the page, in the app as in a referenced project

#### Scenario: A server-only generic class

- **WHEN** a page shows `Book<int>.Title()` of the app's `[ServerOnly] public class Book<T>`, by its name, its namespace or a using alias of `Book<int>`
- **THEN** the build fails with one EQ2010 at the page, where `Book<int>.Title()` built and named a class nothing wrote

#### Scenario: An attribute class

- **WHEN** a page shows `new MarkAttribute().Of` of the app's `class MarkAttribute : Attribute`
- **THEN** the build fails with EQ2010 at the page, where it built and named a class nothing wrote

#### Scenario: A struct's zero in a type that crosses

- **WHEN** `public static class Shop { public static Amount Price() => default; }` over a `[ServerOnly] struct Amount`, and a page shows `Shop.Price().V.ToString()`
- **THEN** the build fails with one EQ2010 at `Shop`'s file, where `Shop.Price()` answered undefined

#### Scenario: A member read off a value of it

- **WHEN** a page reads `ledger.Describe()`, `ledger.Total` or the group `ledger.Describe` off a `Ledger` parameter, `_ledger?.Describe()` off a field, `((Ledger)o).Total`, `secret.V` off a `[ServerOnly]` record, `amount.V` off a `[ServerOnly]` struct, or `Shop.Price().V`
- **THEN** each fails the build with one EQ2010 at the read naming the member, in the app as in a referenced project, where it built and called a member nothing defines, while `new Ledger().Total` and `Ledger.Open().Total` stay one site each, told where the type is named

#### Scenario: A position written as nothing

- **WHEN** a page declares a field `Ledger? _ledger`, a method taking `Ledger? ledger`, a `List<Ledger>` and its `FirstOrDefault()`, a cast `(Ledger)o`, or shows `nameof(Ledger)`
- **THEN** the build succeeds, and the page's module names no `Ledger`

#### Scenario: Server code names it freely

- **WHEN** a page's Server Action body or `[ServerOnly]` member, a `[ServerOnly]` method of a class that crosses, or another `[ServerOnly]` class names `Vault` and `Ledger`
- **THEN** the build succeeds, and no module names either

#### Scenario: A component marked server-only

- **WHEN** a page places `new Badge()`, a top-level component marked `[ServerOnly]`
- **THEN** the build succeeds, writes `Badge`'s module, and the page imports it

#### Scenario: A base list's type argument

- **WHEN** a page is declared `Home : StatelessComponent, IMark<Ledger>` or `Home : Shell<Ledger>` over a generic base component, or shows a class declared `LedgerHolder : Holder<Ledger>`, in the app or from a referenced project
- **THEN** the build succeeds, and no module names `Ledger`

#### Scenario: A dictionary a Server Action takes, and a string that names the type

- **WHEN** a page's `[ServerAction]` takes a `Dictionary<string, Ledger>`, or a record that crosses holds the literal `"Ledger"`
- **THEN** the build succeeds, the page's module names no `Ledger`, and the record's holds the literal and imports nothing of `Ledger`

### Requirement: A method is server-only when its symbol says so

The build SHALL treat a method, an operator or a conversion as marked `[ServerOnly]` when its symbol
carries the attribute, wherever a semantic model holds its tree, and SHALL read its attribute lists by
name only where none does. A method so marked through an alias, or on the defining half of a partial
method whose implementing half carries no attribute, SHALL be no member of any twin, of a class, a static
class, a record, a struct, a static class nested in a component or a component, nor of the twin of a class or
a record that takes it as an interface's default, nor SHALL a private helper of the interface that only such a
default calls, and what it names SHALL be neither imported nor refused by the module; it SHALL take no name the EQ1007 guard counts, and client code
that calls it SHALL fail the build with EQ2010 where it calls it.

#### Scenario: A method marked through an alias

- **WHEN** a class, a static class, a record, a struct, a static class nested in a component or a component declares `[Keep] public string LoadFromDisk(System.Net.Http.HttpClient client) => File.ReadAllText(new ColdStore().Path + client.BaseAddress);` under `using Keep = eQuantic.UI.Primitives.ServerOnlyAttribute;`, built as eqc builds an app or compiled on its own
- **THEN** the build succeeds, the type's twin holds no `loadFromDisk` and names no `HttpClient`, `File` or `ColdStore`, and the module imports no `ColdStore`

#### Scenario: A partial method marked on its definition

- **WHEN** the same types declare `[ServerOnly] public partial string LoadFromDisk(System.Net.Http.HttpClient client);` and its implementation, with the same body and no attribute
- **THEN** the build succeeds, and the twin and the module's imports hold none of it

#### Scenario: Other members marked through an alias

- **WHEN** a class or a record declares an operator or a conversion marked `[Keep]`, a static class's `extension(string s)` block a member marked `[Keep]`, or an interface a default `string Read()` marked `[Keep]` that a class or a record takes, each reading a file and constructing `ColdStore`
- **THEN** the build succeeds, the twin holds no such member and names no `File` or `ColdStore`, and the module imports no `ColdStore`

#### Scenario: A server-only default a record takes

- **WHEN** a record takes `[ServerOnly] string Read() => File.ReadAllText(new ColdStore().Path);` from an interface, the attribute written on the default
- **THEN** the build succeeds and the record's twin holds no `read`, where the record was refused with EQ1008 as relying on a body nothing could read

#### Scenario: A private helper only a server-only default calls

- **WHEN** an interface declares `[Keep] string Read() => Load();`, or the same marked `[ServerOnly]`, and `private string Load() => File.ReadAllText(new ColdStore().Path);`, and a record or a class takes the default
- **THEN** the build succeeds and the twin holds no `load`, where the helper crossed and its file access was refused (EQ2112)

#### Scenario: A member named like a server-only default

- **WHEN** `record Note(int Read) : IReads` takes `IReads.Read()`, marked `[ServerOnly]` or `[Keep]`
- **THEN** no EQ1007 is reported, where the record was refused as two members on one name

#### Scenario: A server-only overload known by its symbol

- **WHEN** a class, a static class, a record or a struct declares such a `Label(HttpClient)` beside `public string Label(string s) => s;`
- **THEN** no EQ1007 is reported, and the twin holds one `label`

#### Scenario: A client call to such a method

- **WHEN** a page shows `new App.Model.Disk().LoadFromDisk(null!)` over a class whose method is marked through an alias or on its partial definition
- **THEN** the build fails with one error, EQ2010 at the call in the page's file

### Requirement: A server-only override of what the runtime calls is refused where it is declared

A `[ServerOnly]` override of `ToString`, `Equals(object)` or `GetHashCode`, and a `[ServerOnly]` `PrintMembers` a record declares, on a type that crosses SHALL fail
the build with EQ2010 where it is declared: the runtime calls those on its own, for text and for equality,
and no twin holds it. A type that does not cross, and an overload of those names, SHALL build.

#### Scenario: A value shown in a page

- **WHEN** a class, a record or a struct overrides `ToString` with a `[ServerOnly]` method, and a page shows
  `$"{value}"`
- **THEN** the build fails with one EQ2010 at the override, where the browser printed the type's name or its
  synthesized text

#### Scenario: A record's own PrintMembers

- **WHEN** a record that crosses declares `[ServerOnly] private bool PrintMembers(StringBuilder builder)`
- **THEN** the build fails with one EQ2010 at it, naming `Receipt.PrintMembers`

#### Scenario: A type that stays on the server

- **WHEN** the type carrying the override is itself `[ServerOnly]`
- **THEN** it builds

#### Scenario: An overload

- **WHEN** a `[ServerOnly]` `ToString(string)` sits on a type that crosses
- **THEN** it builds, since nothing but the code calls it

### Requirement: A type test of a package's type is refused

`is`, `as` and a type pattern over a type of an assembly the build has no source for SHALL fail the build with
EQ2004 naming the type and its assembly, whatever kind of type it is: nothing in the browser can say a value is
one.

#### Scenario: A class, a struct, an interface and an enum of a package

- **WHEN** a page writes `o is Vendor.Gauge`, `o as Vendor.Gauge`, `o switch { Vendor.Gauge => … }`, or tests
  against a package's record, struct, interface or enum, or through an alias
- **THEN** each fails the build with one EQ2004 naming the type and `Vendor`, where `is` answered true for any
  value and `as` handed the value back

#### Scenario: A refused call told once

- **WHEN** a page calls `string.IsInterned("a")` or `String.IsInterned("a")`
- **THEN** each reports one EQ2004 at the call, and no EQ1001 for the keyword

### Requirement: Every route a comparison takes meets the server-only fence

A comparison the compiler lowers SHALL ask the server-only fence of the equality it reaches by every route: a collection's comparer (`HashSet<T>`, a `Dictionary<TKey, TValue>`'s key, `List<T>.Contains`), a tuple's and an anonymous object's member, and a call through a contract. One that reaches a `[ServerOnly]` `Equals`, or generic code that may reach a server-only typed `Equals`, SHALL be refused with EQ2010 where it is written.

#### Scenario: A collection over a server-only Equals

- **WHEN** client code writes `new HashSet<Vaulted> { c }.Contains(c)`, where `Vaulted` overrides `Equals` with `[ServerOnly]`
- **THEN** the build fails with EQ2010 at that call

#### Scenario: A comparison that reaches none

- **WHEN** client code compares values whose `Equals` is not server-only by the same routes
- **THEN** the build succeeds

### Requirement: A type of the app no component reaches is server code

The build SHALL write a module for a class, a record, a static class or a generated type of the app's own
only when it is reached from the app's components (its pages and its layout among them) through the
imports of sibling modules each written module holds, as a referenced project's type is. It SHALL say
nothing a type never reached reported, and SHALL write no module for it. A component SHALL be a module
wherever its file sits.

#### Scenario: A class that reads a file, named by no component

- **WHEN** an app declares `public static class Disk { public static bool Has(string path) => File.Exists(path); }` and no component names it
- **THEN** the build succeeds, says nothing, and writes no module `Disk`

#### Scenario: The same class, named by a page

- **WHEN** a page shows `App.Model.Disk.Has("x") ? "kept" : "gone"`
- **THEN** the build fails with EQ2112 at `Disk`'s file

#### Scenario: A middleware and a generated regex

- **WHEN** the dashboard sample holds a middleware that reads `HttpContext` and `System.IO.Path`, with no
  `[ServerOnly]`, and a `[ServerOnly]` static class with a `[GeneratedRegex]`, and no component names either
- **THEN** the sample builds with no error, and its served JavaScript is what it was without them

### Requirement: A subscription through a contract a server-only accessor fulfils is refused where it is written

Client code whose `+=` or `-=` binds to an interface's event, or to an event that can be overridden, SHALL
fail the build with EQ2010 at that site, naming the accessor, when an `add` or `remove` marked
`[ServerOnly]` of a type that crosses implements or overrides the accessor the subscription calls, and the
subscription's receiver can be that type, by the rule a call through a contract follows. An explicit
implementation's accessor SHALL count as an implicit one's does. A subscription whose accessor no such
type keeps on the server, the other accessor of the same event included, and one whose receiver no such
type can be SHALL build.

#### Scenario: A subscription through an interface

- **WHEN** `record Signal(int Id) : IHasFired` declares `event Action Fired` with a `[ServerOnly] add`, or
  `class Hidden : IHasFired` declares `event Action IHasFired.Fired` with one, and client code writes
  `public void Take(IHasFired s, Action a) => s.Fired += a;`
- **THEN** the build fails with EQ2010 at the subscription, where .NET answered `1|10` and the browser `0|0`

#### Scenario: A subscription through a virtual event

- **WHEN** `class Derived : Base` overrides `Base`'s `virtual event Action Fired` with a `[ServerOnly] add`, and
  client code writes `public void Take(Base b, Action a) => b.Fired += a;`
- **THEN** the build fails with EQ2010 at the subscription, where .NET answered `1|100` and the browser ran the
  base's accessor and answered `1|1`

#### Scenario: A subscription no server-only accessor answers

- **WHEN** client code writes `s.Fired -= a` on an `IHasFired`, whose `remove` crosses on every type, or
  `s.Fired += a` on a `Sibling : Base` that overrides nothing
- **THEN** the build succeeds

### Requirement: A server mark on an accessor is refused where it is declared

eqc SHALL fail the build with EQ2019 where the accessor is declared, naming the type, the member and the
accessor, for `[ServerAction]` on any accessor, of an event, a property or an indexer, in any type it
writes; and for `[ServerOnly]` on an accessor of a property or an indexer. The mark SHALL be read from
the accessor's symbol, so an alias marks it too, and on either half of a partial property.
`[ServerOnly]` on an event's `add` or `remove` SHALL keep the accessor on the server, as before, and SHALL
NOT be refused. An accessor of an extension block's member is asked as one of the type that holds the block, and an
interface's SHALL be refused, once, where a type that crosses takes the interface, whether it takes the default or writes the
member itself. The mark of a compiled package's interface is in no source, so it SHALL be refused at the accessor the app writes, and
the message SHALL say to implement the interface in a `[ServerOnly]` class, since the mark is not the app's to take off.

#### Scenario: A Server Action on an accessor

- **WHEN** a component declares `public event Action Fired { [ServerAction] add => _f += value; remove => _f -= value; }`
  or `public string Label { [ServerAction] get => "x"; }`, or a class declares an event whose `add` is
  `[ServerAction]`
- **THEN** the build fails with EQ2019 at the declaring file, naming `Fired` or `Label`, where it built, the
  component's `add` was left out of its twin in silence, its getter crossed, and the class's `add` crossed

#### Scenario: A server-only accessor of a property or an indexer

- **WHEN** `record Card(int Id)` declares `public string Note { [ServerOnly] get => "kept on the server"; }`, or
  `class Ledger` declares `public int this[int i] { [ServerOnly] get => i + 42; }`, and client code reads it
- **THEN** the build fails with EQ2019 at the declaring file, naming the member, where the getter crossed into
  the twin with its body

#### Scenario: A mark on the half of an interface's static that defines it

- **WHEN** `partial interface IVault` declares `static partial string Secret { [ServerOnly] get; }` and
  `static partial string Secret { get => "kept on the server"; }`, and client code reads `IVault.Secret`
- **THEN** the build fails with EQ2019 at the declaring file, naming `Secret`, and so does a `[ServerAction]` there

#### Scenario: A mark on an extension's or an interface's accessor

- **WHEN** a static class declares `extension(int n) { public string Kept { [ServerAction] get => "kept on the server"; } }`
  and client code reads `1.Kept`, or an interface declares `string Label { [ServerAction] get; }` and two classes that cross
  write `Label`
- **THEN** the build fails with EQ2019 at the accessor, once, where the getter's body crossed, and so it does for `[ServerOnly]`

#### Scenario: A server-only event accessor

- **WHEN** an event's `remove` is `[ServerOnly]` and client code subscribes with `+=`
- **THEN** the build succeeds, and no twin holds the `remove`'s body

### Requirement: A host-only type of the SDK is refused where client code names it

A type of an assembly of the SDK's marked `[ServerOnly]`, which the runtime has no twin of, and a type declared inside
one, SHALL fail the build with EQ2010 at the site where client code names it: a static read, a call, a construction, and a
type test of any form or an `as` that narrows to it. A test for a type whose value the browser holds as its data alone, a
`Color` or a `FrameTick`, over a value held as anything else SHALL fail the build with EQ2004, for no value says it is one.
A member such a type declares and a type that crosses inherits SHALL be
read off a value of the one that crosses, and a test for a type the runtime has SHALL be that type's, whatever its base is.
A member of a type that crosses, marked `[ServerOnly]` itself or, for a property, on its accessors, SHALL be refused the
same way.

#### Scenario: A test for a base the runtime has no class of

- **WHEN** a page writes `node is FlexNode`, `node as SingleChildNode` or a switch arm over either
- **THEN** the build fails with EQ2010 naming it, where the page built and stopped in the browser at a class nothing
  defines, and `node is Row` builds

#### Scenario: What only a host uses

- **WHEN** a page constructs `new OpenUrlPolicy()`, tests `o is SystemSettings` or calls `SvgDocument.Parse(text)`
- **THEN** the build fails with EQ2010 naming the type

#### Scenario: A type inside a host-only one

- **WHEN** a page constructs `new ComponentBoundary.Expansion()`
- **THEN** the build fails with EQ2010 naming it

#### Scenario: What a host-only base declares

- **WHEN** a page reads `pressable.Child`, which `SingleChildNode` declares
- **THEN** the build succeeds, and the browser reads the child

#### Scenario: What arms a component's services

- **WHEN** a page calls `CapabilityScope.Require<IClock>("Page")` or `CapabilityScope.With<IClock>(clock)`, or reads
  `CapabilityScope.Current`
- **THEN** the build fails with EQ2010 naming the member, and `CapabilityScope.Resolve<IClock>()` builds and asks the
  browser's registry

#### Scenario: A component with a service, composed by its factory

- **WHEN** a screen writes `Ticker("r")` for `class Ticker(IClock clock, string text)`, or for one that takes `IClock?`
- **THEN** the build succeeds, and the twin is given the text, with `undefined` in the clock's place, which it asks the container for
  itself: the scope's call in the factory is asked for no translation

#### Scenario: The zero of one

- **WHEN** a page writes `default(VectorSegment)` or `new VectorSegment[2]`
- **THEN** the build fails with EQ2010 naming the type, where each was written `undefined`

### Requirement: A method only the server calls stays on the server by its contract

A method that implements an interface's method marked `[ServerOnly]`, implicitly or explicitly, for the type that declares
it or for one of the same project that inherits it, or as an interface's default, or overrides one that does, or has a body
that one that does overrides, or overrides a class's method so marked, SHALL stay
out of the twin as if it were marked itself, in a component and in any class that crosses, and client code that names it
SHALL fail the build with EQ2010. A method is one in every form C# writes it: a static one, an operator, a conversion and an
event's `add` and `remove`, those of a field-like event included. What an interface asks SHALL be asked of each type that takes it,
wherever the base it overrides was read from: an override in a type that takes no such interface SHALL cross, whatever another heir of
the same base takes. Where a type that crosses takes the interface and a method of another project answers it, with nothing said there,
eqc SHALL fail the build with EQ2019 at that type, since that project's module holds the method: once for the types derived from
it, once for an event, and at the half of a partial type that takes the interface. The message SHALL say what can be written, which for
the method the browser draws a component with is to take the mark off the contract. A message that refuses a call SHALL name every
member that marks what it reaches. The contract SHALL be read alike from the app's own source, from a referenced project's and from a
compiled package, and the source generator SHALL take the method for server code. One marked `[ServerAction]` SHALL be the action it
says it is. `IHandleMetadata.ConfigureMetadata`, `IRequireAssets.ConfigureAssets`,
`IComponentAssetProvider.ConfigureAssets` and `IServerPrefetch.PrefetchAsync` SHALL be marked so, and `SeoBuilder` and
`AssetBuilder` SHALL be host-only types.

#### Scenario: A page that states its metadata

- **WHEN** a page implements `IHandleMetadata` with `public void ConfigureMetadata(SeoBuilder seo) => seo.Title("a");`, with
  a block or an expression, and carries no mark
- **THEN** the build succeeds, the server writes the title, and the page's module holds no `configureMetadata`

#### Scenario: A base that does not name the contract

- **WHEN** `abstract class SeoPage` writes `public void ConfigureMetadata(SeoBuilder seo)` and `class A : SeoPage,
  IHandleMetadata` is the page, or an interface over `IHandleMetadata` implements it by default for the page
- **THEN** the build succeeds, and no module holds the method

#### Scenario: A base whose method every page overrides

- **WHEN** `abstract class SeoPage : StatelessComponent` writes `public virtual void ConfigureMetadata(SeoBuilder seo)` with
  a body, and the page that names `IHandleMetadata` overrides it and calls `base.ConfigureMetadata(seo)`
- **THEN** the build succeeds, and no module holds either

#### Scenario: An override beside the one that fulfils it

- **WHEN** `Report : Line, IReport` fulfils a `[ServerOnly]` `IReport.Text` by its override of the abstract `Line.Text`, and
  a page calls `new Plain().Text()`, another override of it
- **THEN** the build succeeds, and `Plain`'s module holds its method

#### Scenario: A method of the page's that takes the builder

- **WHEN** a page declares `static void Share(SeoBuilder seo) => seo.Title("a");`
- **THEN** the build fails with EQ2010, and succeeds once the method is `[ServerOnly]`

#### Scenario: An event the server alone subscribes to

- **WHEN** an interface declares `[method: ServerOnly] event Action On;`, in the app, in a referenced project or in a compiled
  package, and a class that crosses writes `public event Action On { add => _ = "kept"; remove => _ = "kept"; }`
- **THEN** the class's module holds neither accessor, and a client's `s.On += a` fails the build with EQ2010, whose message says to
  take the mark off the interface's `On`

#### Scenario: The heirs of one base

- **WHEN** `abstract class Line` declares `abstract string Text();`, in the app or in a referenced project, `abstract class Mid : Line,
  IReport` takes a `[ServerOnly]` `IReport.Text`, and `Report : Mid` and `Plain : Line` override it
- **THEN** no module holds `Report`'s method, `Plain`'s holds its own, a page that calls `new Plain().Text()` builds, and one that calls
  `new Report().Text()` fails with EQ2010, whose message names `IReport.Text`

#### Scenario: A contract another project answers

- **WHEN** a referenced project's `Shelf` writes `public void Of()`, and a class of the app that crosses is `Store : Shelf, IStore`, over
  a `[ServerOnly]` `IStore.Of`
- **THEN** the build fails with one EQ2019 at `Store`, which names both methods and that project, and succeeds once `Shelf.Of` is marked
  there or `Store` answers `IStore.Of` itself

#### Scenario: An event an interface answers by default

- **WHEN** a derived interface writes `event Action IStore.On { add => Help(); remove => Help(); }` for one so marked, with a private
  `Help`, and a class that crosses takes it
- **THEN** the build succeeds, and the class's module holds neither the accessors nor `Help`

#### Scenario: A server value only a kept accessor reads

- **WHEN** a page's accessor so kept reads `options.ApiKey`, and nothing else of the page reads `options`
- **THEN** the page's data does not carry it

#### Scenario: A static member an interface asks for

- **WHEN** an interface declares `[ServerOnly] static abstract string Of();`, or an operator or a conversion so marked, and a class
  that crosses implements it
- **THEN** the class's module holds no such member, and client code that calls it fails the build with EQ2010

#### Scenario: An override of a marked method

- **WHEN** a class declares `[ServerOnly] protected virtual void Of() { }`, and one that crosses overrides it with no mark
- **THEN** the build succeeds, and neither module holds the method, where the override's body crossed

### Requirement: A class over one of .NET's own is refused, unless the base gives it nothing

A class of the app's, or of a referenced project's, that derives from a class of .NET's the runtime has no twin of SHALL fail
the build at every site where client code names it, as one over a package's class does: with the code of the API where the base
is one only a server has, and with EQ2004 elsewhere, naming the base and the class and saying to keep a value of the base in a
member. A class nothing of the browser's names SHALL build. An exception SHALL extend the runtime's own. Where the base gives
its heir nothing, no member of an instance, no interface and only constructors that take nothing, the twin SHALL have no base.
The class SHALL then be what one with no base is: it says its own full name as text, and what a record or a server value holds of
it crosses with its members.
Which classes are which SHALL be read from the runtime and from the class, never from a list of names.

#### Scenario: A list

- **WHEN** a page shows `new Held().Kept` of `class Held : List<int>`
- **THEN** the build fails with one EQ2004 at the page, naming `List<int>` and `Held`, where eqc said nothing and the bundler could
  not resolve `./List`

#### Scenario: A stream

- **WHEN** a page shows `new Held().Kept` of `class Held : MemoryStream`
- **THEN** the build fails with one EQ2112 at the page, naming `MemoryStream`

#### Scenario: What an event carries

- **WHEN** a page raises an `EventHandler<RowPicked>` with `new RowPicked(3)` of `class RowPicked : EventArgs`
- **THEN** the build succeeds, and the handler reads the row .NET's does

#### Scenario: A class only the server uses

- **WHEN** a page keeps a `Journal : MemoryStream` and reads it in its Server Action alone
- **THEN** the build succeeds, and the page's module names no `Journal`

#### Scenario: Every class of .NET's

- **WHEN** a class derives from each public class of .NET's that is not sealed and has a constructor an heir reaches, and a page names
  each
- **THEN** each fails the build at the line that names it, or its module imports only modules the build writes

### Requirement: The code of a type that stays on the server is in no module

A type the build writes no module for, because it or a class it derives from is marked `[ServerOnly]` or is an
attribute, or because it is declared inside such a type, SHALL have none of its code in any module, whichever type
that crosses takes a member of it. A default that an interface declared inside such a type gives, a method, a
property, an indexer or an event, its own or one of another interface's it implements, SHALL be no member of the twin
of a class, a record, a struct, a component or a nested type that takes it, directly, through an interface that
crosses or in a project the app references, nor SHALL a helper such a default calls. The type that takes it SHALL
cross without the member, and a member that type declares itself SHALL cross.

A component and a static class declared inside a type that crosses SHALL be kept by the same question, asked of the type and not
of the word on one declaration: marked through an alias, on another declaration, in the same file or in another, or on a class it
derives from, one has no module, and client code that names it SHALL fail the build with EQ2010.

Client code that uses such a member SHALL fail the build with EQ2010 where it is written, naming the member, when the
receiver can be a type that takes it: a call, a method group, a read or a write of a property or an indexer, the count, the
indexer and the slice that `^` and a range call, a property pattern, an entry of an initializer over what a member holds, a
subscription and a deconstruction. A sealed member of such an interface, which no type that takes it can hold, SHALL be
refused the same way.

A contract of the SDK's, and one of .NET's to walk a sequence, to compare, to order, to dispose and to write a text
(`System.Collections`, `System.Collections.Generic`, `IDisposable`, `IAsyncDisposable`, `IEquatable<T>`, `IComparable` and
`IFormattable`), is one the browser calls for itself, with no name in the code that says so. Any other of .NET's
(`IProgress<T>`, `ICloneable`) is called where the code says so, and SHALL be asked there, as a contract of the app's is. A type that has a member of such a contract only from an
interface that stays SHALL be refused with EQ2010 once, naming the contract and the interface: a plain class where client code
names it or the browser makes it again on what the server sent, at the member that holds it or the type a Server Action returns,
and a record, a struct or a component, whose value the browser rebuilds or draws with its class where no code names
it, where it is declared, at the interface that brings the contract. The code beside it SHALL be asked nothing: a walk, a disposal, an order or a text over an array, a list, what LINQ makes or the contract
itself SHALL build, whichever types take the interface. The non-generic walk of a type that has the generic one SHALL be no
such member, since the browser asks nobody for it.

A glyph and a resource text a class that stays declares SHALL be refused where client code names them, the text SHALL be in no
catalog the browser reads, and a constant SHALL be read as its value. So SHALL the default value of a parameter, which C# copies to the
caller, and an enum, which is names and numbers and holds no code, SHALL cross. A plain class that derives from a class
declared inside a type that stays SHALL be refused with EQ2010 where client code names it, where the browser makes it again and
where client code calls a method of that base or reads a field of it off a value, a property being what the server sent, and a record where it is declared.

#### Scenario: Every way a body reaches a module, against every way a type is kept

- **WHEN** a class, a static class, a struct, a record, a generic class or a component is marked `[ServerOnly]`, by its name, through an alias, on another declaration of the partial type, on a class it derives from or on a type around it, or is an attribute class, and it declares interfaces with defaults, classes, records, structs, static classes, exceptions and components, and types outside it take the defaults
- **THEN** the build succeeds, every type outside crosses, and no module holds any of the code, in the app as in a referenced project, while the same types with nothing marked have all of it in modules

#### Scenario: Client code uses what a type took

- **WHEN** `[ServerOnly] public class Vault { public interface IA { string Go() => "s"; } }`, `public interface IB : Vault.IA { }` and `public class T : IB { }`, and a page writes `((IB)t).Go()`, `t?.Go()`, the group `t.Go` or a call through a type parameter constrained to `IB`, or the member is a property, an indexer, an event or a `Deconstruct` and the page uses that
- **THEN** each fails the build with one EQ2010 on the page's line naming `Vault.IA`'s member, in the app as in a referenced project, and so do `t[^1]`, `t[1..]` and `new Holder { B = { Go = "x" } }` where the count, the slice, the indexer or `Go` is the kept interface's

#### Scenario: A contract that crosses, answered by a kept interface

- **WHEN** `Vault.IA : IRoot` implements `IRoot.Go()` by default, `T : Vault.IA`, and a page calls `Go()` on an `IRoot`, or a default of `IRoot` that `T` takes calls it
- **THEN** the build fails with EQ2010 naming both `IRoot.Go` and `Vault.IA.Go`, at the page or at the default of `IRoot`

#### Scenario: A contract the browser calls for itself

- **WHEN** `Vault.IA : IDisposable` implements `IDisposable.Dispose()` by default, `class T : Vault.IA`, and a page makes a `T` in a `using`, hands it to a method that takes an `IDisposable` or only constructs it, or `Vault.IA` does it for the walk of `IEnumerable<int>`, for `IComparable<T>`, `IComparer<int>`, `IEquatable<T>` or `IFormattable`, or for an `IClock` of the SDK's
- **THEN** the build fails with one EQ2010, on the page's line that names `T`, naming the contract's member and `Vault.IA`, and for `record T : Vault.IA`, a `struct`, a `record struct` or a component at `Vault.IA` in its declaration, one the page only receives from a Server Action included
- **AND** it builds where `T` declares the member itself, and where only a Server Action makes a `T`

#### Scenario: The code beside a contract that stays

- **WHEN** classes take from kept interfaces the walk of a sequence, the `Dispose()` of an enumerator and the text of a value, and a page that names none of them walks an `int[]`, a list, a set or `numbers.Where(…)`, sorts a list, disposes an `IDisposable` or writes an `IFormattable` in a text
- **THEN** the build succeeds

#### Scenario: What a type answers by itself

- **WHEN** `T : IB` declares its own `Go()`, or the page's code runs in a Server Action or in a `[ServerOnly]` member, or only writes `nameof(t.Go)`
- **THEN** the build succeeds

#### Scenario: A glyph and a constant of a class that stays

- **WHEN** a page shows `Icon(Vault.G)` where `[ServerOnly] class Vault` declares the glyph `G`, or `Text(Vault.Name)` of a `const string`
- **THEN** the glyph fails the build with one EQ2010 at the page and is in no module, and the constant is read as its value, and so is the default value of a parameter a kept interface's method declares

#### Scenario: A resource class that stays

- **WHEN** a page reads `Strings.Key`, alone or as the template of `string.Format`, of a resource class marked `[ServerOnly]`
- **THEN** the build fails with one EQ2010 at the page, and no catalog holds the text

#### Scenario: A class over a base that stays

- **WHEN** a page constructs `T : Vault.Base`, or a class derived from `T`, where `[ServerOnly] class Vault` declares `Base`
- **THEN** the build fails with one EQ2010 at the page naming `Vault.Base`, and a Server Action that constructs it builds, while `record T(int C) : Vault.Base` fails it where the record is declared, with or without arguments for the base
- **AND** a page that reads `t.Go()` of `Vault.Base` off a parameter fails it there, and one that reads a member `T` declares, or a property of the base, builds

#### Scenario: A component inside a type that crosses

- **WHEN** a class, a static class, a record, an interface, a component or a type inside another declares a component marked `[ServerOnly]` by its name, through an alias, on another declaration of it or on a class it derives from
- **THEN** no module holds its code, and a page that constructs it fails the build with one EQ2010, while the same component with nothing marked has a module

#### Scenario: A class the browser makes again

- **WHEN** a component's `PrefetchAsync` loads a `T : Vault.IA` into a member, or a Server Action returns it, alone or in a list, and the code the browser runs calls a method of `T`
- **THEN** the build fails with one EQ2010 at the member's type, or at the type the action returns, and it builds where the page reads only what the server sent of it

#### Scenario: A contract the browser never calls for itself

- **WHEN** `Vault.IA : IProgress<int>` implements `Report` by default and `T : Vault.IA` is a class or a record
- **THEN** a page that makes a `T` builds, and one that calls `Report` on an `IProgress<int>` fails with one EQ2010 naming `Vault.IA.Report`

### Requirement: A server-only mark on a part of a method is refused where it is written

eqc SHALL fail the build with EQ2019 at a `[ServerOnly]` on a local function or a lambda of code that crosses to the browser, once,
and the message SHALL say to move the code into a `[ServerOnly]` method. One inside code that stays on the server SHALL NOT be
refused, nor one in code no module holds: the default an interface writes for a member the type writes itself, and a destructor. No
place C# takes the attribute SHALL be passed over but one: the code it stands on is in no module, or the build fails. The one is a
component's class, where the mark means nothing, since a component always ships.

#### Scenario: A local function

- **WHEN** a class that crosses writes `public string Label() { [ServerOnly] static string Of() => Prices.Read(); return Of(); }`
- **THEN** the build fails with EQ2019 at the mark, where the function's body was in the browser's module

#### Scenario: A lambda

- **WHEN** a component's `Build` holds `var of = [ServerOnly] () => "kept";`
- **THEN** the build fails with EQ2019 at the mark

#### Scenario: One in server code

- **WHEN** a `[ServerOnly]` method or a Server Action holds such a local function
- **THEN** the build succeeds

#### Scenario: One in a default the type writes over

- **WHEN** an interface writes `string N() { [ServerOnly] static string Of() => "kept"; return Of(); }` and a class that crosses writes its own `N`
- **THEN** the build succeeds, and no module holds the function

### Requirement: What a component draws itself with is refused the server-only mark

eqc SHALL fail the build with EQ2019, at the method's name, for the `Build` of a component and the `Render` of an element that is
marked `[ServerOnly]`, or that answers an interface's or a base class's method so marked, and the message SHALL say which member
carries the mark. One mark SHALL be told once, and the heirs of a base component that marks its own SHALL NOT be told again. A
method called `Build` that is not the one the component draws with, an overload, one that hides the base's or an interface's written
explicitly, SHALL stay on the server as any other does, and the component SHALL draw with the `Build` it declares or inherits.

#### Scenario: A marked method that is only called Build

- **WHEN** `Report : Card`, over a `Card` whose `Build` draws it, writes `[ServerOnly] public string Build(int year) => Ledger.Read(year);`
- **THEN** the build succeeds, `Report`'s module holds no `build` of its own, and the browser draws it with `Card`'s

#### Scenario: A marked Build

- **WHEN** a component writes `[ServerOnly] public override VisualNode Build(ComponentContext context) => Text("kept");`
- **THEN** the build fails with EQ2019 at `Build`, where the body was in the component's module

#### Scenario: A Build an interface marks

- **WHEN** an interface declares `[ServerOnly] VisualNode Build(ComponentContext context);` and a component implements it with its own `Build`
- **THEN** the build fails with EQ2019 at the component's `Build`, and the message names the interface's method

### Requirement: A server-only member C# or .NET calls without its name is refused where the code makes the call

eqc SHALL fail the build with EQ2010, naming the member, at each expression of code that crosses which runs a `[ServerOnly]` member
without naming it: the `Equals` that `==` and `!=` run over two records, record structs, their nullables and the elements of two
tuples, that `object.Equals` runs, and that a collection, an array or an operator of LINQ finds a value or a key by. A comparison is
asked of the type compared, for its own `Equals` and for the one it inherits, and is not asked of the values that type holds
(#3328). The type compared is the one of the value the code gives, whichever base of it the `==` is written for. A comparison with a
`null` written there runs none. The `GetAwaiter` of an `await`, an extension's included, and the `GetResult` and `OnCompleted` of
what it answers. The `Slice` a range and a list pattern's `..` take a part through, unless the pattern discards it. The `Add` each
element of an initializer or of a collection expression is given to, an extension's included, and the method a `[CollectionBuilder]`
names. The `Append` an interpolation runs on the handler it is written into. And what .NET's own
code runs on a value it is handed: the `GetEnumerator` of a sequence, the `CompareTo` or the comparer's `Compare` of what is
ordered, of the contract .NET looks up first where a type takes several (an heir's own before its base's, and the one over the type
itself before one over a base of it), and the `IFormattable.ToString` of what is formatted. It SHALL be told once for each
expression. An expression that runs no such member SHALL build, whatever else the solution marks. A value typed as a base class, an
interface or a type parameter constrained to one SHALL be asked for each type of the solution it may be. One typed `object`, or by a
type parameter constrained to nothing, SHALL NOT be refused for what it may be, and a sequence that .NET's own code or C#'s makes,
what a method of LINQ answers, a query, an array, an iterator or a collection expression, SHALL NOT be refused for what the
interface it is typed as may be.

#### Scenario: Two records compared

- **WHEN** a record that crosses marks its `Equals(R? other)` `[ServerOnly]`, and client code writes `a == b` over two of it
- **THEN** the build fails with EQ2010 at `a == b`, naming `R.Equals`, where the module compared the members the record's own method does not read

#### Scenario: A sequence handed to .NET's code

- **WHEN** a class marks its `GetEnumerator()`, and client code writes `string.Join(",", bag)`, or holds the bag in an `IEnumerable<int>` and hands that on
- **THEN** the build fails with EQ2010 at the sequence that is handed on

#### Scenario: A record that inherits an equality kept on the server

- **WHEN** `Heir : R` writes no `Equals`, `R` marks its `Equals(R? other)`, and client code writes `a == b` over two `Heir`, looks one up in a queue of them, or keys a dictionary with one
- **THEN** the build fails with EQ2010 at the comparison, naming `R.Equals`, where it built and the browser threw

#### Scenario: A sequence of .NET's own

- **WHEN** the solution holds a class that takes `IEnumerable<int>` and marks its `GetEnumerator()`, and client code writes `string.Join(",", list.Where(n => n > 1))`, `new List<int>(Enumerable.Range(1, 3))` or a spread of a query
- **THEN** the build succeeds, and answers in the browser what it answers in .NET

#### Scenario: An ordering

- **WHEN** a class marks its `CompareTo`, and client code sorts a list of it, orders a query by it, or keys a `SortedDictionary` with it
- **THEN** the build fails with EQ2010, once for each ordering, and an ordering by another key, or by a comparison written there, builds

#### Scenario: An heir with an order of its own

- **WHEN** `C` marks its `CompareTo(C?)`, `D : C, IComparable<D>` writes one that crosses, and client code sorts a list of `D`
- **THEN** the build succeeds and the list is in the order `D` says, and where the mark is on `D`'s the build fails with EQ2010, naming `D.CompareTo`

#### Scenario: A comparer .NET makes

- **WHEN** the solution holds a class derived from `Comparer<int>` that marks its `Compare`, and client code sorts a list with `Comparer<int>.Create(…)`
- **THEN** the build succeeds, and answers in the browser what it answers in .NET

#### Scenario: An await

- **WHEN** a class marks its `GetAwaiter()`, or an extension's, and client code awaits a value of it
- **THEN** the build fails with EQ2010 at the `await`

#### Scenario: A text over a value of any type

- **WHEN** a class marks its `ToString(string?, IFormatProvider?)`, and a generic method of the app writes `$"{value}"` over its own `T`
- **THEN** the method builds, and `$"{amount}"` over the class itself is refused

#### Scenario: A comparison that reads no marked member

- **WHEN** a record derived from one that marks its `Equals` writes an `Equals` of its own, which does not call its base's
- **THEN** `a == b` over two of it builds, and answers as .NET does

#### Scenario: An Add of a collection expression, and its builder

- **WHEN** `Bag b = [1];` in a page adds through `[ServerOnly] public static void Add(this Bag bag, int x)`, or `Tray t = [1];` is made by a `[CollectionBuilder]` method marked `[ServerOnly]`
- **THEN** the build fails with EQ2010 at the element, naming `BagAdds.Add`, or at the expression, naming the method

#### Scenario: An Add behind an interface

- **WHEN** a page writes `new Box { Items = { 1 } }` over `ICollection<int> Items { get; } = new Kept()`, whose `Kept` declares `[ServerOnly] public void Add(int x)`
- **THEN** the build fails with EQ2010 at the element, naming `Kept.Add`

### Requirement: What a collection expression constructs is read as what `new` constructs

A collection expression over a class of the app's SHALL be asked, of an object both sides hold, what a `new` of that class is: what the initializers of its members read, what its construction gives them,
and that an empty one is an object of the class. EQ2021 SHALL refuse the one where it refuses the other.

#### Scenario: A member that starts with another value on each side

- **WHEN** a held `Cart` starts with `private readonly Ids _ids = [1];` and `Ids` declares `public Guid Key = Guid.NewGuid();`, which the browser's code reads
- **THEN** the build fails with EQ2021, as it does for `new Ids { 1 }`

### Requirement: A loop over an array reaches no enumerator of the app's

A `foreach` over an array SHALL build whatever cursor of the app's keeps a member on the server, since .NET's own walks an array. A `foreach` over a sequence held as an interface, which may be
that cursor's, SHALL be refused as before.

#### Scenario: A marked Dispose elsewhere in the app

- **WHEN** some class of the app declares `[ServerOnly] public void Dispose()` on an `IEnumerator<int>`, and a page runs `foreach (var n in new[] { 1, 2 })`
- **THEN** it builds and answers as .NET does, where it failed with EQ2010, and the same loop over a field held as an `IEnumerable<int>` still fails with it
