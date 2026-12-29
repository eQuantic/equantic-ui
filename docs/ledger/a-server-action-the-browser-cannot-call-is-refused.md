- **2026-12-29 · A `[ServerAction]` the browser cannot call is refused, and one that answers with no `Task` is waited for**: a Bug under
  #3142 ([#3279](https://github.com/eQuantic/equantic-ui/issues/3279)). An action is C# to the person who writes it and a call to the
  browser, and five shapes of the first did not fit the second with nothing said: a generic action, one that hides its base's with
  `new`, an `in` argument through an interface, an answer read at once with no `Task`, and a `TimeoutSeconds` from a `const short`.
  The first two are EQ2025, whose question grew from "does the server register it" to "does the server answer a call of it", and the
  server stops at start over a generic action no build of ours read. The answer read at once is awaited where the code is async and
  EQ2026 elsewhere. Two came out while writing the rows: an action that hides a method of its base had its stub under the base's name,
  so a call of it found nothing even under a `Name` of its own, and an action that answers an interface's method with no `Task` gave a
  promise to a call that names no action, so it is refused at the action. A review that had not seen the work found three more: a
  `virtual` action of a generic component stood for heirs that overrode nothing, an answer read inside `SetState` came after the
  screen was drawn, and an `await` written in the arm of a `switch` expression, where the compiler's own function was not async, left a
  module that did not load. The last was there for C#'s own `await` too, and in the initializer that calls `Add`, `Join`, `GroupJoin`
  and `Chunk`. A second one found that the function, now async, waited for a `Task` an arm answers, where C# hands it on: a template's
  own function answers in an array for that reason, and these do now. A third found that a cast between a call and the `Task` it is
  handed to, an enum's to a number, ran over the promise, so the table that writes a cast is asked whether it writes one, and that
  what `SetState` is handed was not looked into where a generic component declares it. A call nobody reads is waited for in async
  code, so a handler that saves and goes on now goes on after the save. `ServerActionMarkConformanceTests` holds what the build
  refuses against what the server registers from the same C#, and `ServerActionAnswerConformanceTests` runs a page's reads in both
  worlds (`openspec/specs/server-actions`).
