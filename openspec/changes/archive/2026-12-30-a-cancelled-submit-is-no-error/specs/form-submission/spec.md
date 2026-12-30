# form-submission Specification

## Purpose

What a form's submit answers and leaves on the form, by how it ends.

## ADDED Requirements

### Requirement: A cancelled submit is no failure of the form

`FormController.SubmitAsync` SHALL answer false and leave `SubmitError` null when the submission ends with an `OperationCanceledException`, or
an exception that derives from it, on the server, in the browser and in a native window. `Submitting` SHALL go back to false and `Changed`
SHALL be raised, as at any other end. A cancellation that holds a `TimeoutException`, which is how .NET says a wait ran out, SHALL be a
failure like any other: its message goes to `SubmitError`.

#### Scenario: The person cancels

- **WHEN** a page submits with `form.SubmitAsync(() => Save(model, stop.Token))` and its Cancel button calls `stop.Cancel()` before the answer
- **THEN** `SubmitAsync` answers false, `SubmitError` is null and `Submitting` is false

#### Scenario: A request that gave up

- **WHEN** the submission awaits an `HttpClient` whose `Timeout` runs out
- **THEN** `SubmitAsync` answers false and `SubmitError` holds the message that says how long it waited

#### Scenario: A Server Action that is not answered in time

- **WHEN** the submission calls a Server Action in the browser and its wait runs out
- **THEN** `SubmitError` says the action timed out
