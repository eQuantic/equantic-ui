# Proposal

Closes #2552, a Bug.

## Why

A page that names a type the browser does not have loads nothing: its module writes the name, imports it from nowhere,
and the page the server had drawn stops in the browser. The build refuses such a type when a package brings it (#822,
EQ2004), and it did not when the package is one of the SDK's own. It took every assembly named `eQuantic.UI.*` for one
whose types the runtime has, and the runtime has nothing of the chart adapters, of Lottie, of the tag manager, of images,
of e-mail or of the server. A page that wrote `new LottiePlayer { … }` or `new ApexChart<Sale> { … }` built with no
message, was drawn by the server and was dead in the browser.

The vocabulary had the same hole on a smaller scale. A type only a host or a build uses, such as the reader of a `.svg` or
the policy a shell opens a link by, was on a list of excuses in a test of the runtime, and a page that named one built.

## What Changes

- **The build asks for the type's twin, never for its package's name.** A type has one when its assembly is one the
  runtime carries or when it says so (`[RuntimeProvided]`), which is what a module's imports are written from. Every
  other type of a package is refused where a page's code names it (EQ2004), the SDK's packages included, and the message
  names the package. **BREAKING** for a page that names one: it built, and its page did not work in the browser.
- **The web types the runtime does have say it**: `HtmlElement`, `HtmlStyle`, `HtmlNode`, `RenderContext`, `IComponent` and
  `ClassBuilder`. A node and a render's context are shapes, objects the runtime reads and exports no class of, and say that
  too (`[RuntimeProvided(IsShape = true)]`), so no module writes one as a value.
- **A method only the server calls stays there by its contract.** `IHandleMetadata.ConfigureMetadata`,
  `IRequireAssets.ConfigureAssets` and `IServerPrefetch.PrefetchAsync` are marked `[ServerOnly]`, and what implements one is
  left out of the twin with nothing written on it, the class that writes it naming the contract or a page derived from it. Refusing the server's builders where a page names them would have
  refused every page that states its metadata.
- **A class of the app's over a package's type is refused** where it says so. **BREAKING** as above. Marked `[ServerOnly]`,
  it stays on the server.
- **What arms `CapabilityScope` is the host's** (EQ2010): `Require`, `With` and `Current`. `Resolve` crosses, and a page asks
  `GetService<T>()`. A component composed by its factory is given no argument for its services, so the factory's own call
  of the scope is asked for no translation.
- **`ClassBuilderExtensions.JoinClasses` and `WhenClass` work in a page.** They were written as calls of an object the
  runtime does not have, and threw.
- **The vocabulary's host-only types are refused in a page's code** (EQ2010): `AbsentMotionSensor`, `DeepLinkRelay`,
  `OpenUrlPolicy`, `SystemSettings`, `SvgDocument`, `VectorPath` and `VectorSegment`. A frame's tick is its data, which
  the clock hands a page already.
- **A type test names its type.** `node is FlexNode` was written `node instanceof FlexNode`, a class the runtime does not
  export, though `FlexNode` was marked host-only already: the refusal read a construction and a member, and no test. It
  reads both now, and a type declared inside a host-only one. A test of a value held as the type already asks for null
  alone, and a class the runtime exports is asked of its class, `HtmlStyle` among them, which any value was.
- **A test reads every public class of every contract assembly** and fails on one that a page can name, the runtime does
  not have and the build does not refuse, so a new package or a new host-only type cannot bring the defect back.

## Impact

- `src/eQuantic.UI.Compiler`: the predicate behind the four refusals, the extension's message, the class builder's lowering
- `src/eQuantic.UI.Primitives`, `src/eQuantic.UI.Web`, `src/eQuantic.UI.Server`: attributes, and one property more on
  `[RuntimeProvided]`
- `openspec/specs/transpiler-bcl` and `openspec/specs/client-boundary`
- The wiki's pages of the chart adapters and of Lottie, which show their components in a page: they are drawn by the
  server alone until #2378 and #2379 give them their part in the browser
