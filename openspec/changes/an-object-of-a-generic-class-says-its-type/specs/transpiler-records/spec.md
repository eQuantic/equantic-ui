## MODIFIED Requirements

### Requirement: A value whose type writes no text writes its full name

A plain class or a plain struct whose type declares no `ToString`, and derives none from a base the app
declares, SHALL write its type's full name as its text, as `Object.ToString` and `ValueType.ToString`
do: its namespace, then the types it is nested in and its own name, joined by `+`. A record SHALL keep
the text it synthesizes, and a type that declares `ToString`, or derives it, SHALL keep its own.

An object of a generic type, or of one declared in a generic type, SHALL write its name with its type arguments, as `Type.ToString`
writes them. One twin stands for every closing of the type, so the name SHALL be given to the object where the arguments are known:
where it is printed, and where it is converted to `object`, `dynamic`, an interface or a base type. The first name an object is given
SHALL be the one it keeps. A text asked where an argument is not known, in the generic code itself, SHALL fail the build with
EQ1004, which says to write a `ToString`, and the text C# writes for a record SHALL NOT, since nothing may ask it.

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

#### Scenario: An object of a generic class

- **WHEN** `class Box<T> { public T? Value; }` is declared in `My.App`, and a page shows `new Box<int>()`, one made by `Make.Of("a")`
  and one held as an `object`
- **THEN** they write ``My.App.Box`1[System.Int32]``, ``My.App.Box`1[System.String]`` and the name it had where it became an
  `object`, where each wrote `[object Object]`

#### Scenario: A generic object that asks its own text

- **WHEN** `class Held<T> { public string Text() => $"{this}"; }`
- **THEN** the build fails with EQ1004, saying to write a `ToString` in `Held<T>`
