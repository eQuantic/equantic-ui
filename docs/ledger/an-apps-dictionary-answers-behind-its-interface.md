- **2026-12-29 · An app's own dictionary answers behind its interface**: a Bug under #3142
  ([#3288](https://github.com/eQuantic/equantic-ui/issues/3288)). A class of the app's that implements `IReadOnlyDictionary` or
  `IDictionary` threw in the browser, or answered `undefined`, at every member but its loop, because each call through the interface was written as a call of
  the runtime's own dictionary. The interface asks what it holds now (`runtime-dictionaries`), and .NET's extensions over it ask an
  app's class as they do in .NET. A class that implements `IDictionary` whole builds, where its two `Add` and its two `Remove` were
  one name (EQ1007, `transpiler-interfaces`).
