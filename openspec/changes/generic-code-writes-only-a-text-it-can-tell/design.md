# Design

## Which types

A value's text is one of three kinds in the browser:

1. **It says it itself**: a number, a text, a bool, a date, a decimal, a class or a record of the app's. Generic code writes it as .NET does.
2. **It is told it where it is handed over**: an array, a list, a delegate, an anonymous object, a value held as data, a tuple with an item of
   those or of the third kind. `Boxing.HeldAsAParameter` tells it where code that knows the type hands it to a `T` as a value.
3. **Nothing can tell it**: an enum's member, a float and a JSON value, which are a JavaScript text, a number or a bool, with no place to keep it.

The third kind is refused wherever the generic code writes it. The second is refused only where what is written was not handed as a value.

A float is of the third kind for the digits its type gives it. A format whose digits are fixed (`N2`, `F1`, `P0`, `C`, `E3`, a constant) writes
the same ones for the float and for the double that holds it, so it is written.

## Where a value came from

`ToldValues` follows a written value back: through a local variable and everything the member gives it, a choice, a member of the source and
everything its type and other generic code give it, and a method of the source and what it returns or puts in an `out`. A parameter handed by
value was told by who hands it, and so was each value of a `params`, which a loop, an index and a lambda LINQ asks of each read. What a
delegate answers, what a sequence somebody else made holds, any other lambda's parameter and a variable lent by reference were not. What it
cannot follow counts as not told, which refuses a list, a delegate or a tuple there and never lets one through in silence.

## Which code

The walk is the one that finds what generic code compares (#3290): every member a closed code hands its type parameter on to, over all the
types that may answer a virtual call. A construction reaches the whole type, and that is too much for a text: an `Option<T>` whose
`ToString` is there for a debugger would refuse every enum. So a member that runs only where code names it is asked there, and the walk of a
type counts the texts of its constructors, its initializers, the members a base or an interface may call and the ones C# calls without a
name (`Add`, `GetEnumerator`, `Deconstruct`, `GetAwaiter`). A `ToString` is asked where a text is written. A text written in a constructor's
guard, for the message of what it throws, runs where the type is made, so it is refused with the rest.

The message tells the app to take a `Func<T, string>` beside the value, so the code that does is taken as it is: a function whose parameter is
the type's own, handed there and never null, leaves the branch that writes the value where none was handed (`label is null ? $"{one}" :
label(one)`) out of what runs. `HandedFunctions` reads which branch each test of it takes, and `HandedOver` carries which functions were handed
from the call to the code it closes.

## A record's text

C# writes a record's `ToString` over its printed members, and one twin holds it for every closing. Where the static type names the record, the
compiler writes the text there from the members of the closed type, as it does for a value held as data, a base's members first and as the
derived record closes them. A record another class derives from closed the same may be that class, whose text is another, so that one is
refused, and the message says to seal it: a `ToneBox : Boxed<Tone>` says nothing of a `Boxed<float>`. A record that holds one of its own kind
(`Node<T>` with a `Node<T>? Next`) has no text a build could write out, and is refused where its `T` needs one.

## What stays out

A value boxed from a `T` into an `object` and written later has no type to show there, which is #755. An object of a generic class whose own
`ToString` writes its `T`, held as an `object`, writes what its twin holds.
