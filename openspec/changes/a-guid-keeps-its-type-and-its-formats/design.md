# Design

## Prior art

Flutter has no Guid of its own, and Dart's `String` holds none. Blazor runs .NET, where a boxed Guid is a Guid. The question is .NET's
own, so the answer is measured against it.

## One box, or a class of the runtime's

A Guid could be an object of the runtime's own, as a `decimal` is, and answer everything by itself. It would then cross the wire, key a
dictionary, compare and print through a class, and every page that holds an identifier would pay for it. A text does all of that already:
two of them compare with `===`, order as .NET orders the fields, and write themselves to JSON.

What a text can't say is that it is a Guid, and that is asked only where the static type is gone (an `object`, an interface) or where a
format is written. The box a char is in answers the first, and it is where the formatter already asks a value for its text in a format, so
it answers the second too. The three places that write a format hand the formatter the box: `ToString(format)`, an interpolation's hole and
a composite format whose template may name one.

## What stays

- The text of a Guid boxed by a type parameter's code or read from the server says no type, as a char's does (#755).
- `(Guid)o` takes a text written exactly as .NET writes a Guid, for that same reason, and refuses any other.
