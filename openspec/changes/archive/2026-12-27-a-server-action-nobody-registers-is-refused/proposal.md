# Proposal

Closes #2817, under #2901.

## Why

C# takes `[ServerAction]` on any method. The server registers an action for a public instance method of a component and
for nothing else, and the build said nothing about the difference.

- **On another type's method the body reached the browser.** A class, a record, a struct, a static class, an extension
  and an interface's method had no stub to put in its place, so the code written to run on the server was in the page's
  module, and ran there.
- **On a component's own private, static or explicit method the page called an action nobody has.** The stub was written
  and the call failed when it was made.
- **An override of a marked method crossed too.** The attribute is inherited, so the server ran it as an action of its
  type, while the build read the mark on the override alone and wrote its body as client code.
- **An action's `Name` was read as its text.** `Name = Names.Stored` built a stub for an action of that name, where the
  server registers the constant's value.

## What Changes

- A `[ServerAction]` the server registers no action for fails the build with EQ2025, at the mark. The message names the
  type and the method, and says what to write instead.
- An override of a marked method is an action of its own type, as on the server: its twin holds a stub, with the name and
  the wait its base states.
- An override that answers another type than the marked method fails the build with EQ2025: .NET keeps the two apart, and
  the server would answer the page with what the base's declares.
- A server mark on an accessor of an extension block's member, or of an interface's that the type writes itself, is
  refused with EQ2019, as on any other accessor.
- `Name` is read as the constant it is, and written into the stub as that text.
- `ServerActionAttribute` is sealed, as `ServerOnlyAttribute` is: the server found an attribute derived from it, and the build
  could not say what name or wait such an attribute's constructor gives.

An app whose build now fails had a mark that did nothing, or did harm. It makes the method a public instance method of the
component, or marks the code `[ServerOnly]` and calls it from a Server Action.

## Impact

- eqc: `UnregisteredServerActions`, and `ServerActionMark`, the one reading of the mark, which the source generator shares.
- The generator: what an override of a marked method reads is the server's, so it is not written into the page.
- `openspec/specs/server-actions` and `client-boundary`, `docs/DIAGNOSTICS.md`, and the wiki's Diagnostics, Upgrading and the page that teaches
  Server Actions. The one move of the public API is the seal.

`docs/PRINCIPLES.md`: an instrument that fails beats one that warns, and one reading of a concept for the parts that must
agree on it.
