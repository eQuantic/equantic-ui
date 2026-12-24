## ADDED Requirements

### Requirement: A static is one, whichever class names it

A static of a class or a record SHALL be read, written, called and subscribed to on the type that declares it, whichever
derived type the C# names it through and however that name is spelled: bare, through a namespace, an alias or an owner. A
static that a derived type declares again with `new` SHALL be that type's own.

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
