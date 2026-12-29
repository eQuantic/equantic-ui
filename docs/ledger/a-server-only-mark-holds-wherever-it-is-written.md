- **2026-12-29 · A `[ServerOnly]` mark holds wherever C# takes it, or the build refuses it there**: a Bug under #3142
  ([#3277](https://github.com/eQuantic/equantic-ui/issues/3277)). The mark was honoured on a type and on a type's own member. On
  a local function and on a lambda, which C# takes it on, nothing was said and the body crossed: the code around one runs it in
  the browser, so EQ2019 refuses it at the mark. An interface's marked method was handed to what implements it, and its event's
  accessors, its static methods, its operators and its conversions were not. Writing the forms out found one more: the override
  of a class's marked method was refused where it was called and written into its module all the same. Four parts of the compiler
  and the source generator each asked the mark their own way, and each had been told of other forms; `ServerContract.Keeps` is
  the one answer now. `AServerOnlyMarkWhereverItIsWrittenTests` takes the places from C#'s own syntax and the attribute's own
  usage, so a place C# starts to take fails it until it has an answer (`client-boundary`). The review found the road that list
  did not see: a component's `Build` is a method like the rest to C#, and the parser takes it apart from them, so it crossed whole
  with its mark. It is refused (EQ2019), and a second test overrides every method the framework's bases let a component override.
  The second review found that what an interface asks was read off the base's method an override answers: an heir that takes no
  such interface was kept for its sibling's, and one whose base is another project's was kept nowhere, since that project knows
  none of the app's interfaces. It is read off each type that takes the interface, and a method of another project that answers
  one without saying so is refused where the interface is taken. The third found that refusal told twice of an event's two
  accessors and of a partial type's two halves, and advising a mark on a `Build`, which the build refuses.
