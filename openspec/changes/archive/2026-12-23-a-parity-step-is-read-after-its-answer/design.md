# Design

## Context

A step ends when what the gesture started has ended. The harness could see one half of that, the DOM. The other half is
what the page asked its server for, and the three apps ask in two ways: eQuantic.UI and Blazor WebAssembly with a request,
Blazor Server with a message over the WebSocket of its circuit.

## Decisions

### The page's calls are counted, and no step says what it waits for

The issue left both open. A step that names the element it waits for would cover the form and nothing else, and every
gesture of Blazor Server is a call: a slow machine would still fail a sort or a toggle. Counting covers each of them, and
a step added later needs to know nothing of it.

### A circuit's call is the one Blazor itself tells apart

An event of the page invokes a method of the server, `BeginInvokeDotNetFromJS`, under an id, and the server answers that
id, `JS.EndInvokeDotNet`, when the handler has completed, what it awaits included. The harness reads those two names and
the id from the message's bytes. Counting frames instead would not do: the page acknowledges every render, both sides send
keep-alives, and none of them is answered. A render is not the answer either, since a handler that shows a spinner renders
before it has finished.

A change of route has no id. The server renders the page it leads to, so the next render is its answer. A page that goes
on loading after its first render is not waited for beyond the stillness, and none of BenchBoard's does.

The names are Blazor's own protocol and a new version may change them. A socket on which the harness read no call at all
fails its segment and says so, since every segment begins with a click. Without that, the check would go back to depending
on the machine's speed, silently. It is a failure like the others and not an exception that ends the run: the frameworks
after it are driven, and `parity.json` is written.

### An answer has twenty seconds

eQuantic.UI's client gives a Server Action up after 30 seconds. A limit past that would let the client end the call
first, and what is left is a page that only looks different, which is the report this change removes.

A call can also hold a step back before anything is read: a script the page never gets, whose first click then never
works, or a control that comes with an answer. The browser's own message says that time ran out and nothing else, so the
failure adds the call the page has waited for the longest, and since when.

### A failure stops its segment

The steps after the one that failed start from a state the page never reached. They are not driven, and the comparison
leaves them out instead of reporting that one framework ran fewer steps. The next segment opens a page of its own and is
driven.

## Risks

- A page that keeps a request open without an end would be waited for until the limit. A stream of events is known by its
  type and left out, and no BenchBoard page has another.
- Reading every message of a circuit costs the harness time on the machine that measures. Only the parity check asks for
  it, and it measures nothing.
