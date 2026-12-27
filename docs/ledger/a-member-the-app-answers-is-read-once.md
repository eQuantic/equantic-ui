- **2026-12-26 · A member the app answers is read once**: a Bug under #2901
  ([#3058](https://github.com/eQuantic/equantic-ui/issues/3058)). A class of the app's can answer for a member .NET declares, an
  exception's `Message` it overrides or the `Count` of a collection it implements, and read through .NET's own type the app's
  getter ran more often in the browser than in .NET: twice for `e is { Message: "a" or "b" }`, four times for
  `xs is { Count: 1 or 3 }`. #1150 had left it so, because holding every such member would have put an arrow and an array
  around each `{ Count: > 0 }`. What cost that was holding at the first mention, before anyone knew of a second. A pattern now
  writes a name for each member, and the operation settles its names once it is written, as Dart's front end does: read in
  place where it is mentioned once, held where it is mentioned more. So the question of whose the member is went away, and the
  app's own getters mentioned once are written in place too. Looking for a class that overrides it was refused: a library, and
  the SDK's components, are compiled before the app that hands them one. The runtime asked a count for its type and again for
  its value, at every `xs.Count` through an interface and every set, queue, stack and dictionary a collection sized, and reads
  it once, and none of a sequence .NET only walks (`openspec/specs/transpiler-expressions`, `openspec/specs/runtime-collections`).
