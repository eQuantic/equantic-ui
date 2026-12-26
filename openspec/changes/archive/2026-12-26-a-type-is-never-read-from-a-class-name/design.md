# Design

## Prior art

- **Flutter** builds for the web with names renamed too, so its framework never decides by one: `runtimeType` is compared as a type,
  and a message goes through `objectRuntimeType(object, 'Name')`, which reads the type's own text in a debug build and the
  words the caller wrote in any other.
- **Blazor** and **.NET MAUI** run .NET, where a generic call knows its type argument: `a.Equals(b)` over `T : IEquatable<U>`
  is resolved by `U` itself, with no value read.

We take Flutter's rule, that what a build renames decides nothing. .NET's answer needs the type argument at run time, which our
generic code does not carry, so the value stands for it.

## Decisions

### 1. The class says which of its types a value is

The test is written by eqc, which knows each type by its symbol: `static $equatableBy = { 'System.IEquatable<T>|decimal':
($value) => $value instanceof Decimal, … }`, beside the map from each contract to its method. It is written only where a value has to be read: for one
interface answered over several types, the class's own among them. A record's own is C#'s, and no method of the twin's answers it: its
test takes a record away from the others, and the members are compared.

*Rejected: every value says its .NET type's name, and the runtime compares names* (what #3065 proposed first). A decimal and a date say theirs
since #3044. A class of the app's does not, so each would carry its full name in every page for a call few make, and a value
of a derived class would need its bases' names as well.

*Rejected: a bundler that keeps names.* It would put every class's name back in the core for what one lookup and four messages read.

### 2. The narrower test goes first, and the one nobody can test is what is left

A whole number is a real too, and a derived class is its base, so `Number.isInteger` is asked before `typeof … === 'number'`,
and a class before each of its bases. An enum's member is held as a string or a number like any other: of several types,
the one that no test tells is the answer when no other matched, since the C# compiled only for one of them. Two such are left out, and the call is answered by
`Equals(object)`, as before.

Types whose values the browser holds alike are such too: two forms of one generic type, or an array and a list. JavaScript erases what
tells them apart, so the first would take every value of the other.

A class or a struct of the same assembly is asked by its .NET name, which its twin declares in `static $interfaces`, where a type test
against an interface already looks (#1464). Its bases' names come with it, so a derived class is its base there too. Only a type that another one asks for
declares its name, so no other class of a page grows.

*Rejected: `instanceof` for those as well.* C# names such a class as a parameter's type alone, so the module imported nothing. The test
made it import the class, and an import that comes back through a class's `extends` stops a page that enters by the base (#2915). A base that
answers for the classes derived from it always would. A type of another assembly keeps `instanceof`: references between assemblies go one way, so its module never
comes back.

What stays unknowable is a double that holds a whole number: `Same(ranked, 1.0)` is taken for an `int` where the class answers both, as one JavaScript number.

### 3. A message is written from what C# calls it

`$typeId` is the identity eqc writes on every component, so its last name is the class's. A node has no such field and needs none: its
`nodeKind` is `NodeKind`'s member. The two kinds of state a position could be asked for are internal classes of the runtime with no
name in C#, so that message names the position alone.
