# Design

## Prior art

**Flutter**. Dart's null safety is sound: a `String` holds no null, a list of them can't be made without its elements, and a value from code that is not
sound is checked where it enters. The compiler can leave a guard out because the type is a proof.

**Blazor** and **.NET MAUI** run the IL on a CLR, where `String.Concat` reads each null as nothing. The type decides nothing there either.

C#'s annotations are a help to the person who writes the code. They are no proof, by design: an array's elements, `null!`, a struct's default and a member
nobody wrote are all null with no warning. So the idea taken is Dart's, that a guard is left out by a proof, with the proof made here, since C#'s types
don't carry one.

## Decisions

### A proof, where there was a belief

The rule was a list of the places flow analysis is wrong: an element, a field another method writes, a variable a lambda shares. Each review of it found
one more, and #2894 is what was left. The list has no end, because every member and every parameter hands on what somebody gave it.

The question is turned round. What makes a text for certain is a short list that does not grow with what an app can do: a constant, a concatenation, an
interpolated string, what .NET answers. From those a proof goes through the values a variable takes and through the bodies of the app's own methods. A
case it misses costs `?? ''`, and never an answer.

### What was weighed

- **Following every write in the program** to the members that hold one, so that a field keeps the plain JavaScript where nobody writes a null to it. It would
  save guards that cost nothing to download, for an index of every write of every referenced project, and one module's text would change with a write in another.
- **Guarding every `string`** with no proof at all. It is as right, and it writes `('a' + n) ?? ''`, which TypeScript refuses for a value that can't be null.
- **Guarding in the runtime**, one call for each addition, costs a call where the operator costs none.

### What of .NET's is believed

A member of .NET's declared to answer a `string` answers one, as its own code does, and the app's code never runs there. Two kinds are not .NET's word: a
member a type of the app's may override, `Exception.Message`, and one that hands on a `T`, `list[0]`, `items.First()`, a delegate's result or a tuple's
item, which is a field of .NET's type and holds what the app put there.

### A field of the app's is never a proof

A `static readonly` field declared with a constant looks like one, and a type's fields start in the order they are written: one read by the line above
it is still empty. A constructor may write another value too. A `const` is the constant itself.

### Flow analysis is asked one thing

A variable declared `string?` and tested is a text, and only flow says it was tested. Its word is taken where it can't come from an annotation: each value the
variable took is a proved text, or one flow itself says may be null, so a test is what changed the answer. A variable a nested function shares and writes
again is outside it, since flow follows the text of the code and not who runs when.

What teaches flow is a short list, and part of it rests on an annotation: a comparison with a value only declared to be there or by an operator the app
writes, an `Equals`, the attributes `[NotNull]`, `[NotNullWhen]`, `[DoesNotReturn]` and `[DoesNotReturnIf]` on the app's own members, and
`Debug.Assert`, which returns in a build that is not a debug one. A variable one of them names, or every variable where a call is said not to return,
takes no word of flow's. The attribute is asked of the parameter a value fills and not of an argument, because C# fills one in six places and writes an
argument in one: a receiver, an operator's operand, a conversion's, an `await`'s and a loop's hold none in the bound tree.

Flow believes a type as well, with no test at all: a parameter marked `[DisallowNull]` starts as not null, and so does each element of an array that says
it holds none. Neither is a null flow itself saw, so neither gives its word any weight.

A `!` changes flow's answer too, and tests nothing. So a read written with one (`s!`) takes no word of flow's, and a variable that takes its own
value (`s = s!`, `s = (any ? s : "x")!`) is a text only where flow says so of that very read.

### An object is asked the same question

`(new Shape[1])[0] + "a"` is the same null in the same place, and JavaScript writes `null` for it too. The type was believed there for one rule longer, and the
annotation of `string? ToString()`, which this change stops reading, was what guarded some of them. So the proof is asked of an object where JavaScript
would read its text itself. Most objects a text takes are made, tested or caught just before, and keep the plain JavaScript.

### A library is compiled beside its app

The class of an app's that derives from a library's is in no compilation of the library's. The whole build is asked instead, as it is for the interfaces an
app takes. The body it reads is noted as read by the library's module, so a save that changes that body alone writes the module again.

### Bodies are read once

A method's `return`s are bound once for each compilation and kept by the symbol. The file is noted as read every time it is asked, so a served eqc compiles
again the modules whose text depended on a body that changed (#1281). A method asked while it is being proved adds nothing to prove: one that calls itself
answers a text where its other values are, and the whole proof is a conjunction, so one value that is no text settles it whoever asks first. The same source
writes the same module on every build.
