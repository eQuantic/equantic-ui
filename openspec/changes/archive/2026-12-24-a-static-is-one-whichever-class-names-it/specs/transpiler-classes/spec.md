## ADDED Requirements

### Requirement: A static is one, whichever class names it

A static of a class or a record SHALL be read, written, called and subscribed to on the type that declares it, whichever
derived type the C# names it through and however that name is spelled: bare, through a namespace, an alias or an owner. A
static that a derived type declares again with `new` SHALL be that type's own. A module that names a base's static through a
derived type SHALL evaluate the derived type's module before the base's, so a base whose own module reaches the derived one
loads. A static of a generic class that is not static SHALL stay where the derived type's name finds it, since .NET keeps
one for each closed type and the class has one twin (#2813).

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
- **THEN** the page loads and reads 2, its module evaluating `./Circle` before it names `./Shape`

#### Scenario: Two classes over two closings of a generic base

- **WHEN** `Users : Store<Users>` and `Orders : Store<Orders>` run `Users.Hits++; Users.Hits++; Orders.Hits++;` over
  `Store<T>`'s `static int Hits`
- **THEN** `Users.Hits` is 2 and `Orders.Hits` is 1, as .NET answers

#### Scenario: A local spelled as the base

- **WHEN** `int Bag = 5; Kid.Count = 2; return Kid.Count + Bag;` runs
- **THEN** it answers 7, as .NET does
