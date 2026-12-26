- **2026-12-24 · A package of the SDK's own is asked for its twin**: a Bug under #2736
  ([#2552](https://github.com/eQuantic/equantic-ui/issues/2552)). The build took every assembly named `eQuantic.UI.*` for
  one whose types the browser's runtime has. It has nothing of the chart adapters, of Lottie, of the tag manager, of
  images, of e-mail or of the server, so a page that wrote `new LottiePlayer { … }` built with no message, was drawn by
  the server and stopped in the browser at a class nothing defines. The question is the type's now: its assembly is one
  the runtime carries, or it says the runtime provides it (`[RuntimeProvided]`), which `HtmlElement`, `HtmlStyle`,
  `HtmlNode`, `RenderContext` and `ClassBuilder` had never said. Any other is refused where a page names it (EQ2004).
  Seven types of the vocabulary that only a host uses, `OpenUrlPolicy` and `SvgDocument` among them, were excused in a
  test of the runtime where a page that named one built, and are `[ServerOnly]` now (EQ2010). A type test names its type
  too: `node is FlexNode` wrote `instanceof` of a class the runtime does not export. `ClassBuilderExtensions.JoinClasses`
  and `WhenClass`, which no page could call, are the runtime's functions, and `string css = builder` is the text of its
  classes, where it was the builder. A method only the server calls, a page's `ConfigureMetadata` among them, stays on the
  server by its contract: the interface's method is `[ServerOnly]`, and what implements it needs no mark, a base's that every page
  overrides included. A test of a value held as
  the type already asks for null alone, and `o is HtmlStyle` is asked of the class, where any value was one. A test compiles a page that names each public
  class of each contract assembly and compares the answer with what the bundler exported, so the next package cannot
  bring the defect back. Proposed and archived through OpenSpec (`openspec/specs/transpiler-bcl`,
  `openspec/specs/client-boundary`).
