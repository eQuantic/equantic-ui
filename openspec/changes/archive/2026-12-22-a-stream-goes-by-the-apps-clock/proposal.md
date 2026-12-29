## Why

Closes #2668, a sub-issue of #2498.

A test gave a stream of server events 300 milliseconds to live, opened it and then subscribed to a topic on it. On a busy
machine the lifetime ran out between the two, and the server's right answer, a 404, failed the test. The stream counted
its lifetime and its heartbeat on the machine's clock, so no test could say when they pass.

## What Changes

- A stream of server events goes by the app's `TimeProvider`, .NET's own abstraction of the clock, as the uploads do. An
  app that registers none keeps the system's clock, so nothing it does changes.
- An app's own test can register a clock it moves, and end a stream or bring a heartbeat when it says so.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `server-events`: whose clock a stream goes by.

## Impact

- **`eQuantic.UI.Server`**: the stream's endpoint. No public member moves.
- **The server's tests**: the lifetime, the heartbeat and the stopping app are tested on a clock the test moves, and the
  three tests that took a heartbeat as proof that nothing arrived now wait for an event that does.
