- **2026-12-24 · The benchmark's apps ask for nothing they lack**: every page of its Blazor WebAssembly app linked the
  bundle of scoped styles of .NET's template, which this app has no styles for, and was answered 404
  ([#2759](https://github.com/eQuantic/equantic-ui/issues/2759)). The link is gone, and the parity check now fails a run
  in which a request of an app's page is refused, where it wrote an error's status down and went on, and said nothing of a
  WebSocket that never opened.
