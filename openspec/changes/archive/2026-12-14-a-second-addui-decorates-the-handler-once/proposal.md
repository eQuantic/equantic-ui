# Proposal

Closes #2383, a Bug under #2069.

## Why

An app that calls `AddUI` twice could not resolve `IAuthorizationMiddlewareResultHandler`: the resolution never returned.
`AddUI` puts the handler that answers a refused client navigation in front of the app's, and moves the app's under a key
the front handler resolves it by. The second call took the front handler for the app's, moved it under that same key,
and put a new front handler before it, so the handler under the key resolved itself. It happened whether or not the app
registered a handler of its own. The architecture review's probe found it (#2354, finding AR-1, `scripts/registration-probe.cs`).

## What Changes

- **A second `AddUI` leaves the front handler where it is.** `NavigationAuthorizationResultHandler.Decorate` registers
  the front handler through a factory only its own `Front` holds, and when the last handler registered holds one, it
  returns without wrapping anything.
- **Each decoration has a key of its own.** The handler a decoration wraps moves under a new key, which that
  decoration's front resolves. A decorator the app puts over the SDK's handler between the calls, built from the
  factory it found, is wrapped by the second call, and the SDK's handler under it still resolves the inner handler of
  its own decoration. With one key for every decoration it resolved the app's decorator, which built it again
  (round 1 of the review of #2387).
- A handler the app registers between two `AddUI` calls is wrapped by the second, as one registered before a single
  call is; one registered after the last call replaces the SDK's, as before.
- `AddUI` being safe to call twice everywhere, with `TryAdd` for every registration, is #2366, a contract Task that
  builds on this.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `page-routes`: a refused client navigation is answered the same after a second `AddUI`.

## Impact

- `src/eQuantic.UI.Server/Authorization/NavigationAuthorizationResultHandler.cs`.
- Tests: `AddUITwiceResultHandlerTests` (new).
- No public surface moves.
