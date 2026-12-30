- **2026-12-30 · A cancelled submit is no error** ([#3025](https://github.com/eQuantic/equantic-ui/issues/3025)): a form whose submit the
  person cancelled showed .NET's own sentence under its fields, "The operation was canceled.", in English in every page.
  `FormController.SubmitAsync` answers false and says nothing for a cancellation. Whether the exception's token was cancelled does not tell a
  request that gave up, since `HttpClient` cancels a token of its own when its `Timeout` runs out: the `TimeoutException` inside does, and
  that one is still the form's error.
