# Design

## Prior art

**Flutter** has no submit in its `Form`: `FormState.validate()` and `save()` are synchronous, and what follows is the app's `Future`, which
has no cancellation in Dart. A `CancelableOperation` of `package:async` that is cancelled completes nothing, so nothing after it runs
unless the app asks for it with `valueOrCancellation`. A cancelled operation is an absence there, never an error.

**Blazor** awaits what a handler returns in `ComponentBase` and swallows the exception of a task that is cancelled: "Ignore exceptions from
task cancellations, but don't bother issuing a state change" (`CallStateHasChangedOnAsyncCompletion`). An `EditForm`'s `OnValidSubmit` goes
through it, so a cancelled submit shows nothing. The rule reads `task.IsCanceled`, which is true of `HttpClient`'s own timeout as well: a
request that gave up is as silent as one the person stopped.

**.NET MAUI** has no form. Its commands are the Community Toolkit's `AsyncRelayCommand`, which hands the method a token of its own and
exposes `Cancel` and `IsCancellationRequested`. The command knows who cancelled because it holds the source.

**.NET** tells the two apart in the exception. `HttpClient.HandleFailure` throws a `TaskCanceledException` for both, and puts a
`TimeoutException` inside the one whose `Timeout` ran out, which is what .NET 5 added it for: `catch (TaskCanceledException ex) when
(ex.InnerException is TimeoutException)` reads it.

## Decision

`SubmitAsync` catches an `OperationCanceledException` whose inner exception is not a `TimeoutException` and answers false. Everything else
goes on to `SubmitError`, `HttpClient`'s timeout included, whose message says how long it waited.

## Alternatives

- **The token handed to `SubmitAsync`**, and a cancellation is one where that token was cancelled. It is exact, and it asks every page for
  the same token twice, once for the call and once for the form. A page that forgets the second shows the sentence again, which is the
  defect, and it is the page of the issue: `form.SubmitAsync(() => Save(model, stop.Token))`.
- **Whether the exception's own token was cancelled.** `HttpClient`'s timeout carries the token of a source of its own, which is cancelled:
  measured, the rule takes every timeout for a cancellation.
- **Every cancellation, as Blazor.** A request that gave up would leave the form as it was with nothing said, and the person waiting.

## What it does not tell apart

A page that bounds its own wait with `new CancellationTokenSource(TimeSpan)` cancels, and .NET's exception says no more than that. The form
says nothing, and the page, which holds the source, does. A Server Action's wait is bounded by `[ServerAction(TimeoutSeconds = …)]`, which is
no cancellation.
