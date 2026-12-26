# Proposal

Closes #2942 and #2943, two Bugs under #2901.

## Why

A list a component that loads on the server holds belonged to nobody in particular once the page hydrated:

- **The list its page handed it became a copy** (#2942). The document carries every member the component's code in the
  browser reads, its arguments included, and what the document carried was written over the argument its parent had just
  handed. What the component added to the list never reached the page that drew it, and what the page changed in place
  never reached the component. In .NET, and in a component that loads nothing, both hold one object.
- **The list the server loaded was shared** (#2943). The document keeps what was loaded for a component that leaves and
  comes back (#2677), and a list with nothing to convert, a `List<string>` say, was landed as the document's own array.
  What the first instance did to it was what the next one showed.

## Prior art

- **Flutter** has no server render, so nothing crosses. A `State` reads its widget's own object through `widget`
  (`packages/flutter/lib/src/widgets/framework.dart`), the one the parent made, and what it loads is a field of its own.
- **Blazor** (`src/Components/Components/src/PersistentState`, v10.0.0). A property says itself that it is persisted,
  with `[PersistentState]`, which is a cascading value and never the `[Parameter]` a parent hands. So an argument is the
  parent's object on both sides. `PersistentValueProviderComponentSubscription.RestoreProperty` reads the value out of
  its JSON for the instance that asks, so no two hold one object.
- **.NET MAUI** has no server render.
- **What we do.** Both keep a parent's object the parent's, and give each instance a loaded value of its own, and so do
  we now. Neither has our middle case, because in neither can what loads write into an argument and have it cross: a
  prefetch may fill the list it was handed, and what it added is what the server drew. An app writes nothing to say
  which: the browser tells it from the data.

## What Changes

- **An argument that is an object stays the parent's** where the server left it as it was handed. The document's copy
  lands only where it says something else, which is what the prefetch made of it. The page's object is read by the
  members the document names, against the document's own text, once for each argument of what an element took. Comparing
  it with the value rebuilt from that text replaced the page's object wherever a class holds more than it writes: a
  member computed from a private field is another one after the rebuild, or throws.
- **Where the text says it another way, the rebuilt value decides.** A float crosses with fewer digits than the browser
  holds, and rounding what the page holds to find out took a double the prefetch had rounded for one it had left alone.
  The rebuilt value has the member's C# type. A member the text leaves out is one the server says is null, unless the
  object is kept behind its base's type and the rebuilt base does not name it.
- **An object is the argument it was, whatever was done to it since.** A component that packs into its page's list is
  handed that list on the next build, says what another component was loaded with, and is told by the list itself: for
  an element that stays, for one a navigation reaches and for one that left and comes back. Told by its text first, it
  took the other one's data, and so did an element handed the list of the row beside it while the two said the same.
- **A page the reader comes back to takes what the server loads for it then.** A list that outlives the page, a cart a
  service keeps, may have changed since the page's data landed. What the prefetch adds to it lands, and what the server
  says of it as it once was does not take back what the reader did.
- **What lands is the instance's own.** Each one that takes an entry gets a new list, dictionary or set, the ones inside
  it included, and the document's stays as the server wrote it.
- **An argument that is a value lands as it did**, a number, a text or none: it is the same one on both sides, or the
  server's code wrote it.

## Limits

- A member the server and the browser compute to different answers, from the time or the machine, makes the document say
  something else than the page's object. What was loaded lands, as it did before this change.
- So does a float in a member whose C# type the page does not carry: an `object`, or a class with no twin of its own to
  say its members' types, and a `byte[]`, which the page carries as text and which lands as that text.
- Behind its base's type, an object the server replaced with one of another derived type, or cleared a member of that its
  class leaves out when it is null, may be written as one left alone is. The page's own object stays there: the base the
  browser rebuilds does not say which members it has.
- What lands of a class the browser rebuilds from its members alone shares what no page carries, a private list say, with
  the page's object, as it did before this change.

## Capabilities

### Modified Capabilities

- `hydration-contract`: "What the server loaded stays with its component" says whose an object is.
- `component-testing`: "A page a test changes keeps what it loaded" tells an argument by the object too, as the browser does.

## Impact

`src/eQuantic.UI.Runtime`: `core/component.ts`, `shared/lowering/server-data.ts` and `utils/own-copy.ts`. The
tester's copy of the same rule (#2726), in `eQuantic.UI.Web`: `LoadedData`, `LoadedClaim` and `HandedValues`. The
wire, the server and what eqc writes do not change. An app that read the page's list after a component had changed it
now sees the change, which the migration notes say.
