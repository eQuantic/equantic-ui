# transpiler-names Specification

## Purpose
How eqc names what it writes: a local function, a reserved word, and every declaration a reader
reads, so that no name it changes lands on one its scope already holds.

## Requirements

### Requirement: A renamed local function lands on no name its scope holds

A local function SHALL be camel-cased and made a legal JavaScript identifier, and SHALL take a `$`
where the member around it already declares that name. Its declaration, a method group and a direct
call SHALL all use the same name.

#### Scenario: A local and a local function that differ by case

- **WHEN** `string log = ""; var d = new Dictionary<string, int> { ["a"] = 1 }; int D() { log += "d"; return 7; } d.GetValueOrDefault("a", D()); return log;` runs
- **THEN** it answers `"d"`, as in .NET, and the module loads

#### Scenario: A parameter named like the function

- **WHEN** `int D() => 7; int Use(int d) => d + D(); return Use(1);` runs
- **THEN** it answers 8, as in .NET

### Requirement: A reserved word is escaped with a `$`

A name that is a JavaScript reserved word or literal SHALL be escaped with a `$`, which no C#
identifier can hold, on every kind of declaration that writes a name.

#### Scenario: A C# name that ends like the old escape

- **WHEN** `int package = 1; int package_ = 2; return package * 10 + package_;` runs
- **THEN** it answers 12, as in .NET

#### Scenario: A verbatim keyword

- **WHEN** `int @class = 3; return @class;` runs
- **THEN** it answers 3, as in .NET

### Requirement: A declaration and its readers use one spelling

Every parameter (of a component's constructor, a record's method or constructor, and a server
action's stub and the call it forwards), local, and pattern, deconstruction, loop or catch variable
SHALL be declared under the same legal name its readers use.

#### Scenario: A record method with a verbatim keyword parameter

- **WHEN** `public record Box(int N) { public int Plus(int @class) => N + @class; }` runs `new Box(3).Plus(4)`
- **THEN** it answers 7, as in .NET

### Requirement: A parameter the body never reads keeps its spelling free

The spelling of a parameter the body never reads (its name with an underscore in front) SHALL be
reserved, so that no local function takes it.

#### Scenario: An unused verbatim parameter beside an underscored function

- **WHEN** `public int M(int @class) { int _class() => 1; return _class(); }` is transpiled
- **THEN** the parameter is `_class$` and the function a different name, so the module declares each once

### Requirement: A name the emitter adds lands on no binding the constructor holds

The config object a constructor takes last SHALL be `props`, and SHALL be `$props` where the C#
constructor already binds `props`, as a parameter or anywhere in its body, since the body shares
the block its parameters are declared in.

#### Scenario: A constructor local named props

- **WHEN** `public TickPage(string label) { var props = label; _label = props; }` is transpiled
- **THEN** the constructor is `constructor(label?: any, $props?: any)` and the module declares `props` once

### Requirement: With no model, a reference reaches a binding of a scope around it

A reference converted with no semantic model SHALL read a parameter, local or local function only
where a scope around it declares that name, and SHALL NOT treat a declaration in a sibling scope of
the same member as its binding.

#### Scenario: A lambda parameter beside a member read

- **WHEN** `System.Func<int, int> f = Component => Component + 1; return Component;` is converted with no model
- **THEN** the lambda reads its parameter and the return reads the component's `this._component`

### Requirement: A base type is named after its twin

The base a class, a component, a primitive or a record extends SHALL be emitted under its twin's
name, the class's own simple name read from its symbol, whatever the source's spelling of it: a
namespace, an alias or `global::`. The module SHALL import that name as it imports every other.

#### Scenario: A primitive whose base is qualified

- **WHEN** an app declares `public sealed class Tag : eQuantic.UI.Web.HtmlElement`
- **THEN** its module declares `class Tag extends HtmlElement` and imports `HtmlElement`

#### Scenario: A base through an alias

- **WHEN** an app writes `using Pail = App.Models.Bucket;` and declares `public class Bin : Pail`
- **THEN** its module declares `class Bin extends Bucket`

### Requirement: A type's own Count is its own

A `Count` read SHALL be spelled by the receiver's symbol: an array and a type of .NET's own
namespaces (`System`, `Microsoft`), a list or a lookup among them, read the array's `length` (or the
size or count of the class the browser holds it as), and a type declared in the app or in a library
it references reads its twin's `count`.

#### Scenario: A library's type

- **WHEN** a component reads `_tally.Count` of `Lib.Tally { public int Count { get; set; } }`, a type of
  a library the app references, and `_rows.Count` of a `List<int>`
- **THEN** its module reads `this._tally.count` and `this._rows.length`

### Requirement: A type reached through its namespace is imported by what it binds

A type the C# reaches through its namespace, part of it, the whole of it or `global::`, through a
using alias, or by its name with its type arguments, SHALL be written by its twin's name and imported by the
symbol the model binds, as a type reached through a using is, whatever member the expression reads from it and
whatever the module holds: a component, a class, a record, a struct or a static class's function. Where no model
binds the name, a file compiled alone, a name with its type arguments SHALL be imported by the name it writes, as a
plain name is. An enum or an interface
reached that way SHALL import no module.

#### Scenario: A type reached through part of its namespace

- **WHEN** inside `namespace App.Chat`, `Portal.Fold.Text(2)`, `Portal.Fold.Max`, `new Portal.Tally().N` and `Portal.Tally.Zero` name the types of `App.Portal`
- **THEN** the module imports `Fold` and `Tally`, and each answers what .NET answers

#### Scenario: A type reached through its whole namespace, and through global::

- **WHEN** `App.Portal.Fold.Text(1)` and `global::App.Portal.Tally.Zero`
- **THEN** the module imports `Fold` and `Tally`, and each answers what .NET answers

#### Scenario: A type reached through a using alias

- **WHEN** `using F = App.Portal.Fold;` and `F.Text(4)`, `F.Max`, and `using Counter = App.Portal.Tally;` and `new Counter().N`
- **THEN** the module writes and imports `Fold` and `Tally`, and each answers what .NET answers

#### Scenario: An enum's member reached through its namespace

- **WHEN** `Portal.Mood.Loud` and `App.Portal.Mood.Calm`
- **THEN** each is its member's value, and the module imports no module of the enum's name

#### Scenario: A vocabulary type the runtime ships no twin for

- **WHEN** `CurveEvaluator`, which is `[ServerOnly]`, is named bare, through its namespace or through a using alias
- **THEN** the build fails with EQ2010 where it is written, and no module imports its name

#### Scenario: A static member of a generic type

- **WHEN** a class reads `Cache<string>.Hold(5)`, `Cache<string>.Hits` or `Cache<string>.Name` of `App.Store.Cache<T>`, the app's or a referenced project's, and names the type nowhere else
- **THEN** its module imports `Cache`, and each answers what .NET answers, where the module imported nothing and the read threw

#### Scenario: A generic type reached by each other spelling

- **WHEN** `App.Store.Cache<string>.Hold(6)`, `Store.Cache<string>.Hold(7)`, `global::App.Store.Cache<string>.Hold(8)`, and `Kept.Hold(9)` under `using Kept = App.Store.Cache<string>;`
- **THEN** each module imports `Cache`, and each answers what .NET answers

#### Scenario: A generic type whose twin has another name

- **WHEN** `Math<int>.Twice(4)` of the app's `Math<T>`, and `Kept<int>.Tag(3)` of a `Kept<T>` declared inside `Owner`, written in `Owner`'s own code or under `using static` of it
- **THEN** each is written and imported by its twin's name, `Math$` and `Owner$Kept`

#### Scenario: A static generic class

- **WHEN** `Table<int>.Add(2)` of a static `Table<T>`, by its name, its namespace or an alias
- **THEN** the module imports `Table` and calls the closed type's statics, as #1855 keeps them

### Requirement: A binding the emitted code declares starts with a dollar

Every name the emitted code declares where C# declared nothing, a lowering's accumulator, an arrow's or a comparator's parameter, a loop's variable, SHALL start with a `$`, which no C# identifier holds. The one exception SHALL be a setter's `value`, which is C#'s own name for the value the developer's setter reads.

#### Scenario: A captured local named like an accumulator

- **WHEN** `new[] { 1, 2 }.Sum(v => v + _sum)` reads a local `_sum` that holds 10
- **THEN** it answers 23, as in .NET

#### Scenario: A captured local named like a comparator's parameter

- **WHEN** `new[] { 3, 1, 2 }.OrderBy(x => x * a).First()` reads a local `a` that holds -1
- **THEN** it answers 3, as in .NET

### Requirement: A local named like a global the output reads is renamed

A C# local or parameter whose name is a global the emitted code reads (`crypto`, `undefined`, `Math`, `Number`, `console` and the rest the compiler writes) SHALL be declared and read under that name with a `$`, so the global stays visible to every lowering in its scope.

#### Scenario: A local named crypto

- **WHEN** `var crypto = "xy";` stands beside `Guid.NewGuid()`
- **THEN** the guid is made and the local reads "xy", as in .NET

#### Scenario: A local named undefined

- **WHEN** `int undefined = 5;` stands beside a call whose named argument skips an optional parameter
- **THEN** the skipped parameter takes its default, as in .NET

### Requirement: A verbatim name is written without its escape

A name written with C#'s verbatim escape SHALL be written without it: a member and a `with` key as the name itself (`class`), and a label and a type parameter, declaration and references, through the rule that renames a word JavaScript reserves (`package$`, `class$`). A type, a namespace, a member, a parameter and a local spelled verbatim SHALL be the name C# reads, the one every reference writes: the type's twin, its module, every import of it, every annotation and every scan that names it SHALL use that name, and a record SHALL print it. eqc SHALL read a name from syntax by its value, never by its spelling, and a guard SHALL fail on a source of the SDK that reads an identifier's spelling or a type's syntax as text.

#### Scenario: A member written @class

- **WHEN** `new R2(3).@class` is read, and `new R2(3) with { @class = 5 }` is printed
- **THEN** they answer 3 and `R2 { class = 5 }`, as in .NET

#### Scenario: A label named package

- **WHEN** a loop labeled `package` is left with `continue package` and `break package`
- **THEN** the module parses and the loop counts as in .NET

#### Scenario: A type parameter written @class, one level down

- **WHEN** a method declares `Count<@class>(IReadOnlyList<@class> values, @class[] more)`, in a plain
  class or in a component
- **THEN** it is declared `count<class$>`, its annotations say `class$[]`, the module parses, and it
  counts as in .NET

#### Scenario: A type spelled verbatim

- **WHEN** `namespace Store { public static class @Shelf { public static int @Raise() => 1; } }` is
  compiled as an app's build compiles it, and another module reads `Store.Shelf.Raise()` and
  `Store.@Shelf.@Raise()`
- **THEN** the module is `Shelf`, it declares `export class Shelf`, the reader imports it, and both
  calls answer 1, as in .NET

#### Scenario: A record and an exception spelled verbatim

- **WHEN** `public record @Point(int @X, int Y);` is printed, and `new Store.@Failure("m")`, whose class
  derives from `System.Exception`, is thrown and caught as `Store.Failure`
- **THEN** the record prints `Point { X = 1, Y = 2 }`, and the catch answers `"mTrue"` for
  `f.Message + (f is Store.@Failure)`, as in .NET

#### Scenario: Annotations of a type spelled verbatim

- **WHEN** a property is typed `@Point`, a parameter `@Box`, a local `Store.@Box`, and a cast, a
  pattern, an array and a `List<Store.@Box>` name the type, in a module written with type annotations
- **THEN** every annotation says `Point` or `Box`, the module bundles, and each answers as in .NET

#### Scenario: A method named nameof

- **WHEN** a static class declares `public static int nameof(int x) => x * 2;` and returns
  `@nameof(x) + nameof(x)` from another of its methods, given 3
- **THEN** both are calls of the method, by the bound tree, and the method answers 12, as in .NET

#### Scenario: A source that reads a name by its spelling

- **WHEN** a source of the SDK reads `Identifier.Text`, or the compiler calls `ToString()` on a
  `TypeSyntax`
- **THEN** `NoNameReadAsSpelledTests` fails, naming the file and the line

### Requirement: A member reached through using static translates as its qualified spelling

A .NET type's member reached bare through `using static` SHALL be converted as its qualified spelling is. One the qualified spelling does not translate either SHALL fail the build with EQ2004, reported where the bare spelling is written.

#### Scenario: A clock and a guid reached bare

- **WHEN** `Now`, `UtcNow`, `Today`, `NewGuid()` and `Empty` are read beside `using static System.DateTime` and `using static System.Guid`
- **THEN** they translate as `DateTime.Now`, `Guid.NewGuid()` and the rest do, with no diagnostic

#### Scenario: A member with no translation

- **WHEN** `GetEnvironmentVariable("HOME")` is called beside `using static System.Environment`
- **THEN** the build fails with EQ2004, naming the member and `using static`

### Requirement: Every member of a type holds a key of its own on its twin

eqc SHALL refuse with EQ1007, naming both members, a second member of one type that lands on a key of
its twin another member already holds: the same lowered name and the same static-ness, whatever kind
each member is, a field, a constant, a property, an event, a method, an operator, a conversion, an
extension block's property, indexer or method, and a primary constructor's parameter the twin holds,
which on every type but a record is one a member reads. A member's key SHALL be the name the emitter writes it
under: a field's slot, a hiding method's own name, an operator's and a conversion's static. What the twin
holds as one member SHALL NOT be refused: the two accessors of a property, the two halves of a partial
property, indexer or event, a plain class's field that moved to a slot of its own, a static field of any
type that moved to one, a positional parameter its record redeclares, and a static beside an instance
member of its name. A parameter only initializers read SHALL take no key, on a component as on a class. A static class nested in a type SHALL be checked once, as the module it is, and a
`[ServerOnly]` one, which is no module, SHALL NOT be checked. Along a class chain, eqc SHALL refuse with
EQ1007, naming both members and the base's file and line, a member on the key a member of a base the
source declares holds, statics included, where one of the two is not a method, and an instance property
or event that hides a base's member of its own C# name: an override SHALL stand, and so SHALL a method
that hides a member and holds a name of its own, a static that hides a base's static of its own C# name,
each reached through its own class, and a field that moved to a slot of its own.

#### Scenario: A static field beside a static method of its name

- **WHEN** an app declares `static class Seq { static int next; public static int Next() => ++next; }`
- **THEN** the build succeeds, the field written in a slot of its own, and two calls of `Next()` answer 1
  and 2, as in .NET

#### Scenario: A static auto-property beside a static method of its name

- **WHEN** an app declares `class Cfg { public static int Count { get; set; } public static int count() => 1; }`
- **THEN** the build fails with EQ1007 at `count`, naming `Cfg.count()` and `Cfg.Count`

#### Scenario: A derived method on its base's property

- **WHEN** an app declares `class Base { public int Size => 3; }` and `class Derived : Base { public int size() => 4; }`
- **THEN** the build fails with EQ1007 at `size`, naming `Derived.size()` and `Base.Size` with its file and line

#### Scenario: A derived component's property on its base's field

- **WHEN** a component `Shell` declares `protected string title = "x";`, and a component derived from it
  declares `public string Title => "y";`
- **THEN** the build fails with EQ1007 at `Title`, naming `Page.Title` and `Shell.title`, since a
  component's field does not move

#### Scenario: An override and a hiding method along the chain

- **WHEN** a derived class overrides its base's `virtual int Size`, or declares `new int Size()` beneath
  its base's `int Size => 3`
- **THEN** the build succeeds: the override is the member it overrides, and the hiding method holds
  `size$1`

#### Scenario: A partial property is one member

- **WHEN** a class declares `public partial int Level { get; set; }` and
  `public partial int Level { get => field; set => field = value * 2; }`
- **THEN** the build succeeds, and no EQ1007 names the two halves

#### Scenario: A component's field beside its property

- **WHEN** a stateless component declares `readonly string label = "x";` and `public string Label => label.ToUpper();`
- **THEN** the build fails with EQ1007 at `Label`, naming `Page.Label` and `Page.label`

#### Scenario: Two operators of one symbol

- **WHEN** a record declares `operator +(Sum, Sum)` and `operator +(Sum, int)`
- **THEN** the build fails with EQ1007, naming both operators and asking to keep one

#### Scenario: A plain class's field beside its property

- **WHEN** a class declares `private int level;` and `public int Level { get => level; set => level = value * 2; }`
- **THEN** the build succeeds, the field written in a slot of its own

#### Scenario: A component's parameter a method of its name reads

- **WHEN** a component declares `class Tile(string caption) : StatelessComponent` and `public string Caption() => caption;`
- **THEN** the build fails with EQ1007 at the parameter, naming `Tile(caption)` and `Caption()`

#### Scenario: A component's unread parameter beside a method of its name

- **WHEN** a component declares `class Tile(string caption) : StatelessComponent` and `public string Caption() => "x";`, and no member reads `caption`
- **THEN** the build succeeds, and `new Tile("a").Caption()` is `x`, as in .NET

#### Scenario: A component's parameter that initializes its property through a conversion

- **WHEN** `class Meter(int count) : StatelessComponent` declares `public long Count { get; init; } = count;`
- **THEN** the build succeeds, and `new Meter(3).Count` is a `long` 3, as in .NET

#### Scenario: A component's parameter on an indexer's name

- **WHEN** `class Grid(string item) : StatelessComponent` declares `public int this[int i] => i * item.Length;`
- **THEN** the build fails with EQ1007, naming the indexer and `Grid(item)`

#### Scenario: A server-only class nested in a component

- **WHEN** a component nests `[ServerOnly] static class Backend { static int count; public static int Count => count; }`
- **THEN** the build succeeds, and no module holds `Backend`

### Requirement: A member never takes a name its twin holds itself

eqc SHALL refuse with EQ1007 a member that lands on a name the twin holds itself: an instance
`constructor` on any class but a component, whose `constructor` is EQ2011's, a static `prototype` on any
class, `with` on a record or a struct, and `equals`, `getHashCode`, `toString` and `toJSON` on a class, a
record, a struct or a component. An override whose chain of overridden methods ends at object's
`Equals(object)`, `GetHashCode()` or `ToString()` SHALL stand, and the twin SHALL write it in place of its
own member of that name and write nothing else there. An override of a typed `Equals` a base declares
SHALL leave the twin's `equals` in place. A default the type takes from an interface, or a private
helper copied with one, SHALL meet those names as a member the type declares does, a component's
`constructor` included.

#### Scenario: A record's With method

- **WHEN** a record declares `public Style With(int size) => this with { Size = size };`
- **THEN** the build fails with EQ1007, naming `Style.With(int)` and `with`

#### Scenario: An overload of ToString

- **WHEN** a class declares `public string ToString(string unit)`
- **THEN** the build fails with EQ1007, naming `Temp.ToString(string)` and `toString`

#### Scenario: A struct's Equals override

- **WHEN** a struct declares `public override bool Equals(object? o)`
- **THEN** the build succeeds, and the struct's twin holds one `equals`, the override's

#### Scenario: A record's static ToString

- **WHEN** a record declares `public static string ToString(int v)`
- **THEN** the build succeeds, and the record's text is still the one C# synthesizes

#### Scenario: A default Constructor

- **WHEN** `interface IBuilder { string Constructor() => "c"; }` is implemented by `class Builder`
- **THEN** the build fails with EQ1007, naming `IBuilder.Constructor` and `constructor`

#### Scenario: A component's overload of ToString

- **WHEN** a component declares `public string ToString(string prefix)`
- **THEN** the build fails with EQ1007, naming `Page.ToString(string)` and `toString`

#### Scenario: A derived record's typed Equals override

- **WHEN** `record Base(int X)` declares `public virtual bool Equals(int x)`, and `record Derived(int X, int Y) : Base(X)` overrides it
- **THEN** the build succeeds, and the twin of `Derived` writes an `equals` that compares `Y`

### Requirement: A module names its temporaries by its own code alone

The temporaries a module declares SHALL be numbered by the module's own code alone, the first name its
conversion takes being `$n0`, whatever the build emitted before it: a component's module, a plain class's, a
static helper's and a record's alike. A module's text SHALL be the text it has when it is emitted alone.

#### Scenario: A plain class compiled after one that binds two temporaries

- **WHEN** one compiler compiles a plain class whose method binds two temporaries, then a plain class whose
  method writes `return Name()?.ToUpperInvariant();`
- **THEN** the second module's first temporary is `$n0`, and its text is the text it has when a compiler
  compiles it alone

#### Scenario: A static helper compiled after one that binds two temporaries

- **WHEN** one compiler compiles a plain class whose method binds two temporaries, then a static class whose
  method writes `return Name()?.ToUpperInvariant();`
- **THEN** the static class's first temporary is `$n0`, and its module is the one it has alone

#### Scenario: Two records through one converter

- **WHEN** the record emitter writes the module of a record that binds two temporaries, then the module of
  another, through one converter
- **THEN** the second module's first temporary is `$n0`, and its text is the text it has through a converter
  of its own

### Requirement: A type named by a reserved word or a global takes a `$`

A class, record or struct whose twin the build writes, named by a word JavaScript reserves or by a
global the emitted code reads, SHALL be written, imported and referenced under its name and a `$`,
which no C# identifier can hold, and so SHALL its module. A nested type is named by its owner already,
and a type of .NET's or of the vocabulary keeps its name.

#### Scenario: A class named function

- **WHEN** a class `function` is built, extended by `@class`, tested with `is` and `as`, held in a
  member and an array, and printed
- **THEN** every answer is .NET's, its module is `function$` and `@class`'s is `class$`

#### Scenario: A class named Math beside .NET's

- **WHEN** `Math.Twice(2) + System.Math.Max(1, 2)` runs, `Math` being a class of the app
- **THEN** it answers 6, as in .NET

#### Scenario: A struct named Symbol in a sequence's module

- **WHEN** a class that implements `IEnumerable<int>` holds a field of a struct named `Symbol`, and a
  `foreach` walks it
- **THEN** it walks every element, as in .NET

### Requirement: A member named Component is that member

A bare `Component` SHALL be read by its symbol, as every other name is: a member of that name SHALL be
written as that member, and a local, a parameter or a local function of that name SHALL be that binding.
No name SHALL be mapped to a field the runtime does not declare.

#### Scenario: A property named Component, read inside and outside

- **WHEN** a class sets its `Component` property in its constructor, and one method reads it bare while another class reads it through an instance
- **THEN** both read the value set, as in .NET, where the bare read was a field nothing declared

### Requirement: A module never imports one name for two types

eqc SHALL refuse with EQ1005, before any module of it is written, a module that names a class or a
struct of the source whose twin it writes and a type the runtime carries under one twin name, naming
both types, at the module's declaration. What only server code names (a `[ServerOnly]` member, a Server
Action's body), `nameof`, an attribute and a constant written as its value SHALL NOT count. Two
declarations of one name in one file SHALL be refused with EQ1005, naming both full names, when their
namespaces differ, and with EQ2009 when they are the halves of one type. A name a module takes from one
place only SHALL be imported from there.

#### Scenario: The app's record beside the vocabulary's node

- **WHEN** a page builds `new Text(new Shop.Model.Text("y").Body, TypeRole.BodyM)`, `Shop.Model.Text`
  being the app's record
- **THEN** the build fails with EQ1005: `'Text' names two types in the module of 'Home': 'Shop.Model.Text', and the SDK's 'eQuantic.UI.Primitives.Text'. …`

#### Scenario: The app's record alone

- **WHEN** a helper builds `new Shop.Model.Text("y")` and names no type of the SDK's called `Text`
- **THEN** its module imports `Text` from `./Text`

#### Scenario: Server code

- **WHEN** only a page's Server Action body builds the app's `Text`, and its `Build` the vocabulary's
- **THEN** nothing is reported

#### Scenario: Two records of one name in one file

- **WHEN** one file declares `Shop.A.Card` and `Shop.B.Card`
- **THEN** both are refused with EQ1005, naming `'Shop.A.Card' and 'Shop.B.Card'`

### Requirement: A parameter keeps a value apart from the members its bases declare

A primary constructor's parameter a member reads SHALL be held in a slot of its own, named after its type too
(`title$Home`), where the type inherits a member of its name, on a component as on a plain class. A record's parameter
is its property, whose name it keeps. The document SHALL name the slot so, and a page SHALL be hydrated through it. An
indexer counts as the members its twin carries for it.

#### Scenario: A parameter named like an inherited property

- **WHEN** `class Heading(string title)` declares `public string Title { get; set; } = title.ToUpperInvariant();` and
  `class Page(string title) : Heading(title)` declares `public string Raw() => title;`
- **THEN** `new Page("d").Title` answers `D` and `Raw()` answers `d`, as in .NET

#### Scenario: A page that crosses with one

- **WHEN** that page is drawn on the server and hydrated
- **THEN** the browser reads the property and the parameter as the server wrote each

### Requirement: A type parameter is no type to import

A module SHALL import nothing for a type parameter, a method's, a local function's or its class's own, wherever a
declaration states it: a local, a parameter, a property, a lambda, a pattern, an array, a nullable, a tuple or a type
argument. What a name is SHALL be asked of the model, in a file compiled alone too, and not read from the name: beside a
type parameter that has the name of a type of the app, a member that means that type SHALL import it.

#### Scenario: A component's generic method

- **WHEN** a component's `Copy<T>(List<T> items)` holds `List<T> next = [.. items];`
- **THEN** its module imports nothing named `T`, in TypeScript and in plain JavaScript, compiled in a build or alone

#### Scenario: A parameter named as a type of the app

- **WHEN** a component's `Many<Item>(Item one)` holds `List<Item> all = [one, one];`, and the app has a class `Item` the component names nowhere else
- **THEN** its module does not import `Item`

#### Scenario: The type itself, beside a parameter of its name

- **WHEN** the same component's `Made()` holds `Item one = new();`
- **THEN** its module imports `Item`, and `Made()` answers what .NET answers

### Requirement: A variable and a type of one name are two

A variable C# declares, a local, a parameter, a pattern's, a loop's, a query's or a `catch`'s, SHALL be written under a name no type's twin
has. One whose name starts with a capital SHALL take a `$` after it, at its declaration and at every reference, and so SHALL a class, a
record, a struct, an interface, an enum or a static class no other type declares, whose name does not start with one: its twin, its module
and every import of it, the server's name for a page's module included. A type parameter SHALL keep its name. No name eqc makes, a local
function's it renames or a parameter's that nothing reads, SHALL be one a type is written as.

#### Scenario: A local named like a nested type

- **WHEN** `int Bag = 5; return One.Bag.Held + Bag;` runs over a `Held` of 60
- **THEN** it answers 65, as in .NET, where the browser read the number's `Held`

#### Scenario: A static the class inherits, named by nothing

- **WHEN** `Sack : Bag` runs `int Bag = 1; return Held + Bag;`
- **THEN** it answers 1 more than `Bag.Held`, as in .NET

#### Scenario: A pattern that names its variable as its type

- **WHEN** `o is Shape Shape ? Shape.N + Circle.Made : 0` runs over a `Circle`
- **THEN** it answers what .NET answers, where the browser threw

#### Scenario: A class in lower case

- **WHEN** `var item = new item(); return item.N + global::item.Made;` runs
- **THEN** it answers what .NET answers, where the browser threw, and the module of the class is `item$`

#### Scenario: A local function renamed beside a class in lower case

- **WHEN** a method holds a local `item` in one block, `global::item.Made` in another, and a local function `Item()`
- **THEN** each answers what .NET answers: the function is `item$2`, and `item$` is the class
