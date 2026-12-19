- **2026-12-19 · A class that crosses as functions builds where two of its names differ only in case, and is no type a
  page compares with**: a static class that holds no state crosses as one module per member, named `Owner$member`
  camel-cased beside its nested types' `Owner$Nested`. A nested type `Net` beside a method `net`, which C# accepts, wrote
  `Prices$Net` and `Prices$net`, which the app's build refuses as one file on the disks of macOS and Windows (EQ1005), so
  the class failed the build. Such a class now stays one class and builds, and the rule reads every member it declares,
  the private ones too, where a library writes it and where an app reads it from the package alike. And
  `x.GetType() == typeof(Prices)` named a class no module writes, so the bundle failed on its import: the comparison is
  refused with EQ2004, naming the class, since no value is of a static class. `AClassThatCrossesAsFunctionsEdgesTests`
  holds all three. [#2243](https://github.com/eQuantic/equantic-ui/issues/2243)
