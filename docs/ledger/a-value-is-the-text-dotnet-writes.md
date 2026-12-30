- **2026-12-30 · A value is the text .NET writes for it** ([#2883](https://github.com/eQuantic/equantic-ui/issues/2883),
  [#2894](https://github.com/eQuantic/equantic-ui/issues/2894), [#2987](https://github.com/eQuantic/equantic-ui/issues/2987),
  [#2992](https://github.com/eQuantic/equantic-ui/issues/2992), [#3176](https://github.com/eQuantic/equantic-ui/issues/3176)): a tuple held
  as an `object` wrote `1,ba`, a list its items and a color `[object Object]`, because the browser asked the value for a text only its type
  knows. The value is told that text where C# forgets the type, in a map beside it, so its equality, its JSON and its copies never see it.
  Told of every collection held as an interface, it changed 119 modules of the runtime to say a name nothing there writes: it is told
  where a record or a tuple keeps one, whose text prints it, and anywhere else a collection writes one text of its own, never its items. A
  null writes nothing wherever it comes from, and a record that declares `PrintMembers` keeps the key it left out of its text.
