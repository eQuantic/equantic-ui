# Proposal

Closes #1947, a task of the feature #1042 (a texture tiles behind a surface), in milestone 1.0.0. It blocks #2528
(a box's fill is a brush from a closed set), whose image and pattern layers, and #2536's shader brushes after it,
inherit the rule this change sets without a line of their own.

## Why

The web writes every style declaration as one atomic class, named `eq-` and a 32-bit FNV-1a hash of the declaration,
on both producers: the server's `StyleSink` and the runtime's twin in `style-atomizer.ts`. Neither checks that the
name it is about to reuse was minted for the same declaration. When two declarations share a hash they share a
class, and the second element is drawn by the first one's rule.

Since #1937 a declaration can carry a source the app took from its data, an avatar's URL. Measured (design.md, M3):
two image sources of one host meet a shared name after about 350,000 declarations, and a source chosen to take the
name of a given declaration is found in seconds on a laptop. Such a source either shows what a page hid or hides an
element, on the server and in the browser alike. A raster source is the sharpest case and not the only one: a width or a
colour computed from data reaches the same name space, an SVG gradient's id is named the same way, and a page's
odds of an accidental collision grow with the square of what it declares.

## What Changes

- **A hash proposes a name; the declaration owns it.** Both producers keep, for every name they mint, the key it was
  minted for (the declaration after its state family). Before a name is reused it is compared with the key in
  hand, character for character. A name owned by another key is never reused: the key takes the next name of a
  fixed probe sequence, the hash of the key and a probe number, until it finds one that is free or its own. The
  first key to reach a name keeps it, so every page that collides nowhere (every page measured) keeps every class
  it has today, byte for byte.
- **The browser adopts the server's owners, not only its names.** The runtime adopted the served sheet as a set of
  class names; it now reads each served rule whole, so a name the server gave one declaration is never taken by
  another in the browser, and the browser reaches the server's probed name for the same key: hydration agrees
  whatever order either side met the keys in.
- **One writer of a rule's text on each side.** The runtime writes a rule's text in four places today; the ownership
  check compares that text with the served one, so it is written once (`atomicRuleText`), the C# `StyleSink.Css`'s
  twin, pinned by the existing cross-pin fixture.
- **The paint servers follow the same rule.** A gradient's id (`eq-g-…`) is content-addressed the same way and its
  definition is shared by the document: `GradientSink` and the runtime's container check ownership as the sink does.
- **A name minted outside a registry fails a test.** A guard reads the web realizer's and the runtime's sources
  and refuses a call to the hash that names a shared thing outside its registry, so #2528's and #2536's brushes
  inherit the rule or meet the guard.
- **A name read from outside the registry asks the registry.** `focusables.ts` built its scroller selectors by
  hashing four declarations itself, bypassing both the `eq-_` escape and any probe: it asks the registry for each
  declaration's class instead.
- **A break in the web realizer's surface, none an app meets.** `eQuantic.UI.Web`'s `PublicAPI.Unshipped.txt`
  moves: `GradientSink.Add(string id, VectorPaint paint) -> void` goes, replaced by
  `GradientSink.Add(VectorPaint paint) -> string`, which answers the id the sink owns for the run; and
  `static WebRealizer.GradientId(VectorGradient run) -> string` goes from the public surface, since a hash alone no
  longer is the id (it stays internal, as the key's first proposal). Nothing an app writes calls either: the
  realizer, the server's channel and the web tests do. Migration line: none for an app; code that called
  `WebRealizer.GradientId` asks the render's `GradientSink` for the id instead. `StyleSink`'s public members keep
  their shapes. `developer-surface.baseline.txt` does not move.

## Capabilities

### New Capabilities

- `atomic-styles`: how the web names the shared rules a page's styles are drawn by, on both producers, and why two
  different declarations never share one.

### Modified Capabilities

None.

## Impact

- **The web realizer** (`src/eQuantic.UI.Web`): `StyleSink` (the ownership check and the probe), `StyleAtomizer`
  (the probe name), `GradientSink` and `WebRealizer`'s paint and gradient code; its `PublicAPI.Unshipped.txt` (above).
- **The server** (`src/eQuantic.UI.Server`): only where `UIExtensions` reaches `GradientSink`.
- **The runtime** (`src/eQuantic.UI.Runtime`): `style-atomizer.ts` (adoption of the served rules, the ownership check,
  `atomicRuleText`), `tile-artwork.ts`'s gradient container, `dom/focusables.ts`.
- **The served runtime's budget**: this branch records a delta under
  `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`, estimated at about 265 bytes gzip of 180,487 (design.md,
  M6) and measured by task 6.1.
- **A new guard** in the web tests: a shared name minted outside its registry fails, against a baseline that only
  shrinks.
- **Not reached**: eqc, Photon (it names no shared rule), the SDKs, the templates.
- **Not in this change, and why**: the ids a description, a tooltip, a panel or a table's cells are named by are
  content-addressed too, but each names an element of the page rather than a shared definition, and a collision
  there crosses an accessible relation, not a rule. design.md, "Open questions", proposes them as a follow-up.

## Principles

- **9, the structural fix and the instrument that fails**: the name's owner is checked where the name is made, by
  exact comparison, instead of widening the hash, which lowers the odds of an accident and does nothing against a
  source written to collide (design.md, Alternatives B, and M6 for what it would cost the markup). The tests fail without the fix and with the most plausible wrong one.
- **4, written once and realized per target**: the rule holds on both producers of the web, through twins pinned by
  one fixture; Photon draws a style directly and names nothing.
- **2, think as an SDK**: the avatar is one test of the design, not its shape; every declaration and every paint
  server is covered, so the brush kinds of #2528 and #2536 inherit it.
- **13, in preview, break freely**: the two gradient members whose shape says a hash is the id go, with no forwarder.
- Bends none.
