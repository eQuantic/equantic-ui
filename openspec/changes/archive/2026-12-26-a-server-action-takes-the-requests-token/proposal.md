# Proposal

Closes #3013 and #3015.

## Why

- **An action that takes a `CancellationToken` could not be called from a page.** The stub sent the token as one more
  argument, the server refused its type before the action ran, and the page met a general error. The build said nothing.
  It is how asynchronous .NET code is usually written.
- **An optional parameter lost its default.** The stub was written without it, so `Find("tea")` over `int page = 1`
  posted `null` for the page and was refused, and over `string? sort = "name"` it posted `null` and nothing said so.

## What Changes

- The server hands an action the request's token, `HttpContext.RequestAborted`, and never reads one from the request.
- The stub leaves the token out of the arguments. Cancelling the one the caller passes ends the request, which cancels
  the server's, and the page's `await` throws an `OperationCanceledException` that carries it.
- An action that stops because its request is gone is no failure: it is logged as a detail, and nobody is answered.
- A request that runs out of the time an app gives it is still its middleware's to answer: `UseRequestTimeouts` with a 504.
- `ServerActionDescriptor.ParameterTypes` goes: the method it describes says them, with the defaults and the token.
- The stub keeps each parameter's default, and the server gives it to a request that lacks the argument. A request that
  lacks one with no default is refused, the action not run.

## Impact

- `eQuantic.UI.Compiler`: the stub, in `TypeScriptEmitter`.
- `eQuantic.UI.Server`: `ServerActionsEndpoint`.
- The runtime: `core/server-actions.ts`.
- `openspec/specs/server-actions`. No public API moves.
