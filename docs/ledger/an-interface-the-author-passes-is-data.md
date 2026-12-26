- **2026-12-24 · An interface that says it is a value is the author's to pass**: a Bug
  ([#2070](https://github.com/eQuantic/equantic-ui/issues/2070)). A component's constructor takes its services as
  interfaces, and the build read every interface outside `System` as one, `ITextInputFormatter` included: the twin's
  constructor left it out, the site that built the field dropped the argument, and the factory never offered it. A field
  had no mask in the browser and nothing said so. Only the interface can say which it is, so it does, with
  `[NotAService]`: the parser, the construction site, a base's constructor and the factory generator read it from one
  rule, and an app marks an interface of its own the same way. A page is handed one too, by its caller: a component that
  draws it, or the container, and eqc writes how the container builds a page (`$fromServices`) for the router to call.
  A page a component drew had its argument dropped, and one that `MapPage<T>` routes, which carries no attribute, was
  built with nothing: the build follows the type it is given through the app's own methods, types, interfaces and
  overrides. A page written as DOM asks for what its browser code reads, a guard in its constructor included. And
  `PhotonTheme` is a class in the browser, so an app may register it for `IAppTheme`. Thirty-six interfaces of the contract carry the mark, and a test fails on one that no
  host registers and that does not say so. `TextInput` and `FormInput` take `formatter` in their constructors, as
  `TextInput`'s factory did, and EQ2116 names the mark. Proposed and archived through OpenSpec
  (`openspec/specs/component-factories`).
