- **2026-12-26 · A page cancels a Server Action, and the server stops it.** An action that took a `CancellationToken`, as
  asynchronous .NET code does, built without a word and answered 500 to every call: the stub sent the token and the server
  refused its type. The server hands the action the request's token, the stub keeps the caller's in the browser, and
  cancelling it ends the request, so a search asked again at each key stops the one before it on both ends
  ([#3013](https://github.com/eQuantic/equantic-ui/issues/3013)). The same line of the stub had dropped every optional
  parameter's default, which a call that left it out sent as null
  ([#3015](https://github.com/eQuantic/equantic-ui/issues/3015)).
