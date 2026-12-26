# Design

## Prior art

**Flutter.** The question is about none of Flutter's three trees: it is about what the web realizer writes for the
render tree's paint, the layer Flutter's web engine owns. Flutter's retired HTML renderer wrote each element's style
inline and shared no rule between elements, so two elements could never cross; CanvasKit and skwasm paint into a
canvas and write no CSS at all (from Flutter's engine documentation, not re-read in source for this change). The cost
of that answer is the one eQuantic's atomic sheet exists to avoid: a hundred cards carry a hundred copies of the same
declarations. Flutter's general rule for content-addressed caches is the one this design keeps: a cache keyed by a hash
compares the key itself on a hit (`ImageCache` keys by the provider's `==` and `hashCode`, Dart's `Map` compares keys
with `==` after the hash). A hash narrows the search and the key
decides. `docs/FLUTTER-PARITY.md` has no row for a shared stylesheet, since Flutter has none.

**Blazor.** CSS isolation names a component's scope `b-` and ten characters, computed at build time from the
project and the file's path (the `ComputeCssScope` task; recalled, not re-read for this change). The names are a
function of a closed set the build sees whole, the app's own `.razor.css` files, and nothing at run time reaches
them, so a collision is a build-time event on a set of a few hundred files. eQuantic's names are minted at run time,
on both producers, from values an app computes, which is why the same answer is not enough here.

**.NET MAUI.** Its CSS is parsed into native property setters per element; it writes no shared rule and names
nothing.

**Elsewhere on the web.** The CSS-in-JS libraries that name a class by a hash of its rule (Emotion's `css-<hash>`,
StyleX's atomic classes) compare nothing either, and live with the odds; Git names an object by its SHA and still
detects a collision when it writes one. What this design takes: a hash that proposes, and an exact comparison where
the name is made, as every hash table does. What it does better than the CSS-in-JS answer: a source an app took from
its data cannot claim another declaration's rule, whatever it was written to hash to.

## Context: what was measured

Every number here was measured in the worktree of this change, cut from `main` at `e4d1ea181`, on an arm64 Mac.

**M1. How a class is named today, on both producers.** The KEY is the declaration as the sink writes it
(`prop:value`, a vendor pair joined as `-webkit-backdrop-filter:v;backdrop-filter:v`), prefixed by its family for a
state (`:hover|…`, `hover|…`, `focus|…`, `pressed|…`, `header-scrolled|…`, `header-collapsed|…`) and by `scrolled|`
for a pinned header's own rule. The name is `eq-` and FNV-1a 32 over the key's UTF-16 code units, in base 36, written
`eq-_…` when the hash starts as an adaptive gate's name does (#2133). C#: `StyleAtomizer.AtomicClass` and `Hash`,
`StyleSink.ClassFor` and `ClassForScrolled`. TypeScript: `atomicClass`, `hashDeclaration`, `atomizeEntries`,
`atomizePseudo`, `atomizeScrolled`. The adaptive gates are named by their threshold, not hashed. The same hash also
names, without any registry: an SVG gradient's id (`eq-g-`, `WebRealizer.GradientId` and `tile-artwork.ts`'s
`gradientId`), a description's, a tooltip's, a panel's and a listbox's id (`eq-desc-`, `eq-tip-`, `eq-panel-`,
`eq-options-`), a table's cell id scope (`LoweringPath.Scope`, `walk.ts`), and `focusables.ts`'s scroller selectors,
which hash four declarations themselves and skip the `eq-_` escape.

**M2. The two producers agree byte for byte.** `style-atomizer.fixture.json` cross-pins them today
(`StyleAtomizerTests` writes it, `style-atomizer.spec.ts` replays it). Measured again on the four declarations of M3:
`dotnet fsi` over the C# algorithm and the tree's own `style-atomizer.ts` run by the embedded bun give each of the
four the same name, the two colliding pairs included.

**M3. A collision is cheap to meet and cheap to make.** Birthday search, `dotnet fsi`, one core: two image
sources of one host share a name after about 350,000 declarations, in under a second. A source chosen to take the
name of a given declaration of the theme's own is found in seconds on a laptop. Whoever can choose a source can
choose the rule it lands on. The concrete cases live in the tests (tasks, group 1).

**M4. What a collision does on each producer.** Through the built `eQuantic.UI.Web.dll`, one `StyleSink`: with the
avatar first, both elements carry one name, the sheet holds the image's rule, and the element
the page hid shows. With `display:none` first, the sheet holds the hiding rule and `HidesAt` reports the
avatar's element out of the accessibility tree: it vanishes for sight and for a screen reader. In the runtime
(happy-dom, the tree's `style-atomizer.ts`), `display:none` then the avatar: both carry one name, the CSSOM holds
the hiding rule, and `ruleTexts` was overwritten by the avatar, so `atomicDeclaration` reads the
hidden element as carrying the avatar's `background-image` and no `display`: the registry contradicts its own sheet,
and every reader of `ruleTexts` (`effectiveStyle`, `replaceAtomicDeclaration`, a parent joining its child's
transition) decides from the wrong declaration.

**M5. How many declarations a real page makes.** `samples/DefaultUIDashboard`, built and served in Production, all 35
pages fetched, each served `eq-atomic` sheet split into its rules: 84 to 303 rules a page (median 101; `/sheet-goldens`
303, `/` 235, `/azulejo` 186), 709 distinct rules across the 35 pages under 701 names. The 8 names with two rule
texts are the adaptive gates, whose blob is two rules for one name; no hashed name carries two declarations on any
page. The odds that some two of n distinct keys share a 32-bit name, 1 − e^(−n(n−1)/2³³):

| n | where | odds |
|---|---|---|
| 303 | the largest page | 1.1 × 10⁻⁵ |
| 709 | a session that visits every page | 5.8 × 10⁻⁵ |
| 2,000 | a page of data-driven rows | 4.7 × 10⁻⁴ |
| 10,000 | a long session over data | 1.2 % |
| 77,163 | | 50 % |

A browser session accumulates every key it lowers (the registry is per app), so its n is the union over its
navigations and state changes, not one page's. Across every app that ships, an accidental collision is a certainty
somewhere; a deliberate one is M3's ten seconds.

**M6. The cost of the candidates.** A 64-bit name is up to 13 base-36 characters against 6.28 on average today; the 35
served pages carry about 132,000 hashed class occurrences, 6,314 on `/`, so `/` alone grows by about 42 KB of raw
markup (gzip not measured). The chosen design leaves every name as it is; a prototype of its runtime half (adoption,
`atomicRuleText`, the probing mint) appended to a copy of `style-atomizer.ts`, minified by the embedded bun with its
imports external and gzipped at level 9, grows that module from 3,593 to 3,858 bytes: 265 bytes, 0.15 % of the
served runtime's 180,487. That is an estimate of the prototype, not of the bundle. Task 6.1 measured the real delta: 278 bytes gzip, 13 above the
estimate, which is the gradient registry's own part (the ownership of a paint server's id and the comparison of a served
definition), that the prototype of the atomic registry did not carry.

## Goals / Non-Goals

**Goals:** a shared name never draws a declaration other than the one it was minted for, on either producer, whatever
the declaration carries; the two producers still name every key alike, so a served page hydrates as served; a page
that collides nowhere keeps every name byte for byte; what #2528 and #2536 add inherits the rule without code of its
own; a future name minted outside the owning registry fails a test.

**Non-Goals:** keeping the sheet from growing with data (each distinct avatar is still one rule, as today; it is
correct, and whether the image of a layer belongs in the sheet at all is a size question for another issue); the
element ids of M1 (see Open questions); a cryptographic hash.

## Decisions

### 1. A hash proposes a name; the key owns it

Every registry that mints a content-addressed shared name keeps, for each name, the key it minted it for: the C#
`StyleSink._rules` already does (family and declaration), the runtime's `ruleTexts` already would if it stopped
overwriting. Before a name is handed out, the key in hand is compared with its owner character for character. The
first key to reach a name keeps it. A name owned by another key is never handed out.

This is the structural fix the issue offers as its second option, generalised: it is not raster sources that are
special but any key whose text the registry did not choose, and the exact comparison makes the answer independent of
what the key carries. It refuses the collision where the class is made, which is what the issue asks; it does not
throw, because a page that fails over an avatar's URL is a page an attacker can take down (Alternatives, C).

### 2. A displaced key takes the next name of a fixed probe sequence

Probe 0 is today's name. Probe n is `AtomicClass(key + '\u0004' + n)`, through the same `eq-_` escape. The registry
walks the probes and takes the first name that is free or already the key's own. The sequence is a pure function of
the key; which probe a key lands on depends only on the owners of the probes before it.

Correctness rests on the exact comparison, never on the separator: if a key ever carried `\u0004` and its probe 0
spelled another key's probe 1, the comparison still sees two keys and walks on. `\u0004` is chosen because no key
written today carries a control character (`DataUrl.Css` escapes every control in a source), so a probe never meets
a real key by construction.

A key is read once however many names it walks. FNV-1a goes on from 32 bits of state, so two keys that share a hash
share every probe after it, and n keys written to share one walk n²/2 names between them. A walk that hashed the key
again at each step read it n²/2 times as well: a page of data written for it cost the server the square of its sources
times their length. `HashState` holds what the hash knows after the key, `HashName` goes on from it with the probe
alone, so the names are the same and the reading is once. Two walks measured in a script, over 1,000 keys of 2,048
characters: 9,039 ms hashing the key again, 92 ms going on from the state. Each registry also keeps the name it gave a
rule, so a rule met before walks nothing.

The number of steps is the keys' own too. `NameProbes`, the one walk every registry takes, keeps for each hash's state
the probe its last key stopped at, and the next key of that state goes on from there: a registry never frees a name, so
every name before it is still taken and the answer is the one a walk from probe 0 gives. n keys that share a hash take n
steps between them. Without it, 10,000 of them took 50,034,962 steps, and seconds of the server for each render of the
page. Keys of different hashes cannot rebuild that cost: at one probe number a name belongs to one state.

A class can be written by hand too: the theme's stylesheet and the lowerings write `eq-` and a word, and a word of up to
seven characters is spelled as a hash is. Those names are a list both producers own before they name anything
(`HandWrittenClasses`, `HAND_WRITTEN_CLASSES`), so a declaration offered one takes its next name, and no rule of a page's
data reaches an element the theme styles by that class. Renaming the nine classes instead was the alternative: it asks
the same guard of every class to come, and changes markup that collides with nothing.

### 3. The browser adopts the server's owners, not only its names

Today the runtime reads the served `eq-atomic` text once and adds every `.eq-…{` name to `known`, owner unknown. It
then reuses an adopted name for whatever key hashes to it.

The runtime instead reads the served text, once and before its first decision, into the set of its top-level rules
(split at depth zero of the braces; a source's braces are escaped by `DataUrl.Css`, and the adoption already relies on
it). An adopted name is the key's when `atomicRuleText(name, key)`, written as the server's style element writes it
(`</` as `\3c /`, the twin of `StyleElementText.Of`), is in that set; otherwise it is another key's, forever, and the
key probes on. The set is kept by content: each served rule with its name taken out of its selector, to the name. A key
asks for its own rule once, instead of writing its text under every served name it walks to compare it (decision 2's
cost, on the other side).

An adaptive gate's rules are served beside them and are not asked for by content: the first of a gate's two rules reads
as a plain `display:none` or `display:contents`, and its class shows and hides by the window's width. A gate is known by
its name, whole (`eq-vm600-840` is not `eq-vm600`), and every name is read from a rule's selector, never from a value,
which can spell one: a gate believed served and never written would show its arm at every width.

Why hydration agrees whatever order either side meets the keys in: on the server, a key K on the page sits at the
first probe that was free or K's in that render, say probe m, and probes 0 to m−1 were owned by other keys of the same
page. The browser adopted exactly those owners, so it finds probes 0 to m−1 owned by others and probe m owned by K, and
names K as the server did. A served name is never re-owned, so nothing the browser lowers first can change that. A
name the server never minted is the browser's alone to decide, as today. The sheet is per page
(`ServerRenderingService` writes one `eq-atomic`), and the adoption is once, as today.

### 4. One writer of a rule's text, on each side

The comparison of decision 3 needs the runtime to write a rule's text exactly as `StyleSink.Css` writes it. The
runtime writes rule text in four places today (`ensureRule`, `atomizePseudo`, `atomizeScrolled`, the gates). The
hashed families get one writer, `atomicRuleText(className, family, declaration)`, used both to insert the rule and to
check its owner, and the cross-pin fixture gains each family's rule text, written by C# and replayed by the twin, so
the two writers cannot drift without a test failing.

### 5. Readers of a name ask the registry

`ruleTexts` is written only by the owner. `atomizedByTheme`, the per-theme cache of #2284, caches the owned answer,
so the steady state of a re-render pays nothing new: the probe and the comparison run on a cache miss only.
`focusables.ts` asks the registry for each scroller declaration's class when it queries, instead of hashing at module
load: a fixed declaration can lose its probe 0 to an earlier key like any other.

### 6. A paint server's id names one run

A gradient's definition is shared by the document (`GradientSink`, `eq-vectors`) and named by a hash of its run, so
it is the same defect: two runs that share a hash paint with the first one's stops. The same rule holds: the registry
that holds the definitions owns the ids (`GradientSink` per render on the server and `GradientRegistry` per document in
the runtime, and one of a drawing's or a tile's own where there is no document to share), the key is the run's text
that `GradientId` already hashes, and a paint names the id its registry answers. The runtime adopts the served
definitions' owners by content, as it adopts the rules: a run asks once for the definition it would be written as, its
tag, its attributes and its children, so the served page carries no extra byte (Open questions, 2).

### 7. A name minted outside a registry fails a test

A guard reads the sources of `src/eQuantic.UI.Web` and `src/eQuantic.UI.Runtime/src` and fails on a call to
`StyleAtomizer.Hash`, `AtomicClass` or `hashDeclaration` outside the registries, against a baseline that may only
shrink and names each remaining use with its reason (the element ids of M1 until their follow-up). A brush kind of
#2528 or #2536 that writes a declaration goes through `StyleSink` and the runtime's mint like any other and inherits
the rule; one that tries to name a shared thing of its own meets the guard.

A second guard reads the same sources for a name written by hand that a hash can spell, and fails on one that is neither
in decision 2's list nor said in the test to be no class (an event, an element's id, a data attribute). It holds the two
producers' lists to each other as well.

## Alternatives, with what each costs

**A. Keep the image layer out of the atomic sheet** (the issue's first option): a layer's source goes into a custom
property of the element, inline, and the atomic declaration reads it through `var()`. Cost: the lowering of #1937 and
of #2528's image and pattern layers changes on both producers, and every element that shows an image carries its
source in a `style` attribute, which the runtime replays whole on a partial re-lowering (the reason #2300 took the face
variables out of it). Gain: the sheet stops growing with data. It covers one producer of uncontrolled keys: a width or
a colour an app computes from its data, and every gradient, still reach the 32-bit name space, accidentally at M5's
odds and deliberately by searching numbers as M3 searched URLs. Rejected as the fix; kept as a size question.

**B. A longer hash** (64 bits in two 32-bit lanes, or a 53-bit hash). Cost: every class name in every page grows
(M6: about 42 KB of raw markup on `/`), every pin of the web suite and the fixture is regenerated, the hot hash of
#2284 does twice the work on a miss. Gain: accidental odds of 2.7 × 10⁻¹² at 10,000 keys. It leaves the hash deciding
alone, which is what the issue rules out, and FNV is not built to resist a chosen input: M3's brute force does not
scale to 64 bits, but structured attacks on FNV are not ruled out (not measured). Rejected.

**C. Detect and refuse**: throw, or warn and write the declaration inline. A throw lets a value from data take a page
down; a warning is the instrument that warns; an inline fallback needs the same agreement machinery as decision 3 and
meets the replay problem of A. Rejected for the probe, which makes the collision harmless, deterministic and agreed.

**D. The chosen design**: exact ownership, a fixed probe, adoption of the served owners. Cost: about 265 bytes gzip in
the runtime (M6, estimated), one comparison per name minted on the server (a dictionary lookup that `TryAdd` already
pays), and the adoption's one pass over the served sheet (5 to 12 KB on the dashboard's pages). Every page measured
keeps every name.

## Risks / Trade-offs

- **The rule-text writers drift** → the comparison of decision 3 fails closed: the browser thinks a served name is
  another key's and probes on, so the element takes a name the markup does not carry and the page repaints that
  class on hydration. The fixture of decision 4 pins every family's text from both sides, so a drift is a failed test
  before it is a repaint.
- **A served sheet split wrongly** (a raw brace in a value) → the same fail-closed repaint. `DataUrl.Css` escapes
  braces in sources; the guard's fixture carries a source with braces.
- **A probe changes a name under an element already on the page**: it cannot. A key keeps the name it was first given;
  only a key that never had a name probes.
- **Order-dependence across pages**: the same key can carry different names on two pages when one of them collides.
  Nothing compares names across pages; each page is self-consistent, and the browser's registry adopts the page it
  loaded.

## Migration Plan

An app writes nothing differently, and every page that collides nowhere serves the same bytes. The web realizer's
public surface moves by two members, both of decision 6 (`eQuantic.UI.Web/PublicAPI.Unshipped.txt`):
`GradientSink.Add(string id, VectorPaint paint) -> void` is replaced by `GradientSink.Add(VectorPaint paint) -> string`,
which answers the owned id, and `static WebRealizer.GradientId(VectorGradient run) -> string` leaves the public
surface (internal, as the key's first proposal), since a hash alone is no longer the id. In preview the old shapes go
with no forwarder (principle 13). Their callers are the realizer and `VectorGradientTests`; the
release notes' line is "ask the render's `GradientSink` for a gradient's id; `WebRealizer.GradientId` is gone".
`StyleSink` keeps its public shapes; `developer-surface.baseline.txt` does not move.

## Open Questions

1. **The element ids** (`eq-desc-`, `eq-tip-`, `eq-panel-`, `eq-options-`, `LoweringPath.Scope`): content-addressed,
   but each names an element of the page, not a shared definition, so a collision crosses an accessible relation (a
   field described by another field's text), not a rule. The same ownership could hold per document; it needs a
   registry of ids neither producer keeps today. Filed as #2607, under #203, listed in the guard's
   baseline until it lands. The engineer files it with `scripts/new-issue.py`.
2. **How the browser learns a served gradient's owner** (decided in this change): by comparing each served definition
   with the element the run would be written as (`gradientElement(id, run)`: its tag, its attributes and its children), so
   the page carries no extra byte. A `data-` key on each served definition was the alternative, at about 60 bytes a
   gradient and a second thing both producers must write alike. The comparison is measured against the bytes the C#
   producer writes: `VectorGradientTests` writes the container of four runs, two of them sharing an id, into
   `__fixtures__/vector-gradient-served.json`, and `vector-gradient-ids.spec.ts` adopts it with the runs met in the
   opposite order and asserts that each shape names the served id and no definition is declared again. The two producers
   agree on the cheaper option, so the fallback is not taken.
3. **Whether the image layer should leave the sheet anyway**, for size (Alternative A): out of this change, worth an
   issue once #2528 shows how many distinct sources a real page carries.
