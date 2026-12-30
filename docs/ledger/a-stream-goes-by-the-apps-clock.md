- **2026-12-22 · A stream of server events goes by the app's clock**: a test gave a stream 300 ms to live and then
  subscribed on it, so a busy machine answered 404 with the server right. The lifetime and the heartbeat are counted on
  the app's `TimeProvider` now, as the uploads are, and the tests move it. Reading the other timed tests found one more
  that a busy machine could fail, the stopping app's, which counted heartbeats, and three it could pass without proof: a
  heartbeat already in the stream stood for "nothing arrived". A runtime test of a table scrolled by a held drag had the
  same shape, a fixed wait of 120 ms, and moves its own clock too
  ([#2668](https://github.com/eQuantic/equantic-ui/issues/2668)). A third needed no clock: the test that names each
  deferred lowering's importer read every module of the runtime 14 times over, 0.7 s on an idle Mac and past the
  5 s a test may take on a busy one, and reads each once
  ([#2669](https://github.com/eQuantic/equantic-ui/issues/2669)). A fourth held a hot reload's answer to 5 s while
  another program kept its output open, and reads now that the answer came while the output was still held
  ([#2692](https://github.com/eQuantic/equantic-ui/issues/2692)). Proposed and archived through OpenSpec
  (`openspec/specs/server-events`).
