- **2026-12-24 · A test draws what the server loaded, after a tap too**: a Bug under #2498
  ([#2726](https://github.com/eQuantic/equantic-ui/issues/2726)). `ComponentTester.PumpPageAsync` loaded a page and drew
  it, and the first frame after a tap drew its stateless loaders with their defaults, since the page builds a fresh
  instance and nothing gave it what the old one held. The browser has given it since #2677, so a test described a screen
  nobody sees. A live host now keeps what its page loaded and follows the browser's rule: the element keeps its
  component's data, a component handed what another one was loaded with takes that one's, and what the page hands wins
  (`openspec/specs/component-testing`).
