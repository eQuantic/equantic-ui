# A cancelled submit is no error

## Why

`FormController.SubmitAsync` turns whatever its submit throws into `SubmitError`, and a cancellation is thrown too. A form whose submit
the person cancels, or the page cancels because they moved on, shows .NET's own sentence under its fields, in English whatever the page's
language: "The operation was canceled." Nobody has anything to correct or to try again. A page cancels a Server Action by a token since
#3031, so the case is ordinary now (#3025).

## What Changes

- A submit that ends with an `OperationCanceledException` answers false and leaves `SubmitError` null. `Submitting` goes back to false and
  `Changed` is raised, as at any other end.
- One that gave up waiting still says so: .NET's `HttpClient` throws a `TaskCanceledException` when its `Timeout` runs out, and tells it
  from a cancellation by the `TimeoutException` inside. A Server Action whose wait runs out in the browser throws no cancellation, and is
  a failure as before.

## Capabilities

### New Capabilities

- `form-submission`: what a form's submit answers and leaves on the form, by how it ends.

### Modified Capabilities

None.

## Impact

`FormController` in `eQuantic.UI.Primitives` and its twin. No public surface moves. A page that read `SubmitError` to learn of a
cancellation reads its own token instead.
