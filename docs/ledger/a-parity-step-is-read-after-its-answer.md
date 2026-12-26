- **2026-12-22 · The benchmark's parity check reads a page after its server has answered**: it took 250 ms without a change
  for the end of a gesture, and nothing changes while a call is in flight, so the Benchmarks run of v0.3.0-preview.2 read
  a form three seconds before its answer and failed as if the frameworks behaved differently. A step is read now once the
  page waits for no request and for no call of a Blazor Server circuit, one that is never answered fails by name with its
  address, and `parity.json` keeps the browser's console and its failed requests
  ([#2732](https://github.com/eQuantic/equantic-ui/issues/2732)).
