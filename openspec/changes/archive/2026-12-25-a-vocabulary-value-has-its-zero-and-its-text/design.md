# Design

## Prior art

- **Flutter** has no struct, so it has no zero to give: Dart's sound null safety makes a field with no initializer an error,
  and a class that wants a neutral value declares it (`EdgeInsets.zero`, `Offset.zero`). A value's text is a `toString`
  each class writes by hand (`Offset(1.0, 2.5)` in `geometry.dart`, and `EdgeInsets`' own in `edge_insets.dart`), and
  dart2js compiles that same method, so the web and the phone print the same. What it costs: each class writes its text, and
  one that does not prints `Instance of 'Foo'`.
- **Blazor** ships .NET to the browser as WebAssembly, or keeps it on the server, so `default(T)` and a record's `ToString`
  are the runtime's own there. What it costs is the runtime's download.
- **.NET MAUI** runs .NET on every target. Its `Point` declares both by hand, a static `Zero` and a `ToString` in the
  invariant culture (`Graphics/Point.cs`).

The SDK writes C# as JavaScript, so it owes both answers itself, and C# already states them: the zero is the language's, and
a record's text is the C# compiler's. Nothing new is asked of whoever declares a vocabulary type.

## Decisions

### The zero is a static of the twin, `$zero()`, for a hand-written twin as for one eqc writes

eqc already calls `$zero()` on every struct it writes. The alternative, kept until now for the vocabulary, was an attribute
saying that the bare constructor is the zero. It is one more thing to remember, fifteen structs had it and the rest did
not, and it cannot be said of a struct whose constructor has defaults of its own (`Transform2D`'s scale of 1, a box's four
edges). One rule serves both kinds of twin, and a test holds it over the vocabulary.

Each `$zero()` answers a new object, although a page never writes a twin in place: a value that arrives from the server is
built on the zero of its type, whose members are then set. Four of them answered the static they equal, so a `SizeValue`
of 44 in the server's state made `SizeValue.Hug` 44 for every component of the page. A test holds it over the runtime's
exports.

### An argument left out is the zero through the twin's own default

eqc writes `undefined` for an optional argument a call skips, and the twin's constructor says what that is. So a twin's
default for a struct is the struct's `$zero()` and never `new X()`: `new Box().Style.BorderSides` is `None`, as in .NET.

### The text is read from the twin's own members, and only what they do not say is generated

The generator could write out every record's members and their types. That is 111 records and 3.7 KB compressed of the
runtime every page loads, most of it the theme's slots, whose text no page prints. A twin already declares its members in
C#'s order, and most values say their own text: a number of the vocabulary is a float, a string is an enum's member unless
the type says otherwise, another record writes itself. So the module carries the rest: the members of a record that prints
one it derives, or prints them out of its constructor's order, and the type of a member whose value does not say it.

That leaves a rule a reader cannot see on one twin: the order of its members is .NET's. `BoxStyle` declared its gradient
after its corners and now declares it where C# does. The test over the vocabulary holds it: it executes the text of every
record on both sides, each member set to something its default is not.

### One registration for the hash and the text

`hashesByValue` listed each mirror file's twins, held to the C# by a test. The text needs the same list, so
`valueTwins({ Point, Size })` registers both under the C# name, and a twin is left out of neither.
