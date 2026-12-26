# Design

## Prior art

Read on 2026-12-26.

- **Flutter** has no call of this kind. Its HTTP package takes a trigger on the request, `AbortableRequest.abortTrigger`,
  a future whose completion aborts it, and the caller's `await` throws `RequestAbortedException`
  (<https://pub.dev/documentation/http/latest/http/AbortableRequest-class.html>). The server learns of it by the
  connection alone.
- **ASP.NET Core** binds a `CancellationToken` parameter to `HttpContext.RequestAborted`, among the special types no
  attribute names
  (<https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/parameter-binding>). **SignalR** goes one step
  further, since both ends are its own: a hub method's token is a synthetic argument, taken out of the parameters a
  client sends (`HubMethodDescriptor`, "CancellationTokens are synthetic arguments provided by the server").
  Its exception handler takes an `OperationCanceledException` or an `IOException` of a request that was aborted for no
  failure, and gives the response 499 (`ExceptionHandlerMiddlewareImpl`).
- **Blazor.** The token handed to `IJSRuntime.InvokeAsync` only ends the wait: the other side is not told
  (<https://github.com/dotnet/aspnetcore/issues/70326>).

What we do the same: the server's rule is SignalR's, the exception's is ASP.NET Core's. What we do better: one token in
the page's C# stops both ends, with nothing declared for it.

## Decisions

**The token takes no place among the arguments.** Sent as `null`, it would keep each argument at its parameter's index,
and the server would read one value it must ignore. Left out, the arguments are the ones the server takes, and a client
written by hand sends what the action's signature says it needs. Both sides skip the same parameters by one rule: a
`CancellationToken`, or a nullable one.

**More than one token.** ASP.NET Core hands every one of them the request's. The stub hands the runtime a list, and any
of them ends the call.

**What the page's `await` throws is the token's own.** `ThrowIfCancellationRequested` writes .NET's exception, with the
token on it, so the bridge writes no second one. A token cancelled before the call throws it at once and asks nothing.

**The wait that runs out says so.** `TimeoutSeconds` (#1881) and a token end the same request. Whichever came first is
what the page is told, so the timeout is remembered when it fires and not read from the request's state. A wait that
runs out ends the request as well, so it cancels the action's token.

**A default is the stub's to write.** The browser's module is the caller, and C# writes an omitted argument in the
caller. It goes through the writer that every other method's parameters take.

**A request that is gone is no failure, and its cancellation leaves the endpoint.** A failure was logged and an answer
written to a closed connection. Only the pair ASP.NET Core names is taken, and only when the request was aborted: an action
that gives up on its own, with its caller waiting, still failed. The exception is thrown on, as any endpoint's is: Kestrel,
IIS, HTTP.sys and the exception handler take it for no failure when the caller closed the connection. The same token ends
when the app's own time for a request is up, by `UseRequestTimeouts` or a middleware the app wrote, and nothing on the
request says which of the two happened. An endpoint that held the exception answered a page still waiting as one that had
left, where the middleware that cancelled it tells the two apart. It reads a cancellation alone, so a read or a write that
failed for the same reason reaches it as one.

**One place for a request that is gone.** A call is cancelled wherever it is by then, and an app's authorization that asks a
database with the request's token stops there: read around the action alone, each key of a search logged an authorization
that failed. So the rule stands around the whole answer.

**An argument the request lacks is the parameter's default, or the request is refused.** The server counted the arguments
by letting the call by reflection fail, and with the token's place filled the count no longer tells: `Delete(int id)`
would have run on 0. A client written by hand leaves one out as a C# caller does, so it takes the default the signature
states, and an action with none is not run.
