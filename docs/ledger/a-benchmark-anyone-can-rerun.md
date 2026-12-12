- **2026-12-11 · A benchmark anyone can rerun puts eQuantic.UI beside Blazor's two interactive modes**: a Feature under #2194
  ([#2241](https://github.com/eQuantic/equantic-ui/issues/2241)). `benchmarks/` holds BenchBoard three times with the same routes,
  data and element ids (eQuantic.UI built from the tree, a Blazor Web App on Interactive Server and one on Interactive
  WebAssembly, both from the template of the pinned SDK with prerendering on), one YARP proxy in front of them over TLS and
  HTTP/2 with no compression of its own, and a C# harness on Playwright and the Chrome DevTools Protocol. The harness checks
  that the three leave the same DOM at every step before it measures and fails the run when they do not, counts the total
  page on the wire with each response's `Content-Encoding`, times the first working click, FCP and LCP, the click latencies,
  the browser's heap and the server's memory per session, shuffles the framework order every round, and keeps every round's
  raw JSON, failures included. `REPORT.md` and the README's benchmark section are written by its report writer and hold the
  placeholder `‹pending›` until the first published run, which comes after #2196 and is measured with #2240; a test fails if
  the committed files are not the writer's output. A change that touches only `benchmarks/` no longer pays for the build,
  the conformance suite, the Mac jobs or the samples. Proposed and archived through OpenSpec (`openspec/specs/benchmarks`).
