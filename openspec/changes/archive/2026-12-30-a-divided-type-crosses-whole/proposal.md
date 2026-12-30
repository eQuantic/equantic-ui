# A type divided over its declarations crosses whole

## Why

Closes #3287.

C# lets a type be `partial`: written in several declarations, in one file or in many, and one type all the same. eqc wrote a module for each
declaration and kept the first. A page whose `Build` stands in a second file had none, `new T().A() + new T().B()` over a class in two files
threw `a is not a function`, and a static class whose overloads stand in two files answered with one of them, under a warning that named no
line. Two declarations in one file were an error of their own (EQ2009), whose remedy was to write the type in one piece.

A partial type is ordinary C#: a page beside its data, a catalogue in one file per section, a type a source generator completes.

## What Changes

- A type's module is written once, from every one of its declarations: their members, attributes, interfaces and base, in the order C# reads
  them, each half bound by the usings of its own file.
- What the build says of a type is said at the file and the line it is about, whichever half that is.
- Two overloads of a static class are refused (EQ1007) whichever of its functions a page calls. The refusal used to come only with the
  class's first function.
- **BREAKING** EQ1006 and EQ2009 are gone. A half that reads what only the server has now meets the client boundary, as it would in a type
  written in one file. The remedy is the mark the type or the member already takes: `[ServerOnly]`.
- A partial member whose code one of .NET's own generators writes (`[GeneratedRegex]`, `[LoggerMessage]`, `[LibraryImport]`) stays on the
  server with nothing said, and a call of it from client code is refused where it is written (EQ2010).

## Impact

- Specs: `transpiler-classes`, `transpiler-interfaces`, `transpiler-names`, `referenced-projects`, `client-boundary`, `runtime-regex`.
- Code: `CodeGen/Extensions/DividedTypeExtensions.cs` and every pass that read one declaration of a type.
