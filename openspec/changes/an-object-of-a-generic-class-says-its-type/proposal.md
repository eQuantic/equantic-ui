# Proposal

Closes #3313, a Bug.

## Why

An object of a generic class of the app's own that writes no `ToString()` prints `[object Object]` in the browser, and a generic struct
prints a record's text. .NET prints the name of the type with its arguments, ``My.App.Box`1[System.Int32]``. A class with no type
parameter answers right, since its twin carries its name: one twin stands for every closing of a generic type, so it
carries none.

## What Changes

- **An object is given its name where its type arguments are known**: where it is printed, by any road into text, and where it is
  converted to `object`, to an interface or to a base type, after which nothing says what it is. The first name an object is given is
  the one it keeps, so one that says less, its base's, changes nothing.
- **BREAKING**: a text asked where the arguments are not known fails the build with EQ1004: inside the generic code, of the object
  itself or of another, and for an anonymous type's. The message says to write a `ToString()`. It printed `[object Object]`.
- A generic type over a base that writes its own text keeps that text, and a text of its own is never replaced.

## Prior art

- **Flutter**: Dart keeps type arguments at run time, and `Object.toString()` answers `Instance of 'Box<int>'`, in a web build with the
  names the compiler minified.
- **Blazor and .NET MAUI**: .NET's own runtime, so the text is .NET's.

The name could be given where the object is made, which every `new Box<int>()` would then pay for, and a factory in generic code
(`Box.Of(1)`) could not. It is given where a text may be asked, so an app that prints none carries nothing.

## Impact

- Affected specs: `transpiler-records`.
- Affected code: `DefaultText`, `StringConversion`, `ValueFlow`, the two emitters of a twin, and the runtime's `marks`.
