- **2026-12-29 · A project's `Nullable` reaches the compiler** (#3321). eqc compiled every project with nullable annotations on,
  so a `string` of a project that sets no `<Nullable>`, which C# reads as one that may be null, counted as one that never is, and
  a null one showed `null` in the browser where .NET shows nothing. The SDK hands each project's setting beside its
  `DefineConstants`, the app's and each referenced project's. Beside such a project C#'s flow analysis is no proof in a page with
  annotations on either, as the row built through the SDK found: a null nobody was warned of reads there as a text, through a
  member, an inferred type, a pattern or the page's own record. So in a build with one, a text is believed only where nothing can
  have left it null. The first rule followed the ways one arrives, and its review found six it did not. The
  marker of a source library holds it too: one packed before stops the build. The cases of a solution run on both sides through
  one helper, `CasesOfASolution`, and the hydration site references a class library whose project says nothing of nullable types.
