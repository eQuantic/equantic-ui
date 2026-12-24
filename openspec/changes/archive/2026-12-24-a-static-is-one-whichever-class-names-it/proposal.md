# A static is one, whichever class names it

## Why

C# finds a base class's static through a derived one's name: `Kid.Shared` is `Bag.Shared`, and there is one. Classes extend
each other in the browser, so a read through `Kid` found the base's until the first write, and that write made a property of
its own on `Kid`: from there on the two answered apart, and the build said nothing (#2885).

A class one of whose statics has an initializer that runs code did not have the defect. Its twin holds the statics in slots
of its own and writes each as an accessor pair (#417), and JavaScript finds an inherited accessor for a write as it does for
a read.

## What Changes

- A class or a record that can be derived from writes every static C# can write as such a pair, whatever its initializers
  are: a field that is not `readonly`, a property with a setter or a store its accessors guard, and a field-like event. The
  module that names one through a derived class names what the C# names, as it did.
- A type nothing derives from (a sealed or static class, a struct) and a static only the initialization writes keep their
  fields.
- One that a derived class declares again with `new` stays its own.
- A generic class is left as it was. It has one twin for all its closed types (#2813), whose statics .NET keeps apart, and
  `Users : Store<Users>` and `Orders : Store<Orders>` would count together.

## Alternative left out

Naming the static by the class that declares it, `Bag.shared` for `Kid.Shared`, as a base interface's is (#2655). It was
written and reviewed first. The module then imports the base in place of the derived class, and three things followed from
that: a base whose own module reaches the derived class could not be entered first, a derived class of a referenced project
was no longer named by anything that has it compiled, and a local spelled as the base took the name. The accessors change no
name and no import.

## Impact

- Affected specs: `transpiler-classes`.
- Affected code: `TypeInitializer`. No twin of the SDK's libraries changes: none of their classes that can be derived from has
  a static C# can write.
