- **2026-11-28 · A Server Action validates its arguments' DataAnnotations before it runs, and a form shows the
  verdict on its fields**: an action's arguments reached the method unchecked, so an app validated by hand or not at
  all, and a form heard no server verdict without code of the developer's
  ([#1984](https://github.com/eQuantic/equantic-ui/issues/1984)). The endpoint now validates every deserialized
  argument with .NET's DataAnnotations: a parameter's own attributes, every attribute and `IValidatableObject` of a
  model, and, recursively, each property holding a model and each element of a collection, with a cycle ending the
  walk and a depth of 32 bounding it. A graph that carries no rule is never read, so an action whose arguments have
  no DataAnnotations runs as it did. A refusal is `400` `application/problem+json`, .NET's `HttpValidationProblemDetails` keyed by path
  (`Address.PostalCode`, `Items[0].Name`), in the page's culture, and the action never runs. The browser throws
  `ServerValidationException`, and `FormController.SubmitAsync` puts each message on the field its path names; an
  error naming no field now goes into `SubmitError`, in `ApplyServerErrors` called by hand too, where it was dropped.
  The walk is the SDK's own over `Validator`, because `Microsoft.Extensions.Validation`'s host API is experimental in
  .NET 10 (ASP0029) and finds a type only from a minimal-API endpoint or a `[ValidatableType]`; the keys are its keys,
  so the swap later changes no page. There is no opt-out: an action that must accept an invalid model takes a type
  without the attributes. The dashboard's `FormScreen` shows it, with a rule only the server can answer. Proposed and
  archived through OpenSpec (`openspec/specs/server-action-validation`).
