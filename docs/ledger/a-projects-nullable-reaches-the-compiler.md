- **2026-12-29 · A project's `Nullable` reaches the compiler** (#3321). eqc compiled every project with nullable annotations on,
  so a `string` of a project that sets no `<Nullable>`, which C# reads as one that may be null, counted as one that never is, and
  a null one showed `null` in the browser where .NET shows nothing. The SDK hands each project's setting beside its
  `DefineConstants`, the app's and each referenced project's. What such a project answers counts as one that may be null in a page
  with annotations on too, where C#'s flow analysis takes it for one that is not: the row built through the SDK found it. The
  marker of a source library holds it too: one packed before stops the build. The cases of a solution run on both sides through
  one helper, `CasesOfASolution`, and the hydration site references a class library whose project says nothing of nullable types.
