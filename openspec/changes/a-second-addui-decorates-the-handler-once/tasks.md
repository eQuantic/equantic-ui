# Tasks

## 1. The fix

- [x] 1.1 `Decorate` registers the front handler through two static factories and returns when the last handler
      registered holds one of them

## 2. Held by tests

- [x] 2.1 `AddUI` twice with no handler of the app's, with one registered before, between the two calls and after:
      the handler resolves within ten seconds on a thread of its own, and a refused navigation is the SDK's 401 (the
      app's 418 when it registered after). Verify: the two wrapped cases time out on main and pass with the fix
- [x] 2.2 With no handler of the app's in between, two calls leave the handler's registrations as one call does.
      Verify: main has one keyed registration too many
- [x] 2.3 `PageAuthorizationTests` still pass

## 3. Documentation

- [x] 3.1 One ledger entry under `docs/ledger/` citing #2383
