# Design

## Prior art

**Flutter**. Every Dart object answers `toString()` itself, a record included (`(1, b)`), because a Dart value knows its type when it runs,
compiled to JavaScript too: `dart2js` keeps the type beside the value. A Dart list prints its items, which is Dart's rule and not .NET's.

**Blazor** and **.NET MAUI** run the IL on a CLR, where a box holds the type. What `ToString` answers there is what each case here is held to.

The idea taken is Dart's: the value brings what its type would say. It is brought only where C# loses the type, so a value whose type is
still written pays nothing.

## Decisions

### The text is told where the type is lost

The bound tree shows each place a value becomes an `object`, a `dynamic` or an interface, and eqc already marks a list there, as compared by reference
(#954). The same place tells the text: `$eq.held(value, text)`, where `text` is the name of the type or the function that writes the value from
what its type says, the one the static route already uses.

- **Holding the value in a box with its type**, as an enum member and a float are, changes what everything else reads: a tuple in a box is no
  array, a list in one has no `push`. Those two are boxed because a string and a number can hold nothing else.
- **Reading the type off the value** is what the browser cannot do: a `(int, string)`, a `List<object>` and an `object[]` are one array.
- **A property on the value** would reach its JSON, its keys, its equality and every copy. The text is in a `WeakMap` beside it, as the marks
  of #742 and #954 are, so none of them see it and it goes when the value does.

### A generic body is told by whoever calls it

A `T` is written once for every type, and an argument has no conversion on its way into it. The argument is told there, and so is what is
assigned to a field or a property of a `T`, where the generic code is the app's own or a library's compiled from source. .NET's own generic
types hand a value back typed (`List<(int, float)>`), and need nothing. A variable lent by `ref` or `out` is no value handed: what an `in` reads is
told where the reference reads it, and a `ref`'s is not told.

A function's answer and a sequence's items reach a generic body with no such place, and an enum or a float handed to one comes back out
compared with the enum, so it is not boxed. Those stay as they were, stated in #3365. A generic body that knew its type arguments would settle them all, which
is #755's decision.

### A collection held as an interface is told where what writes its members keeps it

Every LINQ call converts its list to an interface, and nearly every method that answers a list answers an `IReadOnlyList<T>`. Telling each of
them its type changed 119 modules of the runtime's own components, to say a name that nothing there writes. What does write it, with nobody
asking for it by name, is the text of a record, a tuple, a pair and an anonymous object, whose members are printed in a log or a test's message. So a collection
is told its type where it goes into a member of one, by whatever writes it there, a deconstruction, a getter of the record's own and the
conversion of a whole tuple included, and where it becomes an `object`, a `dynamic` or an interface that is no collection's.

### A collection nobody told prints an interface's name

`System.Collections.IEnumerable` is the one interface every collection has. It is not what .NET writes, which the browser cannot know there, and
it is the same on every page. The items would read as right until the list is long. A value whose static type is an interface of a collection's
is known to be one, a set and a query that say nothing of themselves included, so its text is asked of a writer of its own. A tuple nobody
told is an array with no mark, and prints as a tuple does.

### A conversion the source shows nowhere tells too

C# keeps some conversions off the syntax: the one of a `??`'s left on the coalescing itself, the ones of a tuple's elements on the tuple's, a
deconstruction's on its parts, and what `as` and a pattern bind on the test. A lambda has one more step, the delegate it is made first. Each
of them tells the value where it is applied, by the same rule, and what lands somewhere no operation names says whether it is printed there.
A cast written in a `string.Concat` is told as well: the argument has the type the cast names, which says nothing of the value.

### A null is asked for where C# says it can arrive

The guard on a `+` stays where the text may be null, and the places widen: a type whose `ToString` is declared to answer null is called as
`x.toString()` and guarded, since `String(x)` turns the null into a word. A variable of a class may hold any class under it, so the classes
of the app that derive from it are asked as well, and one whose family always answers a text keeps the plain JavaScript it had.

A `string` declared to hold a text and given none, by an array's element a property hands on or a `null!`, is believed still (#2894). The rows
written for it here passed because the conformance suite compiled its C# with nullable off, where every `string` may be null. An app
compiles with it on, and so does the suite now.

### What C# makes for a collection expression

`new Named([1, 2])` has no conversion to tell it anything: the expression takes the interface's type, and C# picks the class. It is a list for
`IList<T>` and `ICollection<T>`, an empty array for no elements, and one of three read-only classes the compiler writes for the rest, by whether
the expression is one element and whether everything it spreads says its length. The name is told where the expression is written, by the rule
a conversion follows.

### A record's own `PrintMembers`

C# writes `ToString` as `Name { ` + `PrintMembers(builder)` + ` }`, and a declared `PrintMembers` replaces the one it would synthesize. The twin writes
its text in one expression from the members, which is kept for every record that declares none and derives from none that does. Where one does,
the twin's `toString` calls it with a builder, under a name no other method takes (`printMembers$`, since a record may declare a `PrintMembers(int)` too), and each record of the chain holds one: its own, or the one C# synthesizes, which calls
the base's first. A `base.PrintMembers(b)` over a base outside that chain is written in place, as the append of the base's members.

### An `object` added to a `dynamic`

`object total = 1; dynamic step = 2; total += step;` throws in .NET when it runs, `Operator '+' cannot be applied to operands of type 'object' and
'int'`, and is a concatenation when the `dynamic` holds a string. The browser added as JavaScript does. The two answers depend on a type
only the run has, so the build says so, and names the cast that settles it.
