# Design

## Prior art

- **Flutter.** Dart binds each of these to an interface and not to a name: `await` waits for a `Future` and answers any other value as it is, a collection
  literal makes a `List`, a `Set` or a `Map` and no other type, and an extension type or a mixin has no member a class cannot override. An app never has
  the question.
- **Blazor and .NET MAUI.** Both run the assembly the C# compiler wrote, where the call is already there: the compiler resolved the name.
- **Here.** eqc writes the module from the C#, so the call has to be found the way the compiler found it. It is asked of the compiler and never guessed by
  the name: the bound tree says the `Add` of an initializer, the builder of a collection expression, the awaiter of an `await` and the enumerator of a
  loop. It does not say which `Add` a collection expression calls for each element, so eqc writes the calls C# makes, binds them in the place the
  expression stands, and reads the answer.

## Decisions

- **One lowering for an element.** An initializer's element and a collection expression's went through different code. Both are `AddedElement`, so an
  extension's `Add`, an omitted argument and an element that awaits are written once.
- **One list of what is called without a name** (`CalledByCSharp`), read by what asks which file a module's import means and by what asks which code a
  component runs in the browser.
- **An awaiter of the app's is made a promise by the runtime** (`$eq.task.awaited`), which asks `IsCompleted`, hands the rest to `UnsafeOnCompleted` or
  `OnCompleted`, and answers `GetResult()`, in C#'s order. An awaiter of a task's is the promise itself, so a type that answers one costs nothing.
- **A member an interface keeps for itself has a name of its own** on the twins that carry it, the interface's whole name and the member's (`App$IShown$help`), which no C#
  name can be. Written on the interface's module instead, a call would need the module of an interface that has none today, and a component would not reach
  its own private helpers through `this`. Under the member's name alone it would replace the type's own, which C# keeps apart.
- **An array is never walked by a cursor of the app's.** The bound loop says `IEnumerator`, which every cursor implements. A sequence held as an interface
  still may be anyone's, and is still refused.

## Outside this

- Which sequences of .NET's a loop can never reach a cursor through, past an array's (#3278).
