## ADDED Requirements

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
