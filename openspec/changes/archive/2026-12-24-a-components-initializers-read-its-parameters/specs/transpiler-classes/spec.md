## ADDED Requirements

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

## MODIFIED Requirements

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
