- **2026-12-14 · A second AddUI leaves the authorization result handler resolvable**: a Bug under #2069
  ([#2383](https://github.com/eQuantic/equantic-ui/issues/2383)). An app that called `AddUI` twice could not resolve
  `IAuthorizationMiddlewareResultHandler`: the resolution never returned, with or without a handler of the app's. The
  second call took the handler that answers a refused client navigation for the app's, moved it under the key it
  resolves the app's by, and it resolved itself. `Decorate` now registers that handler through two static factories and
  leaves it in place when the last handler registered holds one of them. `AddUITwiceResultHandlerTests` resolves the
  handler on a thread of its own within ten seconds, with no handler of the app's and with one before, between and after
  the calls: on main the two wrapped cases time out. Found by the architecture review's probe (#2354). `AddUI` safe to
  call twice everywhere is #2366.
