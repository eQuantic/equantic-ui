# What a page holds is built in the browser

## Why

A component that prefetches sends its state to the browser, and the browser rebuilds every value it holds from what the
server wrote: a bare object of the value's class, with the public members the wire carries. That is right for a record
of a few numbers. An object of the SDK's, a form's or an editor's controller, stays out of the page since #2771. A class
of the app's own still crosses, and it met the same rebuild (#2922):

- Where the field starts null, the value arrives as the plain object JSON made, with no methods.
- Where the class keeps a list, a listener or a parameter to itself, the first method that reads it throws, or answers as
  if the server had put nothing there.
- Where its base keeps a store for a property the class overrides, the store has no value (#2902).

A drawing of the vocabulary's meets it too: its shapes arrive with no class of their own, and a member the shape works
out is written on the wire and hides the twin's (#2891).

## What changes

- A class of the app's whose code the browser runs is an object of that class there. The one the page's own construction made
  stays and is given what the wire carries, by the setter .NET would call or to the field a get-only property reads. Where the
  field starts null, one is made by the class's constructor, as System.Text.Json makes it. Either keeps its methods, and so
  does what a Server Action answers with.
- A prefetch that puts in one what no wire carries, where code the browser runs reads it, is a build error, EQ2021, which
  names the member, what its class keeps and where to put the values instead. Where the page is handed whole to code the build
  cannot read, it is a warning. Nothing is lost in silence.
- A record whose base keeps a store for a member it overrides is made by its constructor too.
- A vocabulary value's derived members are not written on the wire, so a `VectorDrawing`'s shapes answer for themselves.

## Impact

- Specs: `hydration-contract`.
- Code: eqc's hydration specs and its reading of what the browser runs, the runtime's `hydrate`, and the server's `EqJson`.
- An app meets EQ2021 where a prefetch loads an object of its own whose browser code reads a private field, and where a Server
  Action answers with one. Such a page threw, or drew the wrong thing, before.
- The payload of a `ServerTopic<T>` is not read this way yet: a class of the app's in one still arrives as data.
- Two members that share one list (`_pager = new Pager(_rows)`) hold a list each once the page is hydrated, as before.
