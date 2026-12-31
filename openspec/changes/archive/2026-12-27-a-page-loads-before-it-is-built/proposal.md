# A component loads its data before it is built

## Why

The server built a component that loads data twice with the same instance: once before the data, to find out which components
load something, and once after. What the first build kept in a field stayed for the second. An app keeps its `CodeEditor`
in a field, because that is how it reaches the live controller, so the page arrived with the editor of an empty text, and
the file came with the browser's scripts, on a page of 1,000 lines three seconds after the first paint on a weak 4G (#3117).
Nothing said so.

A build is not needed to find a component that loads. The build of what is around it makes it and hands it over, and that is
enough to name it, to say where it stands and to ask it.

## Prior art

- **Flutter** builds a `FutureBuilder` once without the data and once with it, and says so in its documentation: the first
  frame is the waiting one, for a person who is looking at it. No one looks at a server's first build.
- **Blazor** runs `OnInitializedAsync` before a component's first render only as far as its first `await`. While that
  waits, `ComponentBase.RunInitAndSetParametersAsync` calls `StateHasChanged`, so the component renders with nothing loaded
  and again after, prerendering included: a child it keeps from the first render has the same trap.
- **.NET MAUI** builds a page in its constructor and loads later, into bindings. It serves nothing.

Ours goes further than the three where it can: the frame that finds a component leaves its place empty, and the next one, the
one that is served, builds it for the first time, from its data.

## What Changes

- A component that loads data waits at its position until it was asked, and is built once it has loaded, the page, its layout and
  what they compose alike, on a request, for a navigation and in the component tester. A bridge of an escape-hatch page follows
  the same rule.
- What the layout leaves out is neither asked nor built, so its title, its description and its status say nothing it would have loaded.
- Components load from the outside in, a level a round, and the bound goes from five rounds to ten.
- What a navigation carries is read off the instances of its last round, by the rule a drawing already follows, instead of
  being kept as each component loaded. Past the bound it names what still waited, as a full load does.
- What an `AnimatedBuilder` answers stays while a build hands its position the same node, as it does on Photon and in the browser.
  The server asked the builder again in every round, and it answered a component that had not loaded until the bound.
- **BREAKING** for a host of its own: `ServerDataRounds.Next`, `Loaded` and `ReachedNew`, `BuildOwner.KeepsInstance` and
  `ComponentExpansionScope.PutBack` are gone, since no position is handed a fresh instance while the rounds run. `RunAsync` is
  called as before.

## Impact

- Specs: `element-tree`, "The server draws a write-once page through an owner for the request", and `component-testing`, "A
  page's server data loads before its first frame", modified; `element-tree`, "While the server loads a page's data, only what loads
  keeps its instance", removed.
- Code: `ServerDataRounds`, `MarkupHost`, `ComponentExpansionScope`, `ElementFrame`, `BuildOwner`, `ServerRenderingService`, `ComponentTester`.
- A component that loads costs one build on the server where it cost two. In an escape-hatch page, whose bridges are drawn anew each
  round, one that holds another that loads is still built again with what it loaded. A page that loads nothing is drawn in one
  frame, as before.
