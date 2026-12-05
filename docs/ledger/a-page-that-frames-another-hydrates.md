- **2026-12-05 · A page that frames another hydrates in a test, and the server draws a sized frame as the browser
  does**: `HydrationAssert` failed every page that drew a `WebFrame`, because happy-dom wrote its refusal to load the
  frame's page into the page's own console. The harness now lets it load, and since a child frame may not navigate,
  the frame gets a window at its address with an empty document and nothing is fetched. The same page then showed
  that the server wrote a frame's size as a fixed or filling one only, without the `flex-shrink: 0` and the
  `calc(100vh - …)` the browser writes: the server now writes them too
  ([#2097](https://github.com/eQuantic/equantic-ui/issues/2097), under
  [#898](https://github.com/eQuantic/equantic-ui/issues/898)).
