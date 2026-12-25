- **2026-12-25 · A page brings the capabilities it asks for**: a Task under #2297's measurement
  ([#2340](https://github.com/eQuantic/equantic-ui/issues/2340)). The boot registered all 23 things a browser can do, so
  every page downloaded the camera, the passkeys, the uploads and the server's stream of events. eqc writes the browser's
  class into each place that asks, as it already writes the class an app registers for a service of its own
  (`$eq.services.provide('ICamera', () => new $WebCamera(), 'singleton')`), and the page's module imports it from the set.
  The runtime says what a browser can do in one list (`CAPABILITIES`), which the set's manifest carries to eqc. An app's
  own `IClock` is asked for by its full name now: the browser's was registered first under the short one, and the page was
  handed a clock with none of the app's members. The core is DELTA_RAW bytes smaller, DELTA_GZIP gzipped, and a test reads
  the set's metafile and fails on any capability in it (`openspec/specs/app-services`, `openspec/specs/served-runtime`).
