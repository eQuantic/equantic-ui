# Proposal

Closes #3277, under #3142.

## Why

C# takes `[ServerOnly]` on a method in every form it writes one. The build honoured the mark on a type and on a type's own
member, and passed over it in four places with nothing said, so the code the mark keeps on the server was in the browser's
module:

- **A local function and a lambda.** Each is a method C# takes the attribute on. The code around it crosses and runs it.
- **An event of an interface.** A method that implements a marked one is kept with it, and the accessor that implements a marked
  accessor was not. Neither was a static method, an operator or a conversion an interface asks for.
- **The override of a class's marked method.** A call of it was refused, and its body was written all the same.
- **A component's `Build`.** The parser takes it apart from the other methods, whatever it carries.

## What Changes

- `[ServerOnly]` on a local function or a lambda of code that crosses fails the build with EQ2019, at the mark. There is no
  method to leave out: the code around it calls it. The message says to move the code into a `[ServerOnly]` method.
- `[ServerOnly]` on a component's `Build` or an element's `Render`, its own or handed by what it answers, fails the build with
  EQ2019 at the method: the browser draws the component with it, so there is no leaving it out.
- What implements or overrides a marked method is kept on the server in every form C# writes one: a static method, an operator,
  a conversion and an event's accessor beside the instance method. Client code that reaches it is refused (EQ2010), as it is for
  one marked itself. It holds for a contract in the app's own source, in a referenced project's and in a compiled package.
- One reading of the mark, `ServerContract.Keeps`, answers what a twin leaves out, what a call is refused for, and what the
  source generator takes for server code. They were four, and parted where one of them had not been told of a form.

An app whose build now fails had a mark that did nothing. One that built and called the override of a marked method through its
own type is told so at the call.

## Impact

- eqc: `ServerMarksInsideAMethod`, `ServerMarksOnEntryPoints`, and `CrossingMethods`, the reading of a module's methods it shares with EQ2025's.
- The generator: what a method that is handed the mark reads is the server's, so it is not written into the page.
- `openspec/specs/client-boundary`, `docs/DIAGNOSTICS.md`, the attribute's own documentation, and the wiki's Diagnostics and
  Upgrading. No public API moves.

`docs/PRINCIPLES.md`: an instrument that fails beats one that warns, and one reading of a concept for the parts that must agree
on it.
