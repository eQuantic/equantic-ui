# The ledger

What happened, when, and where the record is. One entry per event, oldest first, each pointing at
the pull request, the release, the issue or the document section that holds the evidence. This file
is the chronology; [`ARCHITECTURE-AUDIT.md`](ARCHITECTURE-AUDIT.md) is the measured state; the
[board](https://github.com/orgs/eQuantic/projects/11) is the work, and its snapshot at the foot of
this file names every issue.

An event since the last release is not in this file yet. It is a file of its own under
[`ledger/`](ledger/README.md), and a release folds those files into the chronology below, so the
two together are the whole record.

A plan whose slices are all delivered is retired into this ledger rather than kept: its dated status
lines come here, condensed, and whatever it still owed became an issue. A plan that code or other
documents cite stays where it is until the citation moves. The rule for an entry: what happened,
then the link. A number without a link is a claim; a link without a date is a story.

Pull requests are `#n` in [eQuantic/equantic-ui](https://github.com/eQuantic/equantic-ui/pulls);
issues live in the same numbering. Releases are the annotated tags — the tag message is the full
record of a release, the wiki's Upgrading page is the distillate.

## Chronology

### 2026-06 — the transpiler earns its bar

- **Phase 1, transpiler correctness.** The conformance harness — every fixture executed on both
  sides, C# under .NET and the emitted JavaScript under bun — reached 492 green cases and the
  supported-subset diagnostics went in; the plan declared itself essentially complete on
  2026-06-10. *(retired `IMPLEMENTATION-PLAN.md`; the harness is
  `tests/eQuantic.UI.Conformance.Tests`; the program that followed is
  [`DOTNET-COVERAGE-PROGRAM.md`](DOTNET-COVERAGE-PROGRAM.md).)*
- **Phase 2, the client router.** Route table generated from `[Page]`, a `Router` in the runtime
  intercepting internal navigation, the real-build sample, and the build-infrastructure fixes it
  forced; all exit criteria met by 2026-06-10. *(retired `PHASE-2-CLIENT-ROUTER-PLAN.md`; the router
  is `src/eQuantic.UI.Runtime/src/router`.)*
- **The compile-time class evaluator.** `[CompileTimeEvaluate]`, `CompileTimeEvaluator`,
  `CssEmitter`, `StyleClass` and four documents were built for a Tailwind adapter. The adapter was
  removed on 2026-08-08 (0704a3d0); the attribute is applied to zero types; the code is the
  adapter's shadow. *(the four documents are retired here; deleting the code is
  [#214](https://github.com/eQuantic/equantic-ui/issues/214) under
  [#167](https://github.com/eQuantic/equantic-ui/issues/167).)*
- **Photon M0.** The native GPU engine kicks off — W3/W7 slices and the engine-facing seam of W1
  (2026-06-10). *([`NATIVE-GPU-ENGINE-PLAN.md`](NATIVE-GPU-ENGINE-PLAN.md).)*

### 2026-07 — write once

- **2026-07-03 · The write-once core lands**: the abstract vocabulary, C# flex layout and the native
  realizer. **2026-07-04 · Web realizer, slice 1.** *([`SHARED-COMPONENTS-PLAN.md`](SHARED-COMPONENTS-PLAN.md),
  [`NATIVE-GPU-ENGINE-PLAN.md`](NATIVE-GPU-ENGINE-PLAN.md).)* The pre-write-once component model is
  excised in stages through August and finally on both sides of the compiler in
  [#77](https://github.com/eQuantic/equantic-ui/pull/77) (2026-09-04).
- **2026-07-31 · Live window resize** (`PhotonHost.Resize`) and **D3, the offline `metallib`**
  through `generate-shaders.sh`. *([`NATIVE-GPU-ENGINE-PLAN.md`](NATIVE-GPU-ENGINE-PLAN.md).)*
- **2026-07-31 · Style semantics, the pre-S1 photograph** — CSS-free authoring and the atomic style
  engine begin. *([`STYLE-SEMANTICS-PLAN.md`](STYLE-SEMANTICS-PLAN.md); what v1 fenced is
  [#203](https://github.com/eQuantic/equantic-ui/issues/203).)*

### 2026-08 — the tracks

- **2026-08-01 · i18n plan written** (design only, motivated by the site dogfood); culture routes
  `/pt-BR/…` deliver on 2026-08-21 over `RequestLocalization`.
  *([`I18N-PLAN.md`](I18N-PLAN.md); the v1 fences are
  [#206](https://github.com/eQuantic/equantic-ui/issues/206).)*
- **2026-08-04 · Track D, device capabilities, D1–D7 closed in one day**: capabilities as services
  discovered per shell and registered last so a test's fake wins; the photo library through the
  macOS open panel; biometrics (the first capability that did not work yet, and the malformed macOS
  bundle it exposed); network status (the first answer that does not hold still); motion sensors;
  location, where `PermissionState` earns its three values; and the camera — live video in the
  window. The lesson kept: an attribute crossing assemblies travels by NAME, never by enum ordinal.
  *(retired `DEVICE-CAPABILITIES-PLAN.md`; the interfaces are `Primitives/Contracts`; the parity row
  is `MethodChannel` in [`FLUTTER-PARITY.md`](FLUTTER-PARITY.md).)*
- **2026-08-07 · `dotnet new equantic-app`**, the version stamped at pack time.
  **2026-08-08 · The declarative surface**: factories instead of `new`, no overloads, a factory
  mirrors its constructor; the app's own components join it through a source generator. The first
  release tag, **0.2.0-preview.1**, is cut the same day, and by 2026-08-24 forty-three previews have
  been cut as the site and the studio dogfood the SDK.
- **2026-08-14 · The visual editor's decision**: declarative is the preferred form and the fence
  stays there, but *understanding* is not fenced — reading, selecting, inspecting and property-editing
  work over any code, only structural insertion is held to `children: [...]`. Phases 0–18 land
  through August (design host compiling the buffer at p50 293 ms, `VisualNode.Origin`,
  click-to-select proved over 356 of 356 simulated clicks, inspector, write-back, palette, canvas
  actions, reparenting, keyboard, installable extension, native preview, state across recompiles, a
  Photon frame from the engine). *(retired `VSCODE-VISUAL-EDITOR-PLAN.md`; the tiers phase 3 still
  owes are [#215](https://github.com/eQuantic/equantic-ui/issues/215).)*
- **2026-08-16 · Handoff fidelity audit**: the design system's component blocks compared with the
  shipped components, claim by claim, with a "closed since" ledger.
  *([`HANDOFF-FIDELITY-AUDIT.md`](HANDOFF-FIDELITY-AUDIT.md); the visible deviations still open are
  [#207](https://github.com/eQuantic/equantic-ui/issues/207).)*
- **The date and time pickers**: slice 1 the grid vocabulary (`Navigable`, `GridCell`, `Dialog`)
  with the Shortcut question answered; slice 2 culture as data, where the cross-pin changed the
  design; slice 4 the three wrappers and the typed row. *(retired `DATE-PICKER-PLAN.md`; what is
  owed — the range mode, the year grid, the mobile tier, a date-shaped `FieldRule` — is
  [#202](https://github.com/eQuantic/equantic-ui/issues/202); the C15 spec stays in
  [`design/`](design/README.md).)*
- **2026-08-23 · The wiki's second audit**: measured numbers rot like prose, diagnostics went
  unmentioned, one code meant two things; a guard with a baseline now compiles the wiki's claims
  (`WikiClaimsCompile`, `WikiVocabularyTests`, `WikiVersionMarkTests` in `tests/eQuantic.UI.Web.Tests`).
  The same day, the resx packaging decision: one package, not one per language.
- **2026-08-25 · 0.2.0-preview.44** closes the first burst of previews; Track W, Photon on the
  desktop, is planned in [#51](https://github.com/eQuantic/equantic-ui/pull/51) and its developer
  loop in [#52](https://github.com/eQuantic/equantic-ui/pull/52). *([`DESKTOP-PLAN.md`](DESKTOP-PLAN.md).)*

### 2026-09 — the audit

- **2026-09-01 · 0.2.0-preview.45** ([#57](https://github.com/eQuantic/equantic-ui/pull/57)); the
  bundle is the payload — RID allowlist, rebuilt not accreted, signed or failed
  ([#56](https://github.com/eQuantic/equantic-ui/pull/56)); consent before cookies
  ([#58](https://github.com/eQuantic/equantic-ui/pull/58)); the package set discovered from
  `IsPackable` ([#59](https://github.com/eQuantic/equantic-ui/pull/59)).
- **2026-09-02 · `[ServerOnly]` on a class** ([#60](https://github.com/eQuantic/equantic-ui/pull/60));
  entitlements in C#, and a runtime the SDK speaks for ([#66](https://github.com/eQuantic/equantic-ui/pull/66));
  `IUiDispatcher` ([#64](https://github.com/eQuantic/equantic-ui/pull/64)); W2 curves, transitions
  and a frame clock ([#69](https://github.com/eQuantic/equantic-ui/pull/69)).
- **2026-09-03 · The architecture audit, first pass — fourteen findings** measured against the tree:
  the layering, the dispatches over the vocabulary, the weight of each assembly, the duplications,
  an order of attack. *([`ARCHITECTURE-AUDIT.md`](ARCHITECTURE-AUDIT.md), pinned by
  `VocabularyCoverageTests`, `AssemblyLayeringTests`, `HandoffVocabularyTests`.)* The same day: W3,
  a component draws its own pixels ([#70](https://github.com/eQuantic/equantic-ui/pull/70));
  `Bookmark` ([#72](https://github.com/eQuantic/equantic-ui/pull/72)); an icon pack ships only the
  glyphs an app names ([#74](https://github.com/eQuantic/equantic-ui/pull/74)); a Photon app from
  `dotnet publish` ([#75](https://github.com/eQuantic/equantic-ui/pull/75));
  **0.2.0-preview.46** ([#73](https://github.com/eQuantic/equantic-ui/pull/73)).
- **2026-09-04 · The excision completes**: the pre-write-once model is gone on both sides of the
  compiler ([#77](https://github.com/eQuantic/equantic-ui/pull/77)); the vocabulary stops speaking
  the web's language ([#81](https://github.com/eQuantic/equantic-ui/pull/81)); the TypeScript
  generators leave the assembly every web app installs ([#79](https://github.com/eQuantic/equantic-ui/pull/79)).
  **0.2.0-preview.47** ([#78](https://github.com/eQuantic/equantic-ui/pull/78)) and **.48**
  ([#82](https://github.com/eQuantic/equantic-ui/pull/82)).
- **2026-09-05 · `eQuantic.UI.Core` dissolved** into the assemblies that owned its parts
  ([#83](https://github.com/eQuantic/equantic-ui/pull/83)); four things consumers found on .48
  ([#84](https://github.com/eQuantic/equantic-ui/pull/84)); the build tools become edges of the
  build graph ([#88](https://github.com/eQuantic/equantic-ui/pull/88)); **0.2.0-preview.49**
  ([#89](https://github.com/eQuantic/equantic-ui/pull/89)); charts slice 0, the plan and the data
  palette ([#90](https://github.com/eQuantic/equantic-ui/pull/90)). *([`CHARTS-PLAN.md`](CHARTS-PLAN.md);
  slices 2–5 are [#199](https://github.com/eQuantic/equantic-ui/issues/199), the two open decisions
  [#200](https://github.com/eQuantic/equantic-ui/issues/200) and
  [#201](https://github.com/eQuantic/equantic-ui/issues/201).)*
- **2026-09-06 · The Windows shell** — a Photon window on Win32
  ([#92](https://github.com/eQuantic/equantic-ui/pull/92)); charts slice 1, the bar chart drawn by
  both realizers ([#95](https://github.com/eQuantic/equantic-ui/pull/95)) and the three old defects
  it revealed — `Stack` measuring children, `Key` ignored, a canvas without a pointer
  ([#97](https://github.com/eQuantic/equantic-ui/pull/97)); **0.2.0-preview.50**
  ([#96](https://github.com/eQuantic/equantic-ui/pull/96)).
- **2026-09-07 · A regional culture falls back through its parent, not past it**
  ([#101](https://github.com/eQuantic/equantic-ui/pull/101)) — the bug class neither the code nor
  the sample could see, because the SDK's own cultures are all siblings of the neutral.
- **2026-09-08 · Photon honours `Text.Align`** ([#103](https://github.com/eQuantic/equantic-ui/pull/103))
  — the property one realizer had dropped in silence, which a cross-pin cannot see.
- **2026-09-12 · The warnings that were hiding something** ([#106](https://github.com/eQuantic/equantic-ui/pull/106));
  a contained failure is not a silent one ([#110](https://github.com/eQuantic/equantic-ui/pull/110)).
- **2026-09-13 · A theme names its faces** ([#111](https://github.com/eQuantic/equantic-ui/pull/111));
  the handoff lives in the repo and the implementation is pinned to it
  ([#112](https://github.com/eQuantic/equantic-ui/pull/112), `HandoffTokenPinTests`); a cold load
  spends its chance on the correction, not the measurement ([#115](https://github.com/eQuantic/equantic-ui/pull/115),
  found by a consumer on .51); **0.2.0-preview.51** ([#114](https://github.com/eQuantic/equantic-ui/pull/114))
  and **.52** ([#116](https://github.com/eQuantic/equantic-ui/pull/116)).
- **2026-09-14 · The audit's second pass**: six doors pinned, a seventh defect (the SSR of the
  surfaces), Visitor over Strategy, geometry above the vocabulary, `Element` as a string,
  `PhotonHost` as seven bindings ([#120](https://github.com/eQuantic/equantic-ui/pull/120)). The
  layout constraint becomes a value ([#119](https://github.com/eQuantic/equantic-ui/pull/119)); the
  server writes the grid it used to drop ([#121](https://github.com/eQuantic/equantic-ui/pull/121));
  the vocabulary's dispatch plan, one door per node
  ([#122](https://github.com/eQuantic/equantic-ui/pull/122), [`VOCABULARY-DISPATCH-PLAN.md`](VOCABULARY-DISPATCH-PLAN.md));
  an index for `docs/` ([#124](https://github.com/eQuantic/equantic-ui/pull/124)); the open door —
  releases from the tags, community files, package metadata ([#134](https://github.com/eQuantic/equantic-ui/pull/134));
  geometry is the vocabulary's own ([#135](https://github.com/eQuantic/equantic-ui/pull/135)); one
  route and one capability resolver at the web seam ([#137](https://github.com/eQuantic/equantic-ui/pull/137));
  **S1 — the vocabulary accepts a visitor and the hierarchy is closed by construction**
  ([#138](https://github.com/eQuantic/equantic-ui/pull/138)); the suite runs where the code runs,
  three runners ([#139](https://github.com/eQuantic/equantic-ui/pull/139)); the folders say what is in
  them ([#140](https://github.com/eQuantic/equantic-ui/pull/140)); what a node is to a screen reader
  belongs to the vocabulary ([#141](https://github.com/eQuantic/equantic-ui/pull/141)); what the
  first slices taught ([#142](https://github.com/eQuantic/equantic-ui/pull/142));
  **0.2.0-preview.53** ([#125](https://github.com/eQuantic/equantic-ui/pull/125)).
- **2026-09-15 · A comment one indent too far down turned the whole workflow off**
  ([#145](https://github.com/eQuantic/equantic-ui/pull/145)) — `#` inside an `if: |` block scalar is
  text, the workflow failed to parse, zero jobs ran for an hour and seven pull requests merged on
  local runs alone; the ruleset requires reviews and no status check, which is recorded as a
  decision still open. **Zero warnings**: `TreatWarningsAsErrors` on every project
  ([#126](https://github.com/eQuantic/equantic-ui/pull/126)). A painter takes a box, not four floats
  ([#143](https://github.com/eQuantic/equantic-ui/pull/143)). **0.2.0-preview.54**
  ([#151](https://github.com/eQuantic/equantic-ui/pull/151)). The SDK does not dictate which Xcode
  you have ([#149](https://github.com/eQuantic/equantic-ui/pull/149)); an entitlement answers to its
  own family ([#153](https://github.com/eQuantic/equantic-ui/pull/153)); two instruments that said
  what was no longer true ([#154](https://github.com/eQuantic/equantic-ui/pull/154)); step 3 closed
  and five rules for the nets ([#152](https://github.com/eQuantic/equantic-ui/pull/152)).
- **2026-09-15 · The first external contribution**: `ButtonStyles` moves into Components
  ([#148](https://github.com/eQuantic/equantic-ui/pull/148)), and the review measured the no-model
  fallback's two wrong shapes for `[RuntimeProvided]` types outside Primitives
  ([#150](https://github.com/eQuantic/equantic-ui/issues/150)). Then one shape for a control's
  metrics, and it is the ladder ([#155](https://github.com/eQuantic/equantic-ui/pull/155), closing
  [#184](https://github.com/eQuantic/equantic-ui/issues/184)).
- **2026-09-15 · The backlog becomes a hierarchy**: the audit's findings, the parity gaps, the
  dispatch plan's slices and each track's remainder are epics, features and stories on the public
  board — [#157](https://github.com/eQuantic/equantic-ui/issues/157) one vocabulary, one door per
  node · [#158](https://github.com/eQuantic/equantic-ui/issues/158) Primitives carries only the
  vocabulary · [#159](https://github.com/eQuantic/equantic-ui/issues/159) hosts and realizers hold
  what Flutter splits · [#160](https://github.com/eQuantic/equantic-ui/issues/160) instruments that
  fail, not warn · [#190](https://github.com/eQuantic/equantic-ui/issues/190) Flutter parity, the
  gaps that are work · [#198](https://github.com/eQuantic/equantic-ui/issues/198) the tracks in
  flight · [#208](https://github.com/eQuantic/equantic-ui/issues/208) the audit continues. The
  organisation gains the Epic and User Story issue types; nine finished or orphaned documents are
  retired into this file (below).
- **2026-09-16 · The first two dispatches leave the switch**: the semantics walk becomes
  `SemanticsVisitor` — thirteen nodes announce, twenty-seven decline through a constant named for
  its reason ([#177](https://github.com/eQuantic/equantic-ui/issues/177)) — and both email
  alternatives become visitors over ONE shared refusal set, `EmailWalk`, which closes the
  divergence where the HTML part threw on a node the plain-text part skipped in silence
  ([#178](https://github.com/eQuantic/equantic-ui/issues/178)). `VocabularyCoverageTests` goes from
  six dispatches to four; the two it lost are answered by the compiler now, and the thirty-three
  nodes email refuses are checked through both alternatives by `EmailRefusalParityTests`.
- **2026-09-17 · The browser's door closes too**: `NodeKind` is a GENERATED TypeScript union
  (`node-kinds.generated.ts`, byte-pinned beside the enum unions), `nodeKind` is that union on both
  the wire shapes and the runtime classes instead of `string`, and `lowerNodeKind` ends in
  `assertNever` — deleting one arm makes `tsc` refuse, which is the exhaustiveness the C# side gets
  from a visitor and the client could not have, since class names do not survive bundling
  ([#179](https://github.com/eQuantic/equantic-ui/issues/179)). The three rules that make a wire kind
  an identity move into the generator, so `VocabularyCoverageTests` can retire without losing them;
  the TypeScript dispatch leaves it and three C# dispatches remain. Settled the same day, on purpose
  rather than by default: a page does NOT walk a tree — `Accept` stays `[ServerOnly]` and the twins
  get no `accept`.
- **2026-09-17 · The web realizer leaves its switch**: `WebLoweringVisitor` answers for all forty
  nodes across four family files, and `WebRealizer` keeps the façade and the gradient contract
  ([#180](https://github.com/eQuantic/equantic-ui/issues/180)). Row and Column gain separate doors,
  `CodeSurface` becomes the only node with no lowering at all — the only one that answers null for
  every instance, said at its arm rather than in an exemption list — and
  `_simulated` stops being an `AsyncLocal` — the ceremony a static class needed, which a per-pass
  visitor does not. Four of the six dispatches have now crossed; `LayoutEngine.MeasureCore` and
  `PhotonRealizer.EmitNode` remain, and `VocabularyCoverageTests` is down to two entries.

- **2026-09-17 · One type per file, with the exceptions named**: a Roslyn census of every `.cs` under
  `src/` and a baseline that may only shrink, each entry carrying the count it was measured at and
  why the file is the unit ([#220](https://github.com/eQuantic/equantic-ui/issues/220)). 135 files,
  not the 132 the issue estimated. Found because splitting `WebRealizer.cs` had dropped
  `RealizedElement` for one build.
- **2026-09-17 · A cyclic component is contained**: `ComponentBoundary.ExpandContained` bounds the
  chain a realizer expands, so a component that builds itself renders the containment surface
  instead of taking the request or the frame down by an uncatchable stack overflow
  ([#221](https://github.com/eQuantic/equantic-ui/issues/221)). Four expansion sites across both
  realizers go through it; the email realizer deliberately does not, which is
  [#223](https://github.com/eQuantic/equantic-ui/issues/223).
- **2026-09-17 · The single-child shape is a type**: `SingleChildNode` for twenty of the twenty-one
  wrappers, the two engine lists collapsed onto it with their exceptions named, and `VisualNode.cs`
  split into 59 files, one per type ([#162](https://github.com/eQuantic/equantic-ui/issues/162)).
  Measuring the lists before removing them is the finding: they disagreed in eight places, and the
  disagreement is load-bearing — [#225](https://github.com/eQuantic/equantic-ui/issues/225) is where
  transparency is decided for all four readers. S5's prerequisite is done.

- **2026-09-17 · The layout dispatch leaves its switch**: `LayoutEngine.MeasureCore` becomes
  `MeasureVisitor` over `MeasureState`, and `LayoutEngine.cs` goes 1,932 → 442 lines
  ([#181](https://github.com/eQuantic/equantic-ui/issues/181)). The default arm was hiding two nodes:
  `Navigable` and `WebFrame` measured as a zero box, their reasons alive in an exemption array with
  nothing tying them to the code — a `WebFrame` cannot cross to a surface with no browser behind it,
  while a `Navigable` is a real node nobody has laid out, and only doors can hold that difference.
  FIVE OF THE SIX DISPATCHES HAVE NOW CROSSED; `PhotonRealizer.EmitNode` is the last, and
  `VocabularyCoverageTests` is down to one entry. Review found the cost that mattered: a frame is not
  one `Layout` call — the realizer lays out the page and then each `Overlay` — so a per-call visitor
  was one per layer, invisible to a budget with 0.1 KB of headroom and no overlay in any scene.

- **2026-09-18 · The last dispatch crosses, and the pin that policed them all retires**:
  `PhotonRealizer.EmitNode` becomes `EmitVisitor`, `PhotonRealizer.cs` goes 1,806 → 343 lines, and
  `VocabularyCoverageTests` is deleted ([#182](https://github.com/eQuantic/equantic-ui/issues/182),
  [#183](https://github.com/eQuantic/equantic-ui/issues/183)). ALL SIX HAVE CROSSED. The plan called
  this "the nine `is` branches become visits" and the shape was not that: `EmitNode` was TWO
  dispatches over the same node, and `Box` sat in both four hundred lines apart, so a single
  27-door visitor would have dropped the chrome of every clipping box. What made one door right is
  that nothing which `break`s ever touches its children — the three arms that descend are the three
  that `return`. A TWELFTH DOOR appeared that the pin could not have asked about: it named eleven
  exempt nodes, and `UiComponent` is abstract, which is outside the vocabulary the pin enumerates.
  What I first wrote on that door was WRONG — "cannot arrive" — and review challenging it, then a
  probe, settled it: making the door throw fails 428 of 1,237 Photon tests, because `MeasureWrapper`
  builds the LayoutNode with the component as its `Source` and adopts the built subtree beneath it.
  Absent from a file is not absent from the walk. And the harness refused the first arrangement **by two
  bytes** — a visitor with six fields cost 64 bytes a frame against a ceiling with 2 to spare — so
  the fields moved into the state and the visitor became a singleton: 75,714 bytes/frame,
  byte-identical to `main`. A budget with no headroom left is a real constraint, not a nuisance, and
  it bought a better design than the one it refused.

- **2026-09-18 · FlexNode stops promising a twin, and a hole in #226's fence is what it found**:
  `FlexNode` is `[ServerOnly]` and leaves the runtime pin's `NO_TWIN_OWED` list
  ([#228](https://github.com/eQuantic/equantic-ui/issues/228)). #226 had left it there deliberately
  — fencing a SHIPPED type refuses code that compiled yesterday — so the radius was measured first:
  nothing in `samples`, `Components`, `Charts` or `Templates` names it, and the one public surface
  that does (`With<T>(…) where T : FlexNode`) still compiles, because a constraint is not a call
  site. THE MEASUREMENT WAS INCOMPLETE ANYWAY, and the gap is the finding. Applying the attribute
  turned 29 `Add` calls in the shared component library red — sixteen tests across three suites —
  because #226 made the fence receiver-aware at the member-ACCESS site and nowhere else. A property
  inherited into a client-visible node was fixed; a METHOD was not, and nothing caught it because
  `SingleChildNode`'s members are all properties. The invocation path asks what the call went
  through now. Its guard is a whole compilation rather than a statement probe, and that is measured
  too: the statement probe reports nothing for `row.Add(child)` with the fix reverted, so a test
  written there would have passed either way — the first one I wrote did.

- **2026-09-18 · One statement of layout transparency, and the contract that made four lists
  necessary**: three readers in the layout engine kept hand-written lists of which wrappers to look
  through, and they differed in eight of the twenty
  ([#225](https://github.com/eQuantic/equantic-ui/issues/225)). The issue framed the eight as
  omissions nobody had decided and asked whether fixing them moved pixels. MEASURED, the answer was
  sharper in both directions. ELEVEN of the twenty overflowed a fixed row outright — `Pressable`,
  `Link`, `Hoverable`, most of the tappable text in a real screen — by 128dp where the text was one
  unbreakable word and the bare one ellipsized. And the nine that did NOT overflow agreed only in
  WIDTH: NINETEEN of the twenty wrapped to as many lines as they liked where the bare text was cut
  to one, every wrapper but `Overlay`. The single guard on this could not see it, because it
  asserted the one number on which the two agreed. Both come from
  the FOURTH reader: the truncation contract found its subjects with `children[i] is Text`, so a
  wrapped text was not a text, and it re-measured by HAND — which could only ever cut a bare `Text`
  and dropped a rich paragraph's runs by rebuilding the node from `PlainContent`. The cut is a
  re-measure of the ITEM now, through the same pass everything else takes, carrying the line cap on
  the constraints; `LayoutTransparency` states once which wrappers carry geometry of their own, and
  the default is transparent so a twenty-first wrapper is covered on the day it is declared. THREE
  READERS, NOT FOUR, and that is measured rather than tidy: `Shrinkable` looked like the fourth, but
  across 168 rows an arm there changed exactly one family of cases and changed it for the worse — a
  `Flexible`'s exclusion is a contract with the DIRECT parent, so inheriting it through a wrapper
  inherits a promise nobody made, and the wrapped Flexible then kept 100/150/220 where the bare one
  yields 0/22/92. TWO OF THE NEW TESTS WERE TAUTOLOGIES on the first draft and mutation-checking
  caught both: a fixed Box measured at a narrower bound comes back at its fixed width either way, so
  the probe had to become the shape the shared-buttons golden builds — which is the golden that
  caught it. REVIEW FOUND ONE MORE, and it was real: the ellipsis took its face from the style in
  hand at the wrap decision — the word that FAILED to fit, which is the first word of the next run
  as often as not — and carried neither the ink nor the link of the run it was ending, so a
  truncated link's mark was not pressable where a target hit-tests per fragment. The remedy needed
  one step more than the review said: the last fragment on a cut line is frequently the SPACE that
  follows the last word, and that space already belongs to the next run, so the mark takes the last
  VISIBLE fragment's. A SECOND ROUND found the edge the first left: with one word on the cut line
  and nothing to drop, the mark's width was added to a line already at the limit, so the node
  reported more room than its parent gave it — 75.48 into a box of 40 — where the plain path has
  always ended a cut line with `Min(lineWidth + ellipsis, maxWidth)`. The two paths are pinned
  against EACH OTHER now rather than against a number. The review's stated mechanism was wrong (the
  measured width grows WITH the mark, so the fragment is inside it) and its consequence was right
  anyway, which is the case for reading a finding past its first sentence. It also caught a stale
  count my own mutation harness had reverted: a restore from a backup taken before the fix put
  "nine of the twenty" back, and I did not re-read the file after the last restore. A THIRD ROUND
  said the runs path read `maxW <= 0` as unbounded, and measuring it found the finding was narrower
  than the fault: the runs path clamped NO line to its limit, where the plain measurer has always
  committed each one at `Min(candidate, maxWidth)` — 170dp reported into a box of 0, and 54.4 into a
  box of 10, which has nothing to do with zero. Every line is clamped now, and only infinity counts
  as unbounded. THAT TEST THEN FOUND A DEFECT IT DOES NOT FIX: every inter-word space in a rich
  paragraph measures ZERO, because `MeasureRuns` asks the measurer for each piece and the measurer
  splits on `' '` with `RemoveEmptyEntries`, so a lone space is an empty word list. Identical for one
  word, exactly 5.1dp short per gap after that — a paragraph with emphasis claims less room than the
  same sentence without. It is a different mechanism, in the measurer rather than the clamp, and
  moving it moves every rich paragraph's geometry; pinned rather than widened into this change. A
  FOURTH ROUND then found the half of the clamp that clamping alone could not reach: with the room
  too narrow for even one word, the reported width was right and the MARK was placed past it —
  present in the fragments and invisible behind the realizer's clip, on a line the measurement
  already called ellipsized. Dropping stops at one word, so the word is what gives now: its tail is
  cut to leave exactly the mark's width, asked of the measurer one prefix at a time because an
  advance is the measurer's business. `alphabet` in a box of 40 lays out as `alp…` at 31.28. That
  cost the exact-parity assertion of the round before, and dropping it was a decision rather than a
  concession: the rich path reports the content it laid out where the plain measurer reports the
  clamp, and reporting LESS than the room offered is what every hugging node does. A FIFTH ROUND
  took the prefix search from a walk to a binary one — a long unbreakable word cost one measurement
  per character, and against a real shaper those are not arithmetic — and caught a doc of mine
  contradicting my own code two paragraphs above it, which is the defect this whole PR keeps
  finding. The search's correctness does not rest on monotonicity, only its optimality: every
  candidate it returns is one it measured and saw fit. FIVE ROUNDS, SEVEN FINDINGS, all real, and
  the last two were about the fix rather than the subject — which is what happens when a change
  reaches into a stack next to its own. The 91 goldens did not move.

- **2026-09-18 · A cycle fails the send rather than the process**: the email realizer takes the
  component-chain bound too, through a scope that shares one counter with the containing realizers
  and THROWS where they contain ([#223](https://github.com/eQuantic/equantic-ui/issues/223)). #221
  left it out deliberately, because email expands through `Build` rather than `BuildContained` — a
  broken component must fail the send, never reach an inbox dressed as a describe-box. THE BOUND WAS
  READ AS PART OF THAT DIVERGENCE AND IS NOT: reproduced first, a component that builds itself died
  on `Test host process crashed : Stack overflow`, uncatchable, so the sending process went with it
  and reported nothing — the one outcome worse than a failed send. A sweep for other hand-rolled
  expansions found `eqicon`'s, which turned out to be bounded already by the layout pass it hands
  its tree to, and the email RENDERER's own root, which was not. That root was the finding: left
  outside on the reasoning that the visitors bound everything after it (true, and not the point — a
  `Build` outside the seam is a second place the rule lives), it surfaced as a test that could not
  tell whether the counter had been restored, because the component it rendered afterwards was
  expanded there without ever asking. The A/B is not an assertion and cannot be: with the bound
  removed the tests do not fail, they abort the host, which is the shape #221 measured. REVIEW WAS
  RIGHT ABOUT THE SCOPE and about what the tests missed: a public value type whose `Dispose`
  DECREMENTED is not idempotent, and a copy of it disposed beside the original would put the counter
  below the walk's real depth — far enough below, the bound stops being reached at all, which is the
  overflow arriving through the thing that replaced it. It restores the depth it found instead, which
  is idempotent by construction; `CapabilityScope` reaches the same property with a flag on a
  reference type, because what IT puts back is a resolver. And the root seam had no test: with its
  scope removed every cycle case stayed green, because a cycle exceeds any bound whether or not one
  level was counted. Asked with a FINITE chain now, at both edges.

- **2026-09-22 · The first week of the board, reviewed**: 35 pull requests merged since the ledger
  landed, two releases ([.55](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.55),
  [.56](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.56)), the dispatch epic's
  two features closed with the compiler holding what a regex held ([#161](https://github.com/eQuantic/equantic-ui/issues/161),
  [#162](https://github.com/eQuantic/equantic-ui/issues/162)), the public surface declared per assembly
  ([#280](https://github.com/eQuantic/equantic-ui/pull/280), which is [#173](https://github.com/eQuantic/equantic-ui/issues/173)
  by the mechanism .NET has), and three rules written into `CLAUDE.md` by the sessions that broke them
  (one type per file, no member survives to keep an old shape alive, the PR is not optional). Reviewed
  against the briefs: no slice departed from the plan without measuring first, and three departures
  corrected the plan. What the review found owed: four diagnostics on the docs page and none on the
  wiki at review time — two of them, and the components-over-your-own-base section, landed the same
  day in wiki commit 17b7c3d; `EQ2011` and `EQ2012` remain
  ([#283](https://github.com/eQuantic/equantic-ui/issues/283)) — two findings the slices called
  "worth an issue" that had none ([#284](https://github.com/eQuantic/equantic-ui/issues/284),
  [#285](https://github.com/eQuantic/equantic-ui/issues/285)), seven issues on the board with no type
  and no parent (typed, parented; the SSR-to-client seam is [#282](https://github.com/eQuantic/equantic-ui/issues/282)),
  and the roadmap's phases and tracks with no issue at all — now the epic
  [#288](https://github.com/eQuantic/equantic-ui/issues/288) with fourteen features, plus the desktop
  and email remainders under [#198](https://github.com/eQuantic/equantic-ui/issues/198).

- **2026-09-22 · An icon's elements keep their own origin**: the pack generator joined every element
  of an Iconify icon into one path, and an element opening with a relative moveto started where the
  previous one ended — Lucide's `circle-check` drew its circle and not its tick, and 941 glyphs across
  six packs shipped displaced, found by the eQuantic.Auth pages ([#320](https://github.com/eQuantic/equantic-ui/issues/320)).
  Each element is joined with its first moveto absolute; the source is pinned to one
  iconify/icon-sets commit so a regeneration takes nothing it did not ask for; the twelve packs are
  regenerated, eight of them into the trimmable property form the other four already had (#74); and
  `IconPackGeometryTests` holds every glyph of every marker-found pack to the seam rule and to its box.
- **2026-09-22 · The runtime the Server serves is a build output, and only that**: the committed
  `src/eQuantic.UI.Server/wwwroot/runtime.js` is gone, ignored, and written by `BundleRuntime` from
  `boot.ts` before every Server build, which it always was; the copy in git was the one that lagged the
  runtime's source twice ([#273](https://github.com/eQuantic/equantic-ui/issues/273)). The VS Code
  extension bundles it through the same target instead of copying a leftover.
- **2026-09-22 · One identity and one mount at the SSR seam**: a component's hydration key is its CLR
  full name on both sides — `ComponentIdentity.Of` on the server, `static $typeId` written by eqc on
  the twin — so two `Row`s from different namespaces are two types to the check that makes a drift safe,
  and the key no longer depends on the bundler leaving class names alone
  ([#278](https://github.com/eQuantic/equantic-ui/issues/278)). An escape-hatch page, served by SSR and
  never mounted, has its client half: `EscapeHatchPage` hosts it through the stateless page's own
  machinery, as one walk whose bridges continue the page's count
  ([#279](https://github.com/eQuantic/equantic-ui/issues/279), [#282](https://github.com/eQuantic/equantic-ui/issues/282)).
- **2026-09-22 · What ships serves the app**: the compile-time evaluator, its strategy and attribute,
  `CssEmitter` and `StyleClass` leave the tree ([#214](https://github.com/eQuantic/equantic-ui/issues/214)) —
  measured first, `StyleUsages` was read and never written, so the emitter never produced a rule and a
  `StyleClass` on an escape-hatch element named a class no stylesheet defined; the framework has one
  styling engine, and now nothing says otherwise. `PaletteAudit` moves from Primitives into the tests
  that are its only reader, out of every bundle and AOT image ([#128](https://github.com/eQuantic/equantic-ui/issues/128)).
- **2026-09-23 · A vocabulary type's conversion crosses the seam**: `Icon(Icons.Search)` lowered the
  enum to its bare name, so the generated factory's `glyph: IconGlyph` described its argument wrongly
  and only a constructor that guessed at strings kept it running
  ([#281](https://github.com/eQuantic/equantic-ui/issues/281)). A vocabulary conversion now crosses as
  a call to its twin's static (`IconGlyph.fromIcons`); `[ConversionPassesThrough]` keeps `SizeValue`
  from a number as the number it is, and `VocabularyConversionTests` derives the whole set and fails
  on either half left implicit.
- **2026-09-23 · A generated file its generator stopped emitting goes with it**: eqc reads generated
  sources as files, and Roslyn deletes none, so a deleted component's factory surface stayed in
  obj/.../generated and was transpiled on the next build
  ([#253](https://github.com/eQuantic/equantic-ui/issues/253)). Measured, a compile that runs
  rewrites every file it generates; the SDK now removes, after a compile that ran, each generated
  file older than its start that the compile did not take as input, and nothing after one that was
  skipped. The vector catalog in the same folder had never skipped at all: its target's Inputs was
  a wildcard in a plain string, which MSBuild does not expand, so eqicon started on every build. It
  now skips on an unchanged set of SVGs, notices a deleted one through a record of the set, and a
  skipped catalog target still adds the catalog to @(Compile), which keeps it out of the prune. The
  guard that eqc takes its file list from the one function was already #264's.
- **2026-09-23 · The surface an app writes outside C# is pinned**: the API analyzer holds every C#
  signature, and nothing held the SDKs' MSBuild properties, the `Photon` configuration section or the
  template parameters, where a rename is a setting silently ignored
  ([#322](https://github.com/eQuantic/equantic-ui/issues/322)). `DeveloperSurfaceContractTests` reads
  all three from the source against a committed baseline, and the release reads its diff for the
  notes beside the `*REMOVED*` lines.
- **2026-09-23 · A published map carries no C#**: every module's map held its `.cs` whole and by its
  absolute path, and the output folder is a web root, so a Release publish of the dashboard sample
  shipped 13 maps, two of them with `[ServerAction]` bodies inside
  ([#352](https://github.com/eQuantic/equantic-ui/issues/352), reported by the session packaging
  eQuantic.Auth.WebPages). `EQuanticSourceMaps` is `full` in Debug and `none` everywhere else, a
  map's sources are named inside the project, eqc's maps stay out of the static web assets (a Debug
  build's maps, deleted by a Release build after being registered, failed the publish), and a
  publish takes no map whatever the setting says. CI publishes the sample and looks for a sentence
  only its server has.
- **2026-09-23 · The code editor's engine gets an assembly of its own**: Track I became the editor
  `../equantic-code` is built on, planned in [`CODE-EDITOR-PLAN.md`](CODE-EDITOR-PLAN.md) after
  driving the current one in Chromium and through `PhotonHost` found eighteen defects. Its first
  slice ([#359](https://github.com/eQuantic/equantic-ui/pull/359)) moves the engine out of
  `Primitives` into `eQuantic.UI.Code` (the audit's section 4, decided with Edgar) and puts one
  protocol, `ICodeSurfaceModel`, between it and both hosts: the grid and the pointer semantics are
  the engine's, which gave the web drag selection, shift-click, and the double and triple click it
  never had. Two transpiler gaps it exposed were fixed where they live (a plain class's unassigned
  field, and `bool | bool` answering a number), and the review found more: a struct began `null`
  where C# holds its zero (`new CodeGrid()` threw at its first read; `[ZeroConstructs]` names the
  hand-written twins that build one), a record's module never imported the app types its body
  named, a type pattern over the transpiled namespaces answered `!= null`, a bool compound on a
  dictionary entry or a member stored a number or evaluated its target twice, and a comparer handed
  to a collection's constructor vanished (`CodeLanguages.For("CSharp")` was plain text on the web;
  EQ2007 refuses one now). Driving it by hand then found the caret missing beside every bracket
  (defect 18, on Photon on every line) and the pointer an arrow over the code, both fixed here.
- **2026-09-23 · The runtime ships once, inside the package that serves it**: three things wrote a
  file called the runtime, a library build by vite in CI and two bundles of `boot.ts` by bun, and the
  copy every app received was the vite one, which exports no `boot`
  ([#335](https://github.com/eQuantic/equantic-ui/issues/335)). Measured on a template app from the
  published .57: `wwwroot/_equantic/runtime.js` was 761,837 bytes while `/_equantic/runtime.js`
  answered 538,810, the Server's embedded bundle, because the endpoint wins over the static files. The
  Server's `BundleRuntime` is now the one writer, the Server package ships its bytes as a file, the
  SDK copies that file, and three CI checks compare the bytes instead of looking for a file. The
  `equantic.css` every app received, a base sheet no page had ever linked, is gone, and the bun
  packages are private to the build, so a library packed on the SDK no longer depends on them.
- **2026-09-23 · The runtime and the frame have budgets that fail**: the web side measured no size
  at all ([#290](https://github.com/eQuantic/equantic-ui/issues/290)). The runtime the Server
  serves, which every page loads first and which carries the shared component library, is recorded
  at 137,801 bytes gzipped, and the suite fails when it grows more than 1% or shrinks more than 5%
  without the record moving with it. The dashboard sample's page modules are reported on every pull
  request. On Photon, the eight-layer scene's 78.1 KB/frame sat over the dense scene's ceiling with
  nothing deciding it: the ruler is now what one open layer adds, 506 bytes measured between 24 and
  32 layers once each layer's root path stopped being rebuilt every frame, under a ceiling one
  object tighter, and the harness runs alone. The definition's code-splitting per route is met by the module graph, and bun already
  splits what pages share into chunks.
- **2026-09-26 · The handoff's own figures and statuses are held by tests**: the design system came
  back from Claude Design with a review against Apple's and Google's guidance
  ([#337](https://github.com/eQuantic/equantic-ui/issues/337)). The pages called four shipped
  things requests (DatePicker, NavigationRail, `VariantColors.Hover`, the `SemanticNode` state
  fields) and counted 44 components where the SDK has 56. `status.json` now derives each block's
  status from the public API, both ways; the SDK's selection, avatar and wheel values are published
  and a token type `Tokens.cs` declares is scanned or named; a figure printed on a page is compared
  with its token. APCA joins WCAG 2 as a second contrast gate, and 14 dark values were re-solved to
  clear it, which moved 19 dark goldens and the web's cross-pins with them. The review's proposals
  are issues #338 to #351. Edgar confirmed its three decisions on 2026-09-26: the pointer exception
  keeps a 24dp floor, whose change is [#430](https://github.com/eQuantic/equantic-ui/issues/430), and
  continuous corners reach the web through `corner-shape`
  ([#346](https://github.com/eQuantic/equantic-ui/issues/346)).
- **2026-09-23 · Source maps compose without an npm package**: eqc composed each module's map
  (JavaScript to TypeScript to C#) with a script over `@ampproject/remapping`, installed into the
  SDK's own folder in the package cache on a consumer's first Debug build, and fetched by bun's
  auto-install where that failed ([#356](https://github.com/eQuantic/equantic-ui/issues/356)). The
  composition is C# now, with the script's rules: the dashboard sample's thirteen maps compose to
  the same segments, sources and contents either way. It keeps bun's `debugId`, which the script
  dropped although an `external` map exists to be matched by it. CI fails if a build leaves a
  package manager's files beside eqc, and the template gate compares the SDK's package folder
  before and after a Debug build.
- **2026-09-23 · The code editor takes input the platform's way**: slice 1a of
  [`CODE-EDITOR-PLAN.md`](CODE-EDITOR-PLAN.md) ([#368](https://github.com/eQuantic/equantic-ui/pull/368)).
  The web surface read characters off `keydown`, so a dead key, an input method, AltGr on a
  European layout, a phone's keyboard and dictation never reached the document, and ⌘V was
  cancelled before the browser could deliver a paste. Text now arrives through a textarea held at
  the caret, as the platform's own input, composition and clipboard events, and an input method's
  text lives in the document underlined until it commits as one edit. The keymap learned the
  keyboard's two traditions (Ctrl+← went to the line's start on Windows and Linux), Escape releases
  Tab, Photon brings a moved caret into view and shows the composition it used to track unseen, and
  the selection is drawn by the component under the text. The server's arm for the surface was built
  and withdrawn: the server measures text as 0 and hydration keeps its markup, so the adopted editor
  kept a 12px gutter (the plan's SSR slice, which the standalone `CodeBlock` needs too). Found on the
  way: a nullable field with no initializer began 0, false or unassigned in its twin, and the
  editor's accessible name was English in every language. The served runtime grew from 137,801 to
  140,267 bytes gzipped, the price of the input path.
- **2026-09-23 · What the server could not measure, the client draws**: the code editor's SSR
  slice ([#370](https://github.com/eQuantic/equantic-ui/pull/370)), which closes the last
  node the server wrote nothing for. The server has no font, so a component whose geometry is text
  geometry was built on zeros there, and hydration keeps the server's markup: every code block the
  server sent kept a 12px gutter for as long as the page lived (the fenced code on `/markdown`), and
  a server that wrote the editor's surface had the same zeros adopted. `WebRealizer` now hands
  components a measurer with no fonts, which answers 0 and counts the questions, the component whose
  own `Build` asked is marked `data-eq-unmeasured`, and hydration draws a marked subtree instead of
  adopting it. The server writes `CodeSurface` (the code, its carets and its input), `/code`
  hydrates whole where one missing child used to send it to a full re-render, and the block's gutter
  is 26px where it was 12.
- **2026-09-23 · The code editor counts what is drawn**: slice 1b of
  [`CODE-EDITOR-PLAN.md`](CODE-EDITOR-PLAN.md) ([#371](https://github.com/eQuantic/equantic-ui/pull/371)).
  The engine counted one column per UTF-16 unit and placed every caret one cell per column, while
  the browser drew a tab to the next eight-column stop and a wide character across two cells: the
  caret stood beside the wrong glyph, and a Backspace on an emoji left half of its surrogate pair.
  One map from a column to its cell (`CodeLineCells`) now serves the caret, the selection, the
  click, the arrows, Backspace and the drawing, which draws a tab as spaces to its stop and a wide
  character in a box two cells wide. Measured in Chromium, the glyph after an ideograph starts at
  the pixel the caret before it stands on. Text elements come from the platform on both sides
  (`StringInfo`, transpiled to `Intl.Segmenter`). The model's remaining defects went with it: Tab,
  Shift+Tab and ⌘/ keep the selection they edit, a closing brace steps back to its block, typing
  over a selection is one undo and a paste is its own, and C# raw strings are one string across
  lines. Found on the way in eqc: the `(string, index)` overloads of the char classifiers tested
  the whole string, and a code point read from a string reached tsc as `number | undefined`. Found
  in review: a char method spliced its argument as a receiver, so over a conditional it read one
  branch, and the bracket match walked to its pair with the caret's step, segmenting every line on
  the way (110 ms a frame on 3000 lines, under one now that it scans). A second review of the model
  found more: ⌘/ over three lines re-coloured only the first, so a line it emptied kept a comment
  longer than itself and Photon's boundary replaced the editor with its failure panel; a `$` after an
  operator was drawn twice, and `@$"""` coloured the rest of the file as a string; ✌🏻 took one cell
  and drew two; a click kept the cell a run of ↓ had aimed at; Tab counted columns, not cells. The
  width table was written by hand, so it is now compared, character by character and on both sides,
  with the SDK's own Bun (`Bun.stringWidth`), which found the web twin reading every astral
  character as one cell: eqc translated `char.IsSurrogatePair(char, char)` as the (string, index)
  overload. A third review found a mark that begins an element taking cells (the voiced sound mark,
  two) and a word step stopping between a letter and its accent: a nonspacing or enclosing mark
  takes none now, read from `CharUnicodeInfo.GetUnicodeCategory`, which eqc translates for the
  first time, and words step over whole elements. The served runtime grew from 143,104 bytes
  gzipped, main's after #330, to 146,004.
- **2026-09-23 · A publish sees the files this build wrote**: editing a component two pages share
  and publishing failed on the first run ([#361](https://github.com/eQuantic/equantic-ui/issues/361)).
  bun names a shared chunk by its content's hash, and the static web assets pipeline registered
  wwwroot's files while the project evaluated, before eqc rewrote the folder, so the renamed
  chunk's old name reached the publish's compression with no file behind it. The same order had the
  build's compression packing the previous build's modules. eqc's folder leaves Content and is
  defined as web assets from what is on disk once its writers have run, through the pipeline's own
  hook for generated assets, and CI edits a shared component and publishes.
- **2026-09-23 · A float is a single where it is produced**: eqc rounded a `float` only at a store,
  arguing from what ECMA-335 permits, and RyuJIT rounds every operation — so a float-returning method
  handed its caller a double and a bar's hit bound differed by one ULP between server and browser
  ([#146](https://github.com/eQuantic/equantic-ui/issues/146)). Every float operation, increment,
  wide-int conversion, constant and hydrated value now rounds where it is born; the numeric table
  answers in single precision for the `float` home and serves `Math`/`MathF` from the same entries,
  a call no model bound included; and `Math.Round` detects a midpoint exactly and honours every
  `MidpointRounding`. A value the browser produces (a scroll offset, a drag's travel, a pointer's
  position) enters C# through the runtime, which now rounds it at each of the five seams C# types
  `float`; `FloatSeamsTests` derives them by reflection and requires a spec for each.
- **2026-09-23 · An integer division refuses what .NET refuses**: `a / b` and `a % b` on integers
  answered `Infinity`, `NaN` or 2147483648 where .NET throws, so a count of zero rendered `Infinity`
  in the browser where the server threw; a long's BigInt threw a `RangeError` of its own for zero and
  answered 2^63 for `long.MinValue / -1` ([#333](https://github.com/eQuantic/equantic-ui/issues/333)).
  A divisor that can be zero, or -1 beside `MinValue`, goes through the runtime's check, the compound
  and lifted forms included; a constant divisor other than 0 and -1 keeps the bare operator.
- **2026-09-23 · A number reads and writes as .NET's**: a double and a float wrote their text through
  JavaScript's `String()`, which keeps fixed notation up to 1e21, spells `1e+21` and drops the sign
  of -0, where .NET writes `1E+17` and `-0` ([#336](https://github.com/eQuantic/equantic-ui/issues/336));
  and a decimal read from text or from `Convert` was a JavaScript number, `parseFloat`'s, with none
  of the methods decimal arithmetic calls next ([#358](https://github.com/eQuantic/equantic-ui/issues/358)).
  The runtime now writes .NET's notation from the shortest digits, reads a number's text by .NET's
  own grammar under the `NumberStyles` a call names, rounds it into a decimal as .NET's parser does,
  and converts a double or a float by the steps of .NET's `DecCalc`; the runtime spec is generated
  from what .NET printed, and the conformance suites run every form on both sides. Reading a number
  says which culture it reads in, as formatting already did: `CultureInfo.InvariantCulture`,
  recognised by the property a provider binds to and not by its name, crosses exactly; no provider
  is EQ2110, and any other is EQ2108, since the browser has no parser for another culture's text.
- **2026-09-24 · A thrown error's frame names its C# statement**: C# mapped member by member in the
  browser, so a frame or a breakpoint anywhere in a body landed on its method's first line
  ([#293](https://github.com/eQuantic/equantic-ui/issues/293)). A statement now carries the C# it
  came from, the statement writer marks the line it lands on, and the source map carries a segment
  per statement. Method and constructor bodies reach the writer as IR instead of text, which is what
  dropped the origins, and eqc's bundling moved into the compiler library as `ModuleBundler`, so a
  smoke test bundles, runs and throws through the same pipeline and reads each frame back to its
  C# line. A line a strategy lowers belongs to the statement that produced it: a pattern switch's
  arm maps to its case, a `using`'s dispose to the `using`, and a `do`'s condition to itself.
- **2026-09-24 · A nullable number keeps null and its type's rule**: a compound assignment, an
  increment and a unary `-`, `~` or `+` on an `int?`, a `float?`, a `byte?` or a `decimal?` reached
  JavaScript's own operator, which reads null as 0, so `x += 1` and `x++` on a null `int?` answered 1
  and `-x` answered -0, and a value met none of its type's rules: a `float?` added doubles, a `byte?`
  never wrapped, a `decimal?` called a method on null
  ([#372](https://github.com/eQuantic/equantic-ui/issues/372)). Each now takes the underlying type's
  rule inside the runtime's lift, the same rule a non-nullable target takes, and a nullable division
  is one case of it. Found on the way: a literal the C# compiler types `long` because no `int` or
  `uint` holds it (`637000000000000000`) was emitted as a plain number, which lost its low digits and
  threw at the first arithmetic with another long. And from the review, for every target: a uint's
  `&`, `|`, `^` and `>>` answered JavaScript's signed 32 bits (`uint.MaxValue & uint.MaxValue` was -1),
  a long's shift threw a TypeError for an int count, kept the bits C# discards and did not mask its
  count, and a checked or explicitly unchecked negation neither threw .NET's message nor wrapped. A
  uint's or a ulong's complement answered a negative number. A step on a dictionary entry whose key
  is missing now throws as .NET does, through the guard compound assignments read with, which closes
  three of the conversion gaps. A decimal remainder is exact and stays a decimal: the runtime's
  Decimal had none, so `%` computed in doubles (`0.3m % 0.1m` was `0.09999999999999998`).
- **2026-09-24 · A value is written as .NET writes it, through the formatter too**: a bool's
  `ToString()` was JavaScript's `false` ([#381](https://github.com/eQuantic/equantic-ui/issues/381));
  `string.Format` took a format provider for its template, which threw `CultureInfo is not defined`
  in the browser ([#377](https://github.com/eQuantic/equantic-ui/issues/377)); and a float that
  reached the formatter printed the double underneath, since a number cannot say it is a single
  ([#378](https://github.com/eQuantic/equantic-ui/issues/378)). `ToString()` on a bool takes the
  concatenation's conversion; `string.Format` binds its arguments by the method and follows the
  formatting culture policy; the compiler tells the formatter a float's kind where it knows it, and
  boxes a float passed to `string.Format` with it. `G`, `R` and a placeholder with no specifier write
  .NET's notation, and a placeholder aligns. From the review: a null provider formats with the current
  culture, as .NET reads it, and a params array passed whole spreads by the form C# bound, so a
  `string[]` or a collection expression is formatted element by element, where it was one value.
  Each value is passed in its parameter's slot and evaluated where it was written, a named argument
  included, and with no model to bind the call a named culture is still known for the provider. An
  invariant conversion writes the invariant culture's date patterns and the generic ¤, where it read
  the reader's.

- **2026-09-24 · The code editor is a component**: slice 1c of
  [`CODE-EDITOR-PLAN.md`](CODE-EDITOR-PLAN.md) ([#375](https://github.com/eQuantic/equantic-ui/pull/375)).
  An IDE holds the editor in a pane, and without a height cap there was no viewport, so every
  keystroke built every line: `Height` (Fill or a fixed height) bounds it now, and it builds what is
  in view. On the web a capped box lays its child out as a column, so `MaxHeight` scrolls (the
  scroller grew to 2827px inside 520), and a scroll view anchors nothing, since the browser's scroll
  anchoring moved the offset whenever the line window swapped rows and slid a revealed match back
  out of view. The find bar is a layer over code that keeps its place in the tree (opening it made
  the surface a new one to every host: the scroll went back to the top and Photon's keyboard pointed
  at nothing), its field takes the keyboard when it appears, Enter walks the matches and keeps the
  field, Escape closes it and gives the keyboard back through a request the model carries and both
  hosts honour (`RequestFocus`, `FocusVersion`), and the app hears a move as a move and an edit as an
  edit. A build draws and measures the lines in view only (the marks, the selection's bands, the
  matches of a search, found once per search, and the widest line, once per document), where a
  select-all with a search on built 8001 boxes a frame over 4000 lines and a scroll step over 50,000
  took 81 ms (3 now). An editor that stops being bounded lets its window go, and on the web a
  viewport is measured once the render is written, and again when it resizes with no render at all:
  a Fill editor in a pane that grew kept the rows it had built for the old height. On the way:
  Photon honoured a field's `Autofocus` once per path for the life of a window and never a code
  surface's, Enter left a field on Photon and stayed on the web (it stays on both), a key an app's
  shortcut took still reached the editor on the web, a code block's corner lay over its whole first
  line, and seven tests asserted nothing when their value was null.

- **2026-09-24 · The code engine diffs two texts**: the engine half of slice 2b of
  [`CODE-EDITOR-PLAN.md`](CODE-EDITOR-PLAN.md) ([#386](https://github.com/eQuantic/equantic-ui/pull/386)).
  `CodeDiffer` answers the lines that changed between two texts and, inside each change, the words:
  Myers' shortest edit script over what is left once the common head and tail are trimmed, so the
  cost follows the change and not the file, and the same algorithm over a change's tokens. Past
  2,000 rounds two ranges are a rewrite, marked whole, counted in rounds rather than by a clock so
  .NET and the web stop at the same point. Its counts are `git diff --minimal`'s own on five files of
  this repository's history, and its twin answers change for change on 400 random pairs. On the way:
  eqc named a method by its name alone, so two overloads reached a twin as one method, JavaScript
  kept the last and a component's parser the first; the build now stops at the second declaration
  and names the first (EQ1007). And white space is .NET's on the web: `char.IsWhiteSpace`, the
  `Trim` family and `IsNullOrWhiteSpace` read one list, where JavaScript's left U+0085 and took
  U+FEFF (the twin's word diff split on it), and a bare `Split()` splits on it instead of into
  characters. The view's design, a row that is not a line, is the plan's ninth section.
- **2026-09-24 · The BCL audit probes every arity**: a static surface was probed by name, so only
  the shortest overload of each member was graded, and a group whose first overload takes an
  `IFormatProvider` or an `IComparer` hid its siblings
  ([#390](https://github.com/eQuantic/equantic-ui/pull/390)). Probed by name and arity, from the first
  overload a probe can write, the baseline gained 59 lines, and each `native` or `eq` one is a claim
  that `BclOverloadConformanceTests` runs on both sides: 161 of its 288 cases failed before the fixes.
  `Convert` reads and writes an integer in a base as .NET does (a port of `ParseNumbers`), the
  `TimeSpan` factories count every component and read a double to the tick, `string.Compare`,
  `CompareOrdinal`, `Equals` with a comparison, `Concat` and a ranged `Join` answer as .NET's,
  `char.IsWhiteSpace` reads the White_Space property, LINQ's `Max` and `Min` order by the type they
  answer, `ToDictionary` refuses a key twice, and `DateOnly`/`TimeOnly.ParseExact` are EQ2004 where
  they threw in the browser. The review found more of the kind, each measured on .NET before it was
  fixed: a dictionary keyed by what a plain object cannot hold (a `DateTime`, a class, an enum with
  aliases) is EQ1004 and a record key is held by value, `GroupBy` and `ToLookup` compare a record or
  a date key by value, a named argument fills its own parameter, a double past 2^53 ticks multiplies
  as .NET's does, an ordinal comparison that ignores case reads a surrogate pair as its code point,
  `Max`/`Min` over a type with no `compareTo` here is EQ1004 where .NET's default comparer throws,
  a LINQ operator called as `Enumerable.Count(source)` is EQ1004 where every strategy but `Max` and
  `Min` read the type as its source, and a record holding NaN equals itself, as a double's `Equals`
  holds it, while a tuple's `==` stays its elements'. Found on the way, each a task: the audit
  grades `eq` without asking whether the member exists (9 lines are a TypeError in the browser),
  overloads of one arity are still one probe (267 more lines by signature), a `Dictionary<int, T>`
  loses insertion order, a decimal constant does not cross, a lone surrogate in a string literal
  is written raw, and the date types' `Add*` round a double to the millisecond.
- **0.2.0-preview.58 released** from `4a330275`: the numeric parity family (#330, #373, #374, #379,
  #383, #389, #390, #391, #403, #405), the code engine in an assembly of its own (#359) with its
  input, model and component slices (#368, #371, #375, #370), and a published app that no longer
  ships its C# in its source maps (#357). *([v0.2.0-preview.58](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.58))*
- **The working agreement lives in the repository** (#410): the Workflow section, one text in
  `CLAUDE.md` and `AGENTS.md` held so by `WorkflowSectionTests`; OpenSpec 1.13.2, pinned by a
  lockfile and validated strictly in CI; and a `SessionStart` hook that gives a cloud container the
  owner's identity, no foreign signature and the pinned .NET SDK, asserted by CI's `session-start` job.

- **2026-09-26 · A record member starts as its declaration says**: a record's field initializer went
  nowhere, and the defaults that crossed were copied as literals into every construction site, so a
  decimal, a long, a float or a `new()` came out as a plain number or as null
  ([#385](https://github.com/eQuantic/equantic-ui/issues/385)). The twin's constructor now writes
  every member's default from its declaration, converted like any expression, and a construction
  that skips a member leaves it to the constructor; a default and a base clause read the primary
  constructor's parameters as its own. From the review: a zero built member by member names a struct
  no syntax of the class does, and every emitter now imports it, and a base clause that computed
  from a parameter read `this` before `super()`. Measured and left to their own issues: an
  initializer's side effect when an object initializer sets its member
  ([#413](https://github.com/eQuantic/equantic-ui/issues/413)), and statics read before C# would have
  zeroed them ([#417](https://github.com/eQuantic/equantic-ui/issues/417)).
- **2026-09-26 · A date's fractional Add* lands on the tick**: the runtime's `DateTime`,
  `DateTimeOffset` and `TimeOnly` added a fractional count through milliseconds and rounded, as
  .NET 6 did, where .NET 7 and later land on the tick, so `AddSeconds(0.00001)` moved nothing and
  `AddMilliseconds(0.5)` a whole millisecond
  ([#422](https://github.com/eQuantic/equantic-ui/issues/422)). The twins port .NET 10's
  `DateTime.AddUnits` now, the whole units and the fraction apart and the fraction truncated
  toward zero, `TimeOnly` takes its one product as .NET 9 and later convert a double, and
  `DateTime.AddMicroseconds`, `DateTimeOffset.AddMilliseconds` and `AddMicroseconds`, which the
  audit graded native and no twin had, exist. An out-of-range count or result throws in .NET's
  words where it built an invalid date. 38 of the 44 conformance cases failed before the port.
  Measured and left to its own issue: `Add(TimeSpan)`, the operators, `AddMonths` and `AddYears`
  at the calendar's edge ([#424](https://github.com/eQuantic/equantic-ui/issues/424)).
- **2026-09-26 · The wiki moves with its pull request**: CI cloned the wiki's master for every run, so
  a pull request that added a diagnostic failed its own docs guard until its rows were published,
  and every other pull request failed the same guard once they were: #386's EQ1007 rows went to
  master early on 2026-09-24 and had to be taken back out, and #418 met the same wall with EQ1008
  ([#406](https://github.com/eQuantic/equantic-ui/issues/406)). `scripts/checkout-wiki.sh` now reads
  the wiki at the branch named like the pull request's own when there is one, and master otherwise,
  failing rather than guessing when the branches cannot be listed; a `wiki-checkout` job runs its
  self-test against a fixture wiki, and the Workflow section says the wiki branch merges into master
  with its pull request. Locally every guard now finds the wiki through one locator, which reads
  `EQ_WIKI_DIR` for a worktree of a pull request's wiki branch (checking a branch out in the shared
  clone had made #354's guards fail on #418's rows), fails when the variable names no wiki, and names
  the directory, branch and commit a failing guard read.
- **2026-09-26 · A class keeps its interface's defaults**: eqc wrote no default interface member
  into the twins of the classes that take one, so `PlainTextLanguage`, which relies on
  `ICodeLanguage.Rules`, had no `rules`, and on 0.2.0-preview.58 every plain-text `CodeBlock` threw
  on `indentWidth` in the browser, which kept the documentation site on .57
  ([#414](https://github.com/eQuantic/equantic-ui/issues/414)). Each default a class takes is now
  written into its twin from the interface's source, in the plain-class, record and component
  emitters, with the implementation C# picks and the types it names imported. An app compiles
  against the SDK's assemblies, where its interfaces have no source, so the runtime carries the
  vocabulary's defaults and an app's theme, language or completion provider delegates to them
  ([#415](https://github.com/eQuantic/equantic-ui/issues/415)): measured on the site, its theme went
  from three warnings on every build to none. An interface from any other compiled assembly has
  neither, and the build refuses the class (EQ1008). From the review: two defaults on one name are
  EQ1007, and so is the same pair along the class chain (a derived field on the name of its base's
  default shadowed it for every call through the interface); a default reaching an interface's static
  is EQ1008, and so is a default indexer, which no twin has a form for
  ([#427](https://github.com/eQuantic/equantic-ui/issues/427)); only the runtime's own assemblies'
  interfaces delegate, whatever namespace another assembly declares; an explicit implementation and
  an event take their member's name in the EQ1007 check; a derived class that lists an interface overriding its base's
  default takes the more specific one; a record with only a base list gets its twin, one named
  without arguments extends its base record, and a record's optional parameters and setters are kept.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-interfaces`).

- **2026-09-26 · List.Remove and a bool from text answer as .NET does**: `list.Remove(item)` assigned
  an index nothing declared, so every call threw `ReferenceError: _idx is not defined` in the
  browser and the documentation site's "you are here" never moved
  ([#400](https://github.com/eQuantic/equantic-ui/issues/400)); `bool.Parse` was a comparison that
  never threw, read a null as the text "null" and kept a trailing NUL, and `bool.TryParse` had no
  translation ([#402](https://github.com/eQuantic/equantic-ui/issues/402)). Both go through the
  runtime now: Remove answers a bool and compares as `EqualityComparer<T>.Default`, and a bool reads
  as `Boolean.TryParse`, with .NET's trimming, its ASCII-only case fold and its exceptions. The
  number reader uses the one white space list, and `Convert.ToBoolean(object)` is left to its family
  ([#401](https://github.com/eQuantic/equantic-ui/issues/401)). From the review: every other
  `Convert.ToBoolean` overload answers by the type C# binds (a false bool was true, and so was `0L`,
  a BigInt here), a tuple in Remove compares element by element as `Contains` compares it, a
  HashSet, a LinkedList, a SortedSet or a dictionary's pair reached through `ICollection<T>` removes
  as it does directly, a pair compared half by half and a nullable tuple and an anonymous type by
  value, a ToBoolean provider is evaluated in the order it is written (another `CultureInfo`
  than the invariant or the current one is EQ2108, having no twin to evaluate), and the BCL
  audit's `(Object)` probes call the object overload instead of the string one beside it.
- **2026-09-26 · A dictionary enumerates as .NET's does**: a `Dictionary<K, V>` with a primitive key
  was a plain object, which listed integer-like keys ascending and handed every key back as a
  string, so `d[3] = 30; d[1] = 10;` enumerated `1,3` where .NET enumerates `3,1`
  ([#435](https://github.com/eQuantic/equantic-ui/issues/435)). Every dictionary is the runtime's
  dictionary class now, which holds its entries by slot as .NET's does (a removed entry's slot is the
  next one reused, the last freed first) and keeps each key in its type, found through a `Map` by
  identity or by `$eq.equals` where the key type's default comparer finds it by value. One strategy
  owns every dictionary, sorted ones included, `ToDictionary` builds the same class and no longer
  refuses a date or a class key, every dictionary field and result revives from the wire with its
  keys in their type, and the DOM escape hatch reads a dictionary or a plain object alike. Three
  paths that threw work: a key the plain path could not hold (a char, a `Guid`, a date), a
  deconstructing `foreach` over a record-keyed or sorted dictionary, and a copy, which was an alias.
  A key whose type does not decide (`object`, an interface, a type parameter, a class) compares by
  the value's own equality, which Copilot's third round found missing: two equal records under
  `object` were two keys. The author's review found that a key added while the pairs are walked was
  visited in turn, so a loop that added as it went never ended: it ends now as .NET's enumerator
  ends it, with an InvalidOperationException. 34 of the 52 conformance cases failed before, and
  the served runtime grew 819 gzip bytes. Measured
  and left to their own issues: integer keys across the JSON wire
  ([#437](https://github.com/eQuantic/equantic-ui/issues/437)), a `HashSet<T>`'s slot reuse
  ([#438](https://github.com/eQuantic/equantic-ui/issues/438)), LINQ over a dictionary's pairs
  ([#439](https://github.com/eQuantic/equantic-ui/issues/439)), `Add` of a key already there
  ([#440](https://github.com/eQuantic/equantic-ui/issues/440)), `string.Join` over bools, enums and
  floats ([#441](https://github.com/eQuantic/equantic-ui/issues/441)), and an enum key, which EqJson
  refuses on the wire ([#442](https://github.com/eQuantic/equantic-ui/issues/442)), and a Guid,
  which keeps the text it was written in ([#459](https://github.com/eQuantic/equantic-ui/issues/459)),
  a nested initializer that replaces a member's collection
  ([#462](https://github.com/eQuantic/equantic-ui/issues/462)), and live `Keys` and `Values` with
  .NET's capacity ([#463](https://github.com/eQuantic/equantic-ui/issues/463)).
- **2026-09-26 · A record's and a struct's members lower as a class's do**: the record and struct
  emitter lowered a method with its own copy of the class emitter's lowering, which handled none of
  an async method, an iterator, or an out or ref parameter
  ([#432](https://github.com/eQuantic/equantic-ui/issues/432)). The first two wrote a module that
  does not parse, and an out or ref value never came back. One lowering now serves every type with
  methods (`MethodLowering`): a record's and a struct's method, operator, conversion and computed
  property go through the class emitter's own, so what the class path learns reaches them too. From
  the review: whether a method is async is asked of its return type's symbol (a method returning
  `TaskItem` was made async by the name), a getter that yields fills its buffer in every emitter, and
  a C# 14 extension member takes the same lowering. The copy's pattern variables and reserved
  parameter names, which this change fixed too, were fixed on main first by #484 and #399 (the
  declarations that still skip `ToJsIdentifier` are
  [#467](https://github.com/eQuantic/equantic-ui/issues/467)). A new conformance class fails 9 of its
  20 cases on main: every async, iterator, out and ref case, and the getter that yields.
- **2026-09-26 · A number prints through its specifier as .NET prints it**: the resx subset admitted
  the `E` specifier and the formatter had no branch for it, so `{0:E2}` passed the build and printed
  `12345` ([#393](https://github.com/eQuantic/equantic-ui/issues/393)). Measured, every specifier
  missed in the same way: .NET writes a double from its exact binary value, a long and a decimal from
  every digit, and rounds a half by the type, and the formatter started from the shortest text with
  one rule. It now formats from the exact decimal expansion (`utils/exact-decimal.ts`), writes `E` as
  .NET does, and rounds an exact half to even for a double and a float and away from zero for a
  decimal and an integer, which the compiler now names where a specifier is written (`FormatKind`,
  `$eq.text.asInteger`). A new conformance class fails all fifteen of its cases on main. Found on the
  way: `decimal`'s constants do not cross ([#444](https://github.com/eQuantic/equantic-ui/issues/444)).
  Found in review ([#445](https://github.com/eQuantic/equantic-ui/pull/445)): `X` wrote a negative int
  as `-1` and now writes it at its type's width, with `B` beside it; a custom picture read its digit
  places alone and is now drawn as .NET draws it (sections, text, percent, exponents); a precision past
  100 digits was cut, and a fraction under `D` printed where .NET throws; es-ES left `1234` ungrouped,
  and sv-SE's minus sign was a hyphen. Left for later: a number's text outside a specifier ignores the
  culture ([#454](https://github.com/eQuantic/equantic-ui/issues/454)), the guesses where a type did not
  travel ([#455](https://github.com/eQuantic/equantic-ui/issues/455)), and EQ2100's subset can widen
  ([#456](https://github.com/eQuantic/equantic-ui/issues/456)).

- **2026-09-26 · The Copilot loop stops on its own**: waiting for Copilot's light review to run dry
  cost about one round per finding (69 findings in 47 rounds on six pull requests, 14 rounds for
  #354). The author now reviews the whole diff before opening a pull request, a finding earns
  another round only when it is a defect, and the loop ends at the first round without one, after
  three rounds in any case. The ruleset no longer reviews on push, so a round is asked for once per
  push of fixes ([#446](https://github.com/eQuantic/equantic-ui/issues/446)).

- **2026-09-26 · A pull request merges against the current main**: the ruleset requires thirteen of
  the CI's jobs, the whole dependency chain since GitHub counts a job skipped for a failed dependency
  as passed, and a head up to date with main. Before it required only a review, so a workflow that
  never ran read mergeable, and two pull requests that each passed alone broke main together (#453)
  ([#287](https://github.com/eQuantic/equantic-ui/issues/287)).
- **2026-09-26 · main's runtime suite is green again**: the interface-defaults fixture pinned
  PhotonTheme's dark code colours from before #354 re-solved the dark palette, and #418 merged after
  #354 without a CI run on a main that had it, so `test-runtime` and the fixture's C# pin failed on
  main. The fixture is regenerated from the palette both sides now carry
  ([#453](https://github.com/eQuantic/equantic-ui/issues/453)).
- **2026-09-26 · A date prints through its specifier as .NET prints it**: a `DateTime`'s own
  `ToString` reached the twin's `toString(pattern)`, which knew custom tokens only, so `d.ToString("D")`
  printed `D`, and a provider crossed as a name no browser defines
  ([#388](https://github.com/eQuantic/equantic-ui/issues/388)). It now goes through the formatter, as a
  number's does, its provider read through `NamedCulture`. Measured on the way, the formatter wrote the
  round-trip and sortable forms from `toISOString()`, UTC, so a page off UTC shifted the hour; it had no
  `R`, `u` or `U`; a custom picture replaced six tokens by text (`d/M/yyyy` printed `d/M/2026`); and with
  no culture in force a date took `Intl`'s en-US presets and the host's names. Each is fixed, the short
  and long date and time strings go the same way, and the cross-pinned fixture now
  carries every date specifier the resx subset admits. From Copilot's first round: a `ToString()` with no
  specifier writes the current culture's `G`, and no time zone moves a value's parts (a spring-forward
  gap turned 02:30 into 03:30). From its second round: a null or empty format is `G` too, and `U`
  reads an hour a fall-back repeats as standard time (01:30 in New York printed 05:30 UTC, where
  .NET prints 06:30). A new conformance class fails all 12 of its cases on main.

- **2026-09-26 · A name the transpiler changes lands on no name its scope holds**: a local function
  was camel-cased onto a local that differed only by case, a module that did not load; a reserved
  word took a trailing underscore that C# can also write; and a component's constructor bound its
  parameters camel-cased while its body read them as written. `LocalFunctionName` owns a local
  function's name, a reserved word takes a `$`, and every declaration and its readers use one
  spelling. 29 of the 32 conformance cases failed on main before it
  ([#465](https://github.com/eQuantic/equantic-ui/issues/465)). #396, #397, #398 and #400 are the
  same question elsewhere, each with an issue of its own.
- **2026-09-26 · An expression variable is declared by its statement, with C#'s scope**: what a
  pattern, an `out var` or a deconstruction declares had four rules. A method declared every `out
  var` at its top, so a closure made in a loop read the last iteration's value (.NET 12, JavaScript
  22) and a recursive local function overwrote its caller's; a getter, a setter, an initializer, a
  record's members and a component's Build declared none; a deconstruction's elements were declared
  by nothing; and plain JavaScript carried `let n: any;`
  ([#466](https://github.com/eQuantic/equantic-ui/issues/466)). One owner,
  `ExpressionVariableScanner`, now answers every statement with the scope Roslyn gives: in front of
  an `if` or an expression statement, or at the top of the switch whose section holds it, inside a
  `foreach` or a `using`, in a `while`'s, a `do`'s or a `for`'s own head for a fresh variable every
  iteration, and in its own arrow for an initializer, each spelled as #399 spells its readers. The
  harness had declared every `out var` itself, which is why none of it showed: 43 of the new class's
  first 47 cases fail on main without that, and neither mode's modules load in the new emission
  test. The author's review found four more before the pull request opened: a section's variable
  assigned by another section, two queries binding one name, a `for` initialized by a
  deconstruction, and a `do`'s condition, each now a case. Found on the way: a static property on a
  plain class was an instance getter (its `field` slot is still an instance one,
  [#483](https://github.com/eQuantic/equantic-ui/issues/483)), plain JavaScript annotated a local
  declared as another type, and a switch's subject is now `$s`, since a local `_s` could land on it
  (a slice of [#397](https://github.com/eQuantic/equantic-ui/issues/397)). Filed: two catch clauses
  do not parse and one ignores its type and filter
  ([#474](https://github.com/eQuantic/equantic-ui/issues/474)), a lock drops its expression
  ([#475](https://github.com/eQuantic/equantic-ui/issues/475)), a for's own variable is one per
  iteration ([#476](https://github.com/eQuantic/equantic-ui/issues/476)), `fs[0]()` reads off
  `this` ([#477](https://github.com/eQuantic/equantic-ui/issues/477)), `new object()` names no class
  ([#478](https://github.com/eQuantic/equantic-ui/issues/478)), a base written with its namespace is
  extended as written ([#479](https://github.com/eQuantic/equantic-ui/issues/479)), and a bare type
  pattern never matches ([#482](https://github.com/eQuantic/equantic-ui/issues/482)). Proposed and
  archived through OpenSpec (`openspec/specs/transpiler-expression-variables`).
- **2026-09-27 · The code diff view**: the view half of slice 2b of
  [`CODE-EDITOR-PLAN.md`](CODE-EDITOR-PLAN.md) ([#420](https://github.com/eQuantic/equantic-ui/issues/420), [#412](https://github.com/eQuantic/equantic-ui/pull/412)).
  `CodeDiff` draws two texts, or one file of a patch, side by side (the sides level at every change)
  or inline (the removed lines between the lines that replaced them), washes a changed line and
  marks its changed words, folds an unchanged run into a row that opens on a press, steps through
  the changes with F7 and the toolbar, and edits the modified side, compared again after every edit.
  Under it the engine maps a view's lines to rows (`CodeRows`), `CodeDiffLayout` lays out each side
  and `CodePatch` reads a unified diff, and `CodeBlock` draws the rows. On the way, eqc's twins of
  this code were the first to cross an array of a union, a tuple return, a local starting null and a
  function-typed parameter, and each crossed wrong (a negative declared default did too, and
  [#409](https://github.com/eQuantic/equantic-ui/pull/409), above, settled it first); an extended
  property pattern read `changes.Count`, which is undefined; a button drawn in a code surface never
  heard its click on the web; a `Shortcut` answered for the whole page, so F7 in one diff stepped
  another, and `FocusScoped` now makes a chord the subtree's own (FLUTTER-PARITY said SAME, and it
  was not); and a Mac's function keys reached the host as the characters they type. The author's
  review found six more, each fixed: a local annotated in the plain JavaScript the design host
  inlines, a zero-context patch's gaps, F7 stuck past a removed end, the focus a fold's press
  dropped on the web, a patch line's bare carriage return, and a tuple's enum named as in C#; the
  find bar's Escape, still page-wide, is [#457](https://github.com/eQuantic/equantic-ui/issues/457).
- **0.2.0-preview.59 released** from `e83e07fa`: the code diff view (#412) over the engine's line and
  word diffs (#386), the number specifiers printed as .NET prints them (#445) beside List.Remove, a
  bool from text (#421), a date's fractional Add* (#426), a record member's starting value (#409),
  a class's default interface members (#418) and an expression variable's scope (#484), names the
  transpiler changes kept off the names a scope holds (#399), and the working agreement in the
  repository (#411, #431, #448). *([v0.2.0-preview.59](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.59))*
- **2026-09-27 · A lambda's block maps statement by statement**: since #382 every statement of a
  member's body mapped to its own line, but a lambda's block reached the writer as text, laid out
  where the lambda was converted, and its statements' marks were dropped with it
  ([#384](https://github.com/eQuantic/equantic-ui/issues/384)). No line inside a lambda's block had a
  segment, so a breakpoint there bound nowhere and a frame read as the line that holds the lambda.
  A block arrow is its own node now (`JsArrowBlock`), its block the statement IR laid out where the
  lambda stands, so the text is what it was, and the expression writer composes every node's marks
  through the builder it shares with the statement writer. The author's review found the change's own
  regression, fixed before it opened: what followed a block on its closing line read as the block's
  last statement, where main read it as the statement, and now the statement takes the line back. The
  review also found a braced body losing its origin to the `if` around it, retired `JsConstArrow` for a
  `const` bound to a block arrow, and moved List's own methods and collection expressions to the IR,
  both off the text baseline. Of the 13 lambda lines `StatementSourceMapTests` reads, none had a
  segment on main. `LambdaStatementMapTests` now counts the shared components' lambda statements with
  no segment against a baseline that may only shrink: 59, where main has 79 for the same sources, the
  rest inside expression-bodied members and object creations
  ([#492](https://github.com/eQuantic/equantic-ui/issues/492)). Filed: a body with an `out` or `ref`
  parameter is wrapped as text ([#487](https://github.com/eQuantic/equantic-ui/issues/487)), List's
  `Sort`, `RemoveAll`, `BinarySearch`, `CopyTo`, `Find` and `FindIndex` answer as a JavaScript array
  does ([#488](https://github.com/eQuantic/equantic-ui/issues/488)), a default interface member maps
  its lines into the implementing class's file
  ([#490](https://github.com/eQuantic/equantic-ui/issues/490)), and a string holding U+2028 or U+2029
  shifts the map's later lines ([#491](https://github.com/eQuantic/equantic-ui/issues/491)). Proposed
  and archived through OpenSpec (`openspec/specs/transpiler-source-maps`).
- **2026-10-01 · A radio, a tab, a menu item, an option and a destination are themselves on Photon**:
  the native semantics walk knew three of the nine pressable roles and sent the rest to
  `_ => Button`, so VoiceOver and TalkBack announced all five as buttons where the web said `radio`,
  `tab`, `menuitem`, `option` and `aria-current`
  ([#338](https://github.com/eQuantic/equantic-ui/issues/338)). `SemanticRole` gains the five,
  appended at 12 to 16, and the walk's switch has no default arm, so an appended pressable role fails
  the build. `NativeRole` speaks each in the platform's own words, AppKit's and Android's from the
  W3C Core-AAM for the same ARIA role, with an `AppKitSubrole` column for the tab's `AXTabButton`;
  an option is `AXMenuItem` rather than Core-AAM's `AXStaticText`, and a destination keeps a
  button's words, since a `ListItem` is one only while it is the current row. A radio carries its
  check, as `aria-checked` does, which UIKit hears as Selected rather than as a toggle's value, the
  review's find, in a `UIKitCheckAsSelected` column. Building the macOS elements in a test found the bridge reaching its
  classes through `objc_getClass`, which answers nil where no window has loaded AppKit, and hung;
  it goes through `AppKit.Class` now, and `AppKitAccessibilityTests` reads each role and subrole
  back from AppKit. The handoff's `native-roles` request is partial: a combobox trigger and a dialog
  ([#501](https://github.com/eQuantic/equantic-ui/issues/501)). Measured on the way: a `Tabs` and a
  `RadioGroup` reach every bridge as an unnamed slider
  ([#500](https://github.com/eQuantic/equantic-ui/issues/500)), and no item says where it sits in
  its set ([#502](https://github.com/eQuantic/equantic-ui/issues/502)). Proposed and archived
  through OpenSpec (`openspec/specs/native-accessibility`).
- **2026-10-03 · The build derives the hydration contract**: the server named a component's values
  after the fields the C# compiler synthesizes, so an auto-property and a captured primary-constructor
  parameter drew on the server and vanished on hydration
  ([#509](https://github.com/eQuantic/equantic-ui/issues/509)), and a service registered as a class
  crossed whole into the HTML of a page that prefetched, while the browser, which builds a page without
  it, drew the other branch ([#510](https://github.com/eQuantic/equantic-ui/issues/510)). The source
  generator now writes a hydration manifest, the server writes each payload from it and eqc each
  twin's adoption: every value under the twin's name, and a value from the container as its
  projection, what the browser-side code reads of it, worked out from the bound tree of what the twin
  runs. A use the projection cannot follow fails the build with EQ2114, and the container has the last
  word on a value written whole. `HydrationCrossingTests` renders pages on the server and draws their
  twins in the embedded Bun on the payloads the server wrote, and the dashboard sample's Server data
  and Identity screens were measured in a browser against main. Filed on the way: two pages of one
  simple name share one entry of the page index
  ([#514](https://github.com/eQuantic/equantic-ui/issues/514)). Proposed and archived through OpenSpec
  (`openspec/specs/hydration-contract`).
- **2026-10-03 · The transpiler reads a name by its symbol**: a base written with its namespace, an
  alias or `global::` was copied into the module as written, a name nothing there defines, so the
  module failed when it loaded ([#479](https://github.com/eQuantic/equantic-ui/issues/479)); and a .NET
  member reached bare through `using static` fell to the rule for an app's own statics, so `NaN` read
  `Double.naN`, `Join` called `String.join` and `Round` sent a half up where .NET sends it to even
  ([#485](https://github.com/eQuantic/equantic-ui/issues/485)); and a type's own `Count` was read as an
  array's `length` unless the app declared the type, so a library's domain model counted `undefined`
  ([#517](https://github.com/eQuantic/equantic-ui/issues/517)). A base is named after its twin from its
  symbol, a bare member goes through the translation its qualified spelling reaches, or fails the
  build with EQ2004, and a `Count` is spelled by the receiver's symbol. `UsingStaticConformanceTests`
  executes each case on both sides. Proposed and
  archived through OpenSpec (`openspec/specs/transpiler-names`, `openspec/specs/transpiler-bcl`).
- **2026-10-03 · Patterns, locks, loops and deconstruction run as C# runs them**: a type pattern with
  nothing bound tested false and a long was never one
  ([#482](https://github.com/eQuantic/equantic-ui/issues/482)), `x is Limits.Max` was a null check
  ([#451](https://github.com/eQuantic/equantic-ui/issues/451)), a lock's expression ran nowhere
  ([#475](https://github.com/eQuantic/equantic-ui/issues/475)), `new object()` named a class JavaScript
  does not have ([#478](https://github.com/eQuantic/equantic-ui/issues/478)), a for loop gave each
  iteration its own variable ([#476](https://github.com/eQuantic/equantic-ui/issues/476)), a delegate
  called from a list was read off `this` ([#477](https://github.com/eQuantic/equantic-ui/issues/477)),
  a record deconstructed into existing variables was array destructuring
  ([#486](https://github.com/eQuantic/equantic-ui/issues/486)), and a static `field` store lived on the
  instance or, in a record, nowhere ([#483](https://github.com/eQuantic/equantic-ui/issues/483)). Each
  is a conformance case on both sides that failed against main. The local review found the first cut
  short, and widened it: every deconstruction, declared, assigned or in a `foreach`, nested or through
  a struct's own `Deconstruct`, goes through one lowering read from the bound tree; a long constant
  is a BigInt, and a constant in a pattern is tested by its value (a decimal, a NaN, a null); a char
  is one code unit; a static store starts as its initializer; and a local function's `out` reaches
  its caller ([#541](https://github.com/eQuantic/equantic-ui/issues/541)). Copilot's third round found
  four more, each fixed and run on both sides: a deconstruction's targets are evaluated before its
  value, a for loop's head of expressions is one variable for the loop, `new object() { }` is an
  object, and a property of an enum type starts as its zero member. A deconstruction into an
  indexer or a wider type is left to [#542](https://github.com/eQuantic/equantic-ui/issues/542).
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-statements`,
  `transpiler-expressions`, `transpiler-records`).
- **2026-10-03 · A route's title reaches the document**: `[Page(Title = …)]` applied only when the
  page's metadata had no title, which the app's default always filled, so no page ever got it, and a
  client navigation answered with the app's title over the one the router had set
  ([#416](https://github.com/eQuantic/equantic-ui/issues/416)); the client's configuration quoted its
  strings by hand, so a title holding a line break stopped the client of every page
  ([#526](https://github.com/eQuantic/equantic-ui/issues/526)). Each route hands its declaration to
  both doors, one builder writes a document's metadata (the app's, the route's, then the page's own),
  a navigation replaces the head's metadata as a marked set, a page answering with a status of its
  own (a 404 through `IHandleStatus`) still hands a navigation its marked payload, and the
  configuration is serialized as JSON. `PageTitleTests` runs both doors, and the dashboard
  sample's titles were measured in a browser against main. Proposed and archived through OpenSpec
  (`openspec/specs/document-metadata`).
- **2026-10-03 · A run that links follows the language**: a `TextRun` with a `Destination` lowered to
  an anchor holding the destination as written, on both producers, so with language prefixes on a run
  to `/terms` on a Portuguese page led to the English one, and a Markdown page's internal links did
  the same; it carried no `data-prefetch` either
  ([#505](https://github.com/eQuantic/equantic-ui/issues/505)). It lowers as a `Link` does now, and
  one rule decides what warms on hover for both, which no longer marks a protocol-relative URL. The
  component parity fixture lowers both under `pt-BR` on each side and compares them. Proposed and
  archived through OpenSpec (`openspec/specs/links`).
- **2026-10-03 · A value reaches the browser as its code reads it**: `Color` is the one vocabulary
  value type the browser holds as plain data, and eqc emitted its instance members as methods of the
  value, so `Color.FromRgb(…).WithOpacity(0.8f)` rendered on the server and threw once the page
  hydrated, its text read `[object Object]`, and `new Color(…)` was recognized by its name, building an
  app's own `Color` as the vocabulary's ([#494](https://github.com/eQuantic/equantic-ui/issues/494)).
  `[TwinIsData]` says so by symbol now, every member lowers to the runtime's companion and the text to
  the record text .NET writes. A `HashSet`, and the runtime's sorted set, queue, stack and linked
  list, crossed hydration as the array the server writes
  ([#516](https://github.com/eQuantic/equantic-ui/issues/516)): each is rebuilt as its class, a stack
  with its top coming off first, a server value's projection takes a set of scalars whole, and a set
  or a dictionary the browser's copy would answer differently, by a comparer of its own or an equality
  nothing can read, stays out of the page, the rest of a projected value still crossing. Every sorted
  collection the browser built or rebuilt ordered by `<`, so strings ignored the culture and decimals
  compared their text: one table (`ValueOrdering`, `utils/ordering.ts`) now names how a type orders,
  an enum by its value included, read by `Max`/`Min`, by every sorted collection eqc builds and by
  every one a hydration rebuilds, and a queue or a stack finds a member by value. On
  the way, a property pattern counted a set or a runtime collection as an array, and a `SortedSet`
  dropped its collection initializer. `VocabularyValueConformanceTests` executes every member of every type
  `[TwinIsData]` marks on both sides and checks each vocabulary value type's export against the
  attribute, which found `Curve` in two shapes
  ([#518](https://github.com/eQuantic/equantic-ui/issues/518)); the dashboard sample's Colors screen
  was measured in a browser against main. Filed on the way: `GetHashCode` has no lowering
  ([#519](https://github.com/eQuantic/equantic-ui/issues/519)), and a `HashSet` finds a date, a
  decimal or a record by reference ([#531](https://github.com/eQuantic/equantic-ui/issues/531)). The
  `SortedSet` initializer half of [#434](https://github.com/eQuantic/equantic-ui/issues/434) is fixed
  here, and its LINQ half stays open. Proposed
  and archived through OpenSpec (`openspec/specs/transpiler-vocabulary-values`,
  `openspec/specs/hydration-contract`, `openspec/specs/transpiler-bcl`).
- **2026-10-03 · A string or a char keeps its value in its module**: eqc wrote C# string and char
  values in spellings that lost them ([#520](https://github.com/eQuantic/equantic-ui/issues/520)).
  A surrogate that is not half of a pair has no UTF-8 encoding, so a page holding `"x\uD83D"` stopped
  the dashboard sample's build with `EQ0001: Compilation crash`, naming no file; a char literal
  crossed in its C# spelling, so `'\a'` and `'\e'` were `'a'` and `'e'` and `'\x1'` a syntax error;
  and `$"{date:dd 'de' MMMM}"` closed its own quotes and Bun refused the module. One writer,
  `JsStringLiteral`, now spells every string the transpiler writes from a value, a template's text,
  an interpolation's format, a skipped parameter's default, a resource lookup and `nameof` among
  them, escaping each code unit that does not show as itself, and a char literal and `nameof` are
  their value. The review found a raw interpolated string's doubled braces collapsed
  (`$$$"""a{{b}}"""` was `a{b}`), a UTF-8 literal spliced into the module as C# (refused with EQ1004
  now), and the C# 13 escape's test reading ESC culture-aware, which finds a control at position 0
  of anything. 31 of the 41 conformance cases fail on main, and a frame thrown after an interpolated
  string holding U+2028 leads to its own line, where main led it two lines down
  ([#491](https://github.com/eQuantic/equantic-ui/issues/491)). Filed on the way: a constant written
  outside a literal loses its type's representation
  ([#523](https://github.com/eQuantic/equantic-ui/issues/523)), a string read as a sequence is
  treated as an array ([#524](https://github.com/eQuantic/equantic-ui/issues/524)), a control in a
  C# file makes its source map invalid JSON
  ([#525](https://github.com/eQuantic/equantic-ui/issues/525)), and a page title holding a line break
  stops the client of every page ([#526](https://github.com/eQuantic/equantic-ui/issues/526)).
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-expressions`,
  `openspec/specs/transpiler-source-maps`).
- **2026-10-03 · A value hashes as it equals**: `x.GetHashCode()` was a call of a `getHashCode` nothing
  defines, for a string, a number and a record alike, and threw in the browser, and `HashCode.Combine`
  named a class nothing defines ([#519](https://github.com/eQuantic/equantic-ui/issues/519)). The
  runtime's hash (`$eq.hash`) agrees with `$eq.equals` case by case, so values `Equals` finds equal
  hash equal, a decimal of any scale and a date by its ticks included; a record's and a struct's
  twin carry a `getHashCode` written from the members their `equals` reads, a type that overrides
  `GetHashCode` answers its own, and a class that does not is hashed by its identity. .NET's own
  numbers are not stable across processes, so the browser keeps the contract and never the server's
  number. A Guid made from text is its canonical text, the lowercase `D` format, so two spellings
  of one Guid are one value to `==`, a dictionary and a set
  ([#459](https://github.com/eQuantic/equantic-ui/issues/459)), and a date leaving the calendar is
  refused in .NET's words, the operators naming their own parameter, where the twin built the invalid
  date without a word and `d -= span` subtracted two objects into NaN
  ([#424](https://github.com/eQuantic/equantic-ui/issues/424)). The hash strategy was written and not
  registered, and the conformance suite caught it: `StrategyRegistrationTests` now fails for any
  strategy the converter does not register. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-10-03 · A string's own search compares as .NET does**: a string's methods that take a
  `StringComparison` read it from its spelling and lower-cased both sides
  ([#528](https://github.com/eQuantic/equantic-ui/issues/528)): the Kelvin sign matched a k under
  `OrdinalIgnoreCase`, a comparison held in a variable was dropped, `Replace` dropped its own and
  read `$&` in its replacement as a pattern, a start past the end clamped where .NET throws, and a
  sort written with `CompareTo` put every capital first. They now reach the runtime's `$eq.text`,
  chosen by the bound method and handed the comparison as the value it is: an ordinal search that
  ignores case ports .NET 10's `Ordinal` and `OrdinalCasing`, a start and a count are checked in
  .NET's words, `CompareTo` is the current culture's comparison, and a search by a culture
  comparison, which the browser has no form for, fails the build with EQ1004, or throws when the
  comparison arrives in a variable. On the way, an overload taking a `CultureInfo` slipped through:
  its parameter is `CultureInfo?`, and the type check compared a display name that carries the
  annotation, so `IsNamed` now reads a name without it. The components' pins also showed every call
  with a range bound in an arrow function to keep C#'s order, so the runtime now takes the arguments
  in the order C# writes them. Copilot's review found the comparison read from the last argument
  written, so a named start was refused as a culture comparison, and a conditional refused for the
  culture member it spells, though it is no constant. Its second round found an argument that awaits
  behind a null-conditional call that goes to a helper, wrapped in an arrow that was not async, so
  the module did not parse (`s?.Substring(await f())` too, on main); and its third, that the async
  arrow which first fixed it suspended where C# does not and handed back the result of a task the
  call returned. A local, a parameter or `this` is now guarded by a conditional with no function
  around the tail, and any other receiver refuses a tail that awaits, until a lowering binds it in
  the enclosing function ([#539](https://github.com/eQuantic/equantic-ui/issues/539)). 28 of the 48
  conformance cases fail on main, and the dashboard sample's payment filter, code editor, Markdown,
  Mermaid and diff pages were checked in a browser. Filed on the way: the overloads without a
  comparison search by the current culture in .NET
  ([#532](https://github.com/eQuantic/equantic-ui/issues/532)), a culture comparison that ignores
  case equates widths and kana types .NET keeps apart
  ([#533](https://github.com/eQuantic/equantic-ui/issues/533)), and a char search with a start
  clamps and drops its count ([#534](https://github.com/eQuantic/equantic-ui/issues/534)). Proposed
  and archived through OpenSpec (`openspec/specs/transpiler-bcl`).
- **2026-10-03 · A tab bar, a radio group, a combobox and a dialog are themselves on Photon**: the
  semantics walk announced every `Adjustable` as a slider, so a `Tabs` and a `RadioGroup` reached
  VoiceOver and TalkBack as one unnamed slider and their tabs and radios were never read
  ([#500](https://github.com/eQuantic/equantic-ui/issues/500)); a `Select`'s field reached them as a
  button that expands and an open modal layer as a plain group, where the web says `combobox` and
  `dialog` ([#501](https://github.com/eQuantic/equantic-ui/issues/501)). `SemanticRole` gains
  `TabBar`, `RadioGroup`, `ComboBox`, `Dialog` and `AlertDialog`, appended at 17 to 21 in Flutter's
  words. A tab strip and a radio group are containers a reader walks into, each tab and radio a stop
  with its state, while the bar stays the keyboard's one stop; the pressable a listbox panel hangs
  from is the combobox, the web's rule; an open modal layer is a dialog, or an alert dialog when it
  interrupts. `NativeRole` takes Core-AAM's words for the containers and the dialogs, and gives the
  select-only combobox each platform's drop-down, `AXPopUpButton` and `Spinner`, rather than
  Core-AAM's editable pair. Found on the way and fixed: the layer Photon opens for an anchored panel
  was modal by default, so an unnamed group stood in front of every open menu and select, and would
  have read as a dialog; it is one now only for the date picker's calendar. AppKit's own description
  of the dialog's `AXGroup` is "group", read back from AppKit, so the subrole is what says dialog.
  `AnnouncementParityTests` compares the web's ARIA and the native tree for these components, a
  slice of [#339](https://github.com/eQuantic/equantic-ui/issues/339), and `AppKitAccessibilityTests`
  reads the elements of real components back from AppKit. The handoff's `native-roles` request is
  shipped. Position in a set is still [#502](https://github.com/eQuantic/equantic-ui/issues/502).
  Proposed and archived through OpenSpec (`openspec/specs/native-accessibility`).
- **2026-10-03 · An enum reads as .NET reads it**: an enum has no object of its own in the browser,
  a member being held as its camelCase name and a `[Flags]` one as its number, and every place that
  turned that back into what .NET answers did it on its own, or not at all. A flags enum's
  `ToString()` answered null and a nullable enum's printed the camelCase name
  ([#452](https://github.com/eQuantic/equantic-ui/issues/452)), `"," + rank` wrote `,undefined`
  ([#535](https://github.com/eQuantic/equantic-ui/issues/535)), the statics of `Enum` named an object
  no module declares and threw ([#480](https://github.com/eQuantic/equantic-ui/issues/480)), and a
  dictionary keyed by an enum was refused by EqJson both ways
  ([#442](https://github.com/eQuantic/equantic-ui/issues/442)). The runtime's enum functions
  (`$eq.enums`) read the enum's shape, which eqc writes at the call from one member table
  (`EnumShape`), the one the casts, the arithmetic and the ordering read too. The review found the
  formats ignored (`ToString("D")` wrote the name), `IsDefined` over an `object`, the `TryParse` that
  takes a `Type` leaving the default where .NET leaves null, a cast from an `object` holding the enum
  answering undefined, a value no member names printing `undefined`, and an unknown name read as the
  enum's first member, each fixed and run on both sides. Filed on the way: an enum's table is built
  at every call instead of once per module ([#547](https://github.com/eQuantic/equantic-ui/issues/547)).
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-bcl`).
- **2026-10-03 · A test compilation shares its references**: the suites turned the .NET framework into
  new metadata references for every compilation they created, and `MetadataReference.CreateFromFile`
  copies an assembly into native memory the GC does not count, so one test host held tens of
  gigabytes ([#481](https://github.com/eQuantic/equantic-ui/issues/481)). One owner,
  `tests/Shared/TestReferences.cs`, keeps one reference per assembly for the process, and a guard
  fails on a `CreateFromFile` anywhere else under `tests/`. Measured with a sampler reading every test
  host once a second, each suite alone: the compiler suite's peak went from 25 to 35 GB to 6.1 GB and
  its run from 20 to 47 seconds to 4, the conformance suite's from 34 GB to 5.6 GB, and the web
  suite's from 3 to 5 GB to 1.2 GB. Under load, with the conformance suite alongside, 12 runs of the
  compiler suite in a row completed, where one on a branch without the change aborted the same day
  ([#473](https://github.com/eQuantic/equantic-ui/issues/473)).
- **2026-10-03 · LINQ reads any sequence**: every operator was an array method on its receiver as
  converted, so a `HashSet`, the runtime's sorted set, queue, stack and linked list, and a sorted
  dictionary or list threw on their first one, `queue.First()` called a `first` the queue does not have
  ([#434](https://github.com/eQuantic/equantic-ui/issues/434)), a dictionary read as its pairs met the
  same templates ([#439](https://github.com/eQuantic/equantic-ui/issues/439)), and a string read as a
  sequence threw on `Count`, `Where` and `Select`, was iterated by code point by `foreach` and
  `ToCharArray`, could not be built from chars, and refused `Count(char.IsDigit)`
  ([#524](https://github.com/eQuantic/equantic-ui/issues/524)). One place reads an operator's source
  (`LinqSource`, `$eq.linq.seq`), `ToList` and `ToArray` always copy, and the queue and the stack
  enumerate in .NET's order. The local review found the copy trusting operators that hand their source
  back (`Cast`, `DefaultIfEmpty`) and a read-only face hiding a list, and both copy now. Each is a
  conformance case on both sides that failed against main. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-sequences`).
- **2026-10-04 · A class and a record are built as C# builds them**: a plain class that declared no
  member got no module while its users imported one ([#423](https://github.com/eQuantic/equantic-ui/issues/423)),
  a record that declared only methods got no twin ([#428](https://github.com/eQuantic/equantic-ui/issues/428)),
  an instance indexer reached no twin and `grid[3]` read a property named "3"
  ([#427](https://github.com/eQuantic/equantic-ui/issues/427)), and a positional record that declared
  its own property for a parameter emitted it twice and did not load
  ([#546](https://github.com/eQuantic/equantic-ui/issues/546)). The twin's constructor took one
  argument per member with each initializer as its default, so an object initializer skipped the
  initializer of the member it set, a `with` ran them again and an explicit constructor's body never
  ran ([#413](https://github.com/eQuantic/equantic-ui/issues/413)); a nested collection initializer
  replaced the member's collection ([#462](https://github.com/eQuantic/equantic-ui/issues/462)); and
  statics were defined where declared, so `A = B + 1` above `B = 2` answered NaN
  ([#417](https://github.com/eQuantic/equantic-ui/issues/417)). The twin's constructor is now a branch
  per C# constructor on how many arguments arrive, one with a body of its own and one that chains
  alike, and a count two of them share is refused (EQ1009); the object initializer is applied once it
  returns, its parts the arguments of the function that applies it, so an `await` in one still parses;
  a `with` is a copy, a record's equality and text are .NET's, an indexer is the twin's `item` and
  `setItem`, and a type's statics are one initializer that starts them at their zero and runs them in
  order on first use, before any static member of a type with a static constructor is used, in the
  record, class and component emitters alike. One predicate decides a plain class's module for the
  parser and the resolver, by the chain of bases. Each is a conformance case on both sides that failed
  against main, the class cases through the module graph an app's build writes. Proposed and archived
  through OpenSpec (`openspec/specs/transpiler-records`, `openspec/specs/transpiler-interfaces`). Its review, at max effort before the pull request (eleven finders, verifiers and a sweep, every
  finding measured on both sides with a probe over the real conformance harness), found twenty-odd
  defects in the new emission, seven of them regressions against main, all fixed in the same pull
  request with a case that failed before: a refused class's simple name vetoed a component's import,
  and the resolver judged an interface or a library's base by its name; a record or a struct marked
  [ServerOnly] got a twin; a static constructor ran inside its type initializer's block (an early return
  threw, a local named `slots` did not parse, a throw left the type half-initialized, a static event did
  not start it), a constant-valued static read a later constant as NaN, statics initialized every field
  before every property, and a component's static constructor ran per instance; a struct's zero ran its
  constructor, its static constructor or an all-optional alternate, and a generic struct's was undefined;
  a constructor's arguments landed by written position in `new`, `: this(…)`, `: base(…)` and a base
  clause (BoundArguments places them as the bound tree binds them), an alternate bound its parameters as
  constants, and generated locals met members' names; an indexer's keys landed by written position, its
  assignment answered the setter's own value, `^n`, a step on an enum and a deconstruction into an
  indexer bypassed it or did not parse (one place every writer takes now); EQ1007 misjudged an indexer's
  names, and refuses two members of a record or a struct on one name; a nested initializer's extension
  Add, an ICollection member's Add and one under `?.` went wrong; a record printed an override twice and
  dropped a non-public getter; a copy constructor was refused with EQ1009; `this =` in a struct and a
  `with` on a plain struct or the code engine's records did not work. What predates the batch is filed:
  [#582](https://github.com/eQuantic/equantic-ui/issues/582) to [#587](https://github.com/eQuantic/equantic-ui/issues/587),
  [#589](https://github.com/eQuantic/equantic-ui/issues/589), [#591](https://github.com/eQuantic/equantic-ui/issues/591) and
  [#592](https://github.com/eQuantic/equantic-ui/issues/592), and so is one consequence of it,
  [#590](https://github.com/eQuantic/equantic-ui/issues/590): a hydrated record has none of the private fields its
  equality now compares. Copilot's first review found two more, fixed in the same pull request: an
  initializer applied every element after evaluating all their parts, where C# applies each before
  evaluating the next, and a record over a `[ServerOnly]` record got a twin. Its second found three: a
  lone empty partial class, record or struct got no module or twin, eleven named arguments out of
  their order ran in the signature's, and a nested initializer read its member after the element's
  parts, so the initializer is now a sequence over a temporary of its function, which
  [#588](https://github.com/eQuantic/equantic-ui/pull/588) brought. Its third found two: a field-like event's
  delegate was no state of a record's equality, and a generic struct's zero held its open type
  parameter's default (`default(Pair<int>).First` was null), so `$zero` takes each type argument's zero.
- **2026-10-04 · The compiler suite's aborts are gone**: under load its test host crashed in 2 of 6
  runs on macOS arm64, and `dotnet test` still printed `Passed!` with the count that ran
  ([#473](https://github.com/eQuantic/equantic-ui/issues/473)). Measured after #481 cut the suite's own
  test host from 29 GB to about 6 GB: 27 runs on main, 12 of them beside a full conformance run and
  seven of those beside two or three other test hosts, all exit 0 with Total 1439. No runtime setting
  is called for, and nothing under `scripts/` or `.github/` reads the `Passed!` line.
- **2026-10-04 · Two pages of one name each serve their own route**: the server held its pages by their
  simple name, so of two `Dashboard` pages in two namespaces the one registered last answered at both
  routes, with no error ([#514](https://github.com/eQuantic/equantic-ui/issues/514)). Each endpoint
  carries its page's type to the shell, the navigation state and the SSR, and the rendering service
  holds its pages by type: `IServerRenderingService` takes a `Type` where it took a name, a break.
  `SameNamedPagesTests` serves both over the real pipeline, and the shop's route rendered the admin's
  page against main. Recorded in `openspec/specs/page-routes`.
- **2026-10-04 · A source map keeps every line it came from**: three carriers still wrote what they
  held as text before any writer saw it, so none of their statements had a segment of its own: the
  arrow a body with an `out` or `ref` parameter runs in
  ([#487](https://github.com/eQuantic/equantic-ui/issues/487)), a member's expression body, and an
  object creation, initializer or anonymous object
  ([#492](https://github.com/eQuantic/equantic-ui/issues/492)), every line of a lambda's block they
  held included. The wrapper is IR, built once for a method, a lambda and a local function, its own
  lines the declaration's, and an iterator's buffer with it; an expression body takes the concise
  body's one lowering; a creation and an object literal are nodes of their own (`JsNew`, `JsObject`),
  and the three strategies leave the text baseline (81 to 78). The shared components' lambda
  statements with no line of their own went from 59 to 0. A class that takes the default its interface
  supplies wrote the default's lines into the class's file, at lines that file does not have
  ([#490](https://github.com/eQuantic/equantic-ui/issues/490)): each mapping carries its tree now, and
  the map names every file, each with its own text. The map escaped five characters by hand and the
  JSON writer behind the web manifest and the asset catalog three, so a form feed in a C# comment or a
  tab in an app's name made a file no JSON reader opens
  ([#525](https://github.com/eQuantic/equantic-ui/issues/525)): every JSON the build lays out goes
  through `JsonWriter`, whose escape is System.Text.Json's, and both maps through one map writer on top
  of it. Each case failed on main, the frames read through the composed map of a Bun bundle among
  them. The review found the iterator's buffer left out of the declaration's lines, its two lines
  mapped to nothing, and they map to the declaration now. Merged after #561, the out parameter's
  wrapper leaves the functions the lowerings write by hand, the part of
  [#539](https://github.com/eQuantic/equantic-ui/issues/539) it named, and so does one of the
  creation's. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-source-maps`, `openspec/specs/generated-files`).
- **2026-10-04 · A deconstruction writes each part as C# does**: a deconstruction was destructuring,
  which writes each part straight into its target, so a dictionary's entry as a target wrote its read,
  a SyntaxError that cost the module, and an int part into a long stayed a number, which the next long
  arithmetic refused, in an assignment, a declaration and a loop alike
  ([#542](https://github.com/eQuantic/equantic-ui/issues/542)). Each part is converted to its target's
  type as the bound tree's `DeconstructionInfo` says, and written by what its target is, an entry
  through its class. Each is a conformance case on both sides that failed against main. Proposed and
  archived through OpenSpec (`openspec/specs/transpiler-records`).
- **2026-10-04 · A find bar's Escape closes its own editor's bar**: the code editor's Escape was a
  page-wide chord mounted with the find bar, so with two bars open it closed the one mounted last,
  wherever the keyboard was ([#457](https://github.com/eQuantic/equantic-ui/issues/457)). Made the
  editor's own, around the code, it would also have taken Escape from a dialog around an editor whose
  bar is closed, and mounted only with the bar, around the code, it would have moved the code in the
  tree. `Shortcut.Enabled` gives a chord the state Flutter gives an `Action` that is not enabled: in
  the tree, binding nothing, on the web (SSR and the TypeScript twin) and on Photon. The Escape now
  wraps the layers beside ⌘F, focus-scoped and enabled while the bar is open. The local review found
  the web answering a dialog's Escape before the open bar's inside it, where Photon closed the bar:
  of two nested chords the web listed the inner one first, and a binding now takes its place before
  its child lowers, as Photon emits it. Each test failed against main's editor, against its realizer
  without the guard, or against the old order, and the dialog's against an Escape that is always
  enabled. Proposed and archived through OpenSpec (`openspec/specs/keyboard-shortcuts`).
- **2026-10-04 · Opening a panel leaves the focus where it was**: `Select`, `Menu`, `TimePicker` and
  `DatePicker` mounted the chords their panel answers to with the panel, a `Shortcut` per chord, so
  opening moved the trigger down the tree, and on Photon the keyboard focus named a path the trigger
  had left: no ring while the panel was up
  ([#567](https://github.com/eQuantic/equantic-ui/issues/567), found in the local review of #457).
  Their chords stay around the tree now, enabled while the panel is open, and each of the four failed
  against the previous component. Recorded in `openspec/specs/keyboard-shortcuts`.
- **2026-10-03 · A catch tests its type and its filter**: each catch clause was a JavaScript catch of
  its own, so two clauses were a SyntaxError that cost the module, and one took every exception, its
  type never tested and its filter dropped ([#474](https://github.com/eQuantic/equantic-ui/issues/474));
  an exception carried no type at all, so a type pattern over one was a null check, and `throw;` was a
  SyntaxError too. A .NET exception is now an Error carrying its .NET types (`$eq.exceptions`), built
  by `new T(…)` from T's symbol and thrown with .NET's type by every .NET twin of the runtime, a spec
  refusing a new untyped throw there and a conformance test comparing the runtime's table with
  .NET's hierarchy. The clauses are one catch that tries each by its type and its filter, a filter
  that throws answering false, and `throw;` rethrows the exception caught. Five lowerings wrote a
  JavaScript function around C#, so an await in `checked`, a throw expression, `Trim`'s characters,
  `Range` or `Repeat` did not parse, and `Range(Start(), 3)` called `Start` three times
  ([#539](https://github.com/eQuantic/equantic-ui/issues/539)): each takes its C# as arguments now,
  and `IntroducedFunctionsCoverageTests` counts the functions the lowerings still write by hand, per
  file, against a baseline that may only shrink. #539 stays open for two of them: the body an out
  parameter runs in, which #566 makes IR, and the null-conditional tail behind a receiver that is not
  a local, after #536. 51 of the 62 conformance cases fail on main. Typed catches exposed five
  `Parse` twins of the date and time types, `string.Format` and `new string(char[], int, int)`
  reading a null argument through null, a NullReferenceException where .NET refuses it by name with
  an ArgumentNullException, and each refuses it now. One difference stays, the platform's: .NET runs
  a filter before the `finally` blocks it unwinds, and JavaScript after. Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-exceptions`, `openspec/specs/transpiler-expressions`).
- **2026-10-03 · A dictionary adds and pairs as .NET's does**: a dictionary's `Add` lowered to the
  class's `set`, which replaces, and the constructor seeded through it, so `Add`, a collection
  initializer and the constructor that copies pairs kept the last value of a key twice, where .NET
  refuses the second ([#440](https://github.com/eQuantic/equantic-ui/issues/440), the rest of
  [#395](https://github.com/eQuantic/equantic-ui/issues/395)); and `new KeyValuePair<K, V>(…)` named a
  class nothing defines ([#433](https://github.com/eQuantic/equantic-ui/issues/433)). The runtime's
  dictionaries add and refuse in each collection's words, measured on .NET 10 (a `SortedDictionary`
  names the pair it was handed, a `SortedList` the key and its parameter), an object initializer's
  `[key] = value` is assigned by the indexer, and a pair built by hand is the pair a dictionary yields.
  Proposed and archived through OpenSpec (`openspec/specs/runtime-dictionaries`).
- **2026-09-26 · A constant is its value in its C# type**: `decimal.MaxValue` emitted
  `decimal.maxValue`, a ReferenceError, because the strategy that writes a const field as its value
  left decimals to a strategy that never wrote one
  ([#444](https://github.com/eQuantic/equantic-ui/issues/444)). The same function wrote a `long`
  constant in a number's range as a number, which the first long it met threw on
  (`t / TimeSpan.TicksPerSecond`), a decimal literal went through its text (`1_000.5m`), and a
  parameter's default filled in for a skipped argument had a second writer that dropped a decimal's
  and a long's type, a char's quotes and a string's escapes. One writer now answers a constant in its
  C# type for all three paths, a const with no source is inlined under a `using static` too, the
  primitive table keeps only what is not a constant, and a narrow integer and a `ulong` annotate as
  `number` and `bigint`. The author's review found three more on the same paths: a decimal constant
  in a pattern or a `case` compared by identity and never matched, a constant of an enum type was
  written as its number (and a flags default as a name), and a lone surrogate left the module
  unwritable, and Copilot's second round a char literal written from its source text, whose `\e`,
  `\a` and `\x041` JavaScript reads as other characters: both were spelled on main by the time this
  merged, by the one writer of a string ([#520](https://github.com/eQuantic/equantic-ui/issues/520)),
  which a constant's char and string now go through. 47 of the 92 conformance cases failed on main
  when this opened, and 27 when it merged: the text, the long constants and some of the patterns,
  defaults and enum constants had been fixed on the way by the pull requests before it. The BCL audit
  grades `decimal`'s static surface: its nine translated members are proved, and the 38 it fences are
  left to their own issue ([#449](https://github.com/eQuantic/equantic-ui/issues/449)), as are an
  `is` over a named constant ([#451](https://github.com/eQuantic/equantic-ui/issues/451)) and an
  enum's `ToString` ([#452](https://github.com/eQuantic/equantic-ui/issues/452)). Proposed and
  archived through OpenSpec (`openspec/specs/transpiler-constants`).
- **2026-10-02 · A hover moves a box and changes its shadow on every target**: a `StyleDiff` could
  tint a box and nothing more, and not even that whole
  ([#507](https://github.com/eQuantic/equantic-ui/issues/507), the first slice of
  [#504](https://github.com/eQuantic/equantic-ui/issues/504)). It gains `Transform`, replacing the
  base's while the state is active, and `Shadows`, replacing the base's custom shadows. On Photon a
  hover applied three of its seven members; one effective style now feeds the wrapper that fades and
  moves a box and the chrome that fills and shadows it. On the web a hover's backdrop blur was never
  written, and a hover that raised the elevation or swapped the gradient replaced the whole
  `box-shadow` or `background-image`, taking the glow, the inset highlight and the grid pattern away
  under the pointer; a state now writes those lists again from its members and the base's. The two
  web producers wrote the base's custom shadows in opposite orders and a shadow with no geometry
  differently (a `none` inside the list in C#, which CSS rejects with the whole declaration), and an
  element listed a vendor pair's one class twice; the component parity fixture compares a box that
  sets every part. The perf harness refused the first shape: the diff was a struct, a `BoxStyle`
  carries two, and every box paid for the new members, 77,474 bytes a frame against a 74 KB ceiling,
  so `StyleDiff` is a class and the frame measures 73.2 KB. Filed: a pinned header's scrolled style,
  half drawn on the web and not at all on Photon
  ([#506](https://github.com/eQuantic/equantic-ui/issues/506)), and the second slice, with a custom
  shadow that snaps on Photon where the browser glides it
  ([#508](https://github.com/eQuantic/equantic-ui/issues/508)); and, from the review, a draggable's
  resting offset and its box's own transform taking the same CSS property, so a hover lift closes an
  open row on the web ([#511](https://github.com/eQuantic/equantic-ui/issues/511)), and, from
  Copilot's, Photon hit-testing a transformed box where it was laid out rather than where it is
  drawn, which the base transform always did and a lift now shows
  ([#513](https://github.com/eQuantic/equantic-ui/issues/513)). Proposed and archived through
  OpenSpec (`openspec/specs/interaction-states`).
- **0.2.0-preview.60 released** from `c12b761f`: the hydration contract the build derives (#515, #522),
  a hover that moves and shadows a box on every target (#512), a route's title and a page held by
  its type (#537, #538, #572), the native bridges' roles (#503, #557), the find bar's Escape and
  `Shortcut.Enabled` (#568), source maps that keep every line (#493, #566), and the browser's
  answers made .NET's for dictionaries (#443, #559), LINQ and strings (#545, #536, #527), enums
  (#548), exceptions (#561), hashes, Guids and dates (#550, #472), constants (#450), patterns,
  loops and deconstruction (#543, #562), a record's members (#464) and names read by their symbol
  (#553), with the test suites' shared references (#549) and the release's own issue (#574).
  *([v0.2.0-preview.60](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.60))*
- **2026-10-05 · A fragment a pixel above the top, and an ordinal dictionary**: two things
  equantic-web met on 0.2.0-preview.60. A fragment link under its floating header landed BEHIND the
  header on a warm load ([#576](https://github.com/eQuantic/equantic-ui/issues/576)): the target's
  document top was 2471.796875, the browser's jump scrolled to 2472, and the cold-load correction,
  whose band started at 0, refused the -0.203125 it saw on every frame of its watch. A layout
  position is fractional and a scroll offset is whole pixels, so which side of the top a jump lands
  on is a coin toss on the fraction; the band starts one device pixel above it now, never less than
  one CSS pixel, which a page zoomed out to 50% needs (found in review). Measured with DevTools
  logpoints, which leave the cache alone (a route that served an instrumented runtime moved the race
  and hid it), and proved on the site itself, published on 0.2.0-preview.60 with the package's
  Server and then this branch's: four of six cases, then six of six. And
  `new Dictionary<string, T>(StringComparer.Ordinal)`, the default for a string key, failed the build
  with EQ1004 ([#577](https://github.com/eQuantic/equantic-ui/issues/577)): #443's construction
  refused every comparer parameter, a stricter copy of the fence that already passed that one, and
  `CollectionComparerFenceTests` checked only for the fence's own code. The construction skips a
  comparer now and a sorted one keeps the order it asks for; the fence decides alone. Found on the
  way: a page route answers `HEAD` with a 404 ([#575](https://github.com/eQuantic/equantic-ui/issues/575)).
  Proposed and archived through OpenSpec (`openspec/specs/links`, `openspec/specs/runtime-dictionaries`).
- **2026-10-05 · A null-conditional binds its receiver in its own function**: a null-conditional call
  whose translation is a helper bound a receiver that is not a local with an arrow invoked on the
  spot, where an `await` in its arguments made a module JavaScript refuses to parse, so #536 refused
  that shape with EQ1004 and asked for a local
  ([#539](https://github.com/eQuantic/equantic-ui/issues/539)). The receiver is now assigned to a
  temporary the statement around it declares, `(($n0 = get()) == null ? null : $eq.text.trim($n0))`,
  as Roslyn keeps it in a local of the method, so the tail runs in the method it is written in and an
  `await` in it is the method's own. A concise lambda that binds one declares it in a block of its
  own, so every call keeps its own receiver, and a loop a label names leaves it to the label:
  declared between them, `continue outer` is a SyntaxError, measured with that rule removed. A
  translation that names a temporary is never served from the node cache. The arrow stays only where
  no statement can declare one, an initializer and a record's base call, which C# never lets await.
  The 6 conformance cases with an `await` behind a call, a property and a guard in the tail of
  another, in a lambda run three times at once over an array's elements, and behind a call that
  answers null and must not suspend the method, fail on main. #539's other sites closed in #561 and
  #566. Proposed and archived through OpenSpec (`openspec/specs/transpiler-expressions`).
- **2026-10-06 · A page answers HEAD as it answers GET**: every page route and the modules under
  `/_equantic/` were mapped with `MapGet`, so a HEAD fell through to the fallback and answered 404
  where the GET answered 200, measured in the 0.2.0-preview.60 release proof on a fresh app
  ([#575](https://github.com/eQuantic/equantic-ui/issues/575)): an uptime monitor, a link checker or
  a crawler that asks with HEAD read every page as missing. A `[Page]` route and its culture twin, a
  `MapPage<T>` route, `runtime.js`, an app's module and its source map are mapped for GET and HEAD
  now, with the GET's handler, and Kestrel writes no body for a HEAD. `HeadRequestTests` runs on
  Kestrel, because the test host answers a HEAD with the whole body (measured), and its four HEAD
  cases fail against main's routes. Proposed and archived through OpenSpec
  (`openspec/specs/page-routes`).
- **2026-10-05 · A list, a set and a join answer as .NET's do**: a `List<T>` sorted by its elements'
  text and stably, `RemoveAll` threw a ReferenceError, `BinarySearch` was a `findIndex`, a comparer
  named a class nothing defines, `FindIndex`'s range reached its predicate, `CopyTo` wrote nowhere and
  `Find` answered undefined ([#488](https://github.com/eQuantic/equantic-ui/issues/488)); `IndexOf`
  compared with `===`, so a NaN, a record and a tuple were never found, and a tuple's array compared
  element by element ([#425](https://github.com/eQuantic/equantic-ui/issues/425)); a `HashSet` was a
  `Set`, appending where .NET reuses a freed slot ([#438](https://github.com/eQuantic/equantic-ui/issues/438))
  and finding a date, a decimal, a tuple and a record by reference
  ([#531](https://github.com/eQuantic/equantic-ui/issues/531)); `string.Join` called `join`, which a set
  and a linked list lack ([#429](https://github.com/eQuantic/equantic-ui/issues/429)), and wrote each
  value as JavaScript writes it ([#441](https://github.com/eQuantic/equantic-ui/issues/441)). One
  equality decided from the element type (`ElementEquality`, `utils/key-equality.ts`) serves a list's
  search, a set's elements and a dictionary's keys; the set and the dictionary share one slot table
  with .NET's capacity (`utils/slots.ts`, `utils/hash-set.ts`); the sort is .NET's introspective sort,
  both helpers, traced comparison for comparison against .NET through its heap sort (`utils/sort.ts`,
  `utils/list.ts`); and a join converts each value as a concatenation does. 185 of the 214 conformance
  cases, run on both sides, failed against main; the other 29 are neighbours that already held, kept as
  pins. The batch waited out the .60 cut, and main's later rules met it at the merge: its runtime threw
  plain Errors that #561's typed catch let through, and throws .NET's types now (14 of 15 catch cases
  failed before); a key compared by value is found through #550's hash, where a walk over every slot
  cost 2,000 tuples four million comparisons; a module imports `$eq` wherever its body names it, which
  a generated equality in a hydration map or a `ContainsValue` did not register; and `CopyTo` through
  an `ICollection<T>` copies a set. The served runtime grew about 7 KB gzipped. Proposed and archived
  through OpenSpec (`openspec/specs/runtime-sets`, `runtime-dictionaries`, `transpiler-bcl`).
- **2026-10-06 · A class is built as C# builds it**: a plain class kept its widest constructor and
  called its base's with no arguments, and a C# 12 primary constructor on a class was not read, so
  `Money() : this(100)` built no cents, `: base(x * 2)` passed nothing and `new Greeter("ada").Hello()`
  answered "hi " ([#583](https://github.com/eQuantic/equantic-ui/issues/583)); a derived class ran its
  initializers after its base's constructor ([#571](https://github.com/eQuantic/equantic-ui/issues/571));
  an object initializer was a trailing config object, evaluated before the constructor ran, and a
  property's initializer ran before every field's ([#582](https://github.com/eQuantic/equantic-ui/issues/582));
  an exception dropped its initializer ([#587](https://github.com/eQuantic/equantic-ui/issues/587));
  and the vocabulary's types the runtime transpiles (the spreadsheet's and the forms' models) were
  taken by an app for hand-written twins, so `new CellRef(1, 2) { Col = 3 }` kept its 2 and
  `default(CellRef)` threw ([#592](https://github.com/eQuantic/equantic-ui/issues/592)).
  The record twin's constructor (#413) moved into one builder written as IR, which a plain class's
  constructor comes from too: every constructor is reached by its counts, the class's state starts in
  declaration order, each member a class field with no initializer that the constructor writes, a
  derived class's initializers run before `super()` and land after it, and a construction builds, then
  applies its initializer. A class's held primary parameter on another member's name is EQ1007, as a
  struct's is. The vocabulary marks its transpiled types `[TwinIsTranspiled]`, a test holding the mark
  on exactly those, and every decision about a twin eqc writes reads it: without it, this change would
  have dropped `new SheetController(10, 4) { Changed = … }`'s handler too. Of the 25 conformance cases
  of a class this adds, run through the module graph on both sides, 18 fail on #608's head, a `params`
  constructor not even loading (its rest parameter was written before the config), and the other 7 are
  neighbours kept as pins; of the 6 of a transpiled vocabulary type, 3 fail there. Found on the way:
  an app exception's own members
  ([#611](https://github.com/eQuantic/equantic-ui/issues/611)) and enumerating a class that implements
  `IEnumerable<T>` ([#612](https://github.com/eQuantic/equantic-ui/issues/612)). Proposed and archived
  through OpenSpec (`openspec/specs/transpiler-classes`, `openspec/specs/transpiler-exceptions`).
- **2026-10-06 · A property keeps its value in a store of its own**: a twin's constructor wrote each
  member onto the instance under its name, which reached any accessor of that name along the chain. A
  record's auto-property over a base's computed `virtual` one, or a computed override over a base's
  auto-property, threw at `new` ([#591](https://github.com/eQuantic/equantic-ui/issues/591)), and a plain
  class of those shapes answered its base's value; an override that declared only a getter lost the
  setter it inherits, and one that read `base.Name` read nothing; and a record's or a struct's property
  that uses `field` ran none of its accessors' bodies, so `new FRec { X = 5 }` over
  `set => field = value * 2` held 5 for 10 ([#615](https://github.com/eQuantic/equantic-ui/issues/615)).
  Building a class as C# builds it had also declared its state for TypeScript only, so
  `int count; int Count => count;`, one name in the twin, threw at `new`, where #608's head answered
  right. A class's state is a class field with no initializer again, which JavaScript defines before
  the constructor writes it, in the order the constructor always wrote it; a property that can be
  overridden, or that has an accessor of its own over a backing field, keeps a store, `$name`, under
  accessors on the prototype, which the constructor starts, a record compares and copies and a
  struct's zero zeroes; an override that declares one accessor forwards the other to `super`; and a
  twin with a store answers `toJSON` with `$eq.json`, which writes the store under its property's
  name, as System.Text.Json writes the property (a class's `field` property was sent to a server action
  as `$name`). Of the 15 conformance cases this adds, 10 fail on #608's head, 3 of them throwing, and
  the one of a field beside its property, which passes there, pins the regression. One difference stays,
  documented: `base.Name` over an auto-property overridden by another reads the override's value.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-classes`,
  `openspec/specs/transpiler-records`).
- **2026-10-06 · The code engine completes**: the engine half of the code editor's slice 3
  ([#296](https://github.com/eQuantic/equantic-ui/issues/296)). `CodeCompletion`, a session on the
  controller, asks its providers once when a word starts, filters and ranks what they answered on
  every keystroke (`CodeFuzzyMatch`), asks an incomplete answer again, and drops a late answer by its
  generation while its request is cancelled; the keymap routes the list's keys, Enter accepting only
  what changes the text; the contracts are LSP's, typed; the language's words and the document's are
  built-in providers, and an editor starts with none until the view
  ([#297](https://github.com/eQuantic/equantic-ui/issues/297)) draws a list. Held by keystroke
  sequences, by Roslyn's answer in the playground recorded as a fixture, and by the twin compared with
  .NET in the embedded Bun over 6,000 patterns and 60 seeded sessions. Found on the way: eqc called a
  method named `Invoke` as a delegate, named an exception, an interface, an enum and a delegate by
  their C# names in annotations no module defines (one rule, `TsStandIn`, decides it on every path
  now), and knew nothing of the cancellation trio, which is now the runtime's, measured with
  `dotnet fsi` and run on both sides by the conformance suite; and the shared library's twins were
  transpiled with three of the SDK's seven implicit usings. The author's review found ten defects,
  each proved failing without its fix: the trap on Tab after ⌃Space, a provider's cancellation that
  threw into the keystroke, a commit during an input method's composition, a duplicate that hid a
  match, the filter's work per keystroke, and the document's words read whole at every word started
  (46 ms in Bun for 45,000 lines, now 50,000 characters nearest the caret) among them. The first
  review round found three more: a provider's range that moved with the caret, a minified line read
  from its start, and a linked source that kept its callbacks on a long-lived token; the second, a
  cancellation a provider threw by itself taken for the request's own, a `TimeProvider` source that
  compiled and dropped its clock, and a disposed source that kept its callbacks; the third, a word of
  megabytes that walked past the window, a month's delay that a browser's timer fired at once, and a
  default registration that was undefined. Proposed and archived through OpenSpec
  (`openspec/specs/code-completion`).
- **2026-10-06 · A target under a pointer keeps a 24dp floor**: under a mouse a target was its visual
  bounds, so a Checkbox or a Radio without a label was a 20dp target on Photon and on the web, under
  the 24 × 24 WCAG 2.2 SC 2.5.8 asks, and the cross-pin passed because both agreed on 20
  ([#430](https://github.com/eQuantic/equantic-ui/issues/430), decided by Edgar on 2026-09-26).
  `Touch.MinPointerTarget` is the floor Photon's Compact hit rect, `Sizing.HitTarget` and a fine
  pointer's slop on the web grow to, published in the handoff at `touch.minPointerTarget`. Measuring
  it in a browser found the web's slop drawn over the control's content: under a fine pointer the
  centre of a Button hit the button element itself, so its box never matched `:hover` and no button
  showed its hover fill, and a Pressable around an IconButton took the inner control's hits. The slop
  is now the `::before` with the content lifted above it, and answers only around the control.
  Proposed and archived through OpenSpec (`openspec/specs/hit-targets`).
- **2026-10-06 · A component hears the server on a typed topic**: the only door from the browser to
  the server was a Server Action, so no component could hear what someone else did, and an empty
  SignalR hub, a CDN script nothing called and an unbundled client stood where the door would be
  ([#291](https://github.com/eQuantic/equantic-ui/issues/291)). `ServerTopic<T>` names a topic and its
  payload's type; `IServerEvents` is the capability a component subscribes through, over one
  Server-Sent Events stream per page that reconnects by itself and binds every live topic again
  before it reports connected; `IServerEventPublisher` publishes from any server code; a topic is
  authorized by route templates with ASP.NET Core policies (the topic as their resource), anonymous
  access or a delegate, closed by default; `IServerEventBackplane` and `IServerEventHandler` are the
  seams for several instances and for presence; the limits bind from `EQuantic:ServerEvents`. eqc
  hands the twin the payload's hydration spec through `[HydratesTypeArgument]`, and two defects of its
  own met on the way went at the root: a generic vocabulary type was imported from a sibling module,
  and a target-typed one whose argument is a list was built as a collection expression. Proving it in
  a browser found five defects of the server's half, each fixed with a test that fails without it: an
  app's fallback policy refused the stream, a bind authorized after its stream ended was never
  released, binds sent at once passed the topic limit, a payload's U+2028 split its JSON, and a stream
  held a graceful shutdown until the host's timeout. The review before it opened found nine more,
  each fixed with a test that fails without it: a bind read a body of any type, so another site could
  bind its visitor's topics to a stream it opened itself; a bind that met the end of its stream was
  refused for good; a topic built in a generic helper lost its payload's type with a green build (now
  EQ2013), and one that crossed the wire lost it too; limits nothing could run with started cleanly; a
  second `UseServerEvents` made every route ambiguous; a page whose app served no events retried
  silently forever; the refusal followed the app's JSON naming; and the body had no cap. Copilot's
  first round found seven: a record none of whose members needed coercion crossed as a plain object,
  as a topic's payload and as a Server Action's result alike, and is now rebuilt on its twin wherever
  it crosses; `topic with { }` lost its spec and `DataPalette.Default with { }` threw; a handler still
  awaiting a join heard the leave first; an overflow waited for the write it was blocking; an
  unanswered release left the topic held; a request that never answered held the next one; and
  connected came before a topic subscribed meanwhile was bound. The equality of two topics of one name
  and different payload types is the erasure every generic record has (#651). Its second round found
  six: a topic's policies ran against the request's principal without their own schemes, so the
  cookie's user met a bearer-only policy, and they are now evaluated as the authorization middleware
  evaluates an endpoint's; a generic record's type argument crossed unrevived, and a constructed one is
  now described by its own members; a bind whose answer was lost was never released; a reading and a
  refusal nobody assigned were null in the browser; a template's defaults never reached its matcher;
  and the test stream's wait for an event never failed while heartbeats came. Its third found one: of
  two rules for one topic, a library's and the app's, the first registered decided alone, so a
  library's anonymous topic hid the app's that required a user; every rule that fixes as much of a topic
  now rules on it, each allowing it or not. The served runtime grew 3,124 gzipped bytes.
  Migration: `ServerActionHub`, its route `/_equantic/hub` and the `AddSignalR()` call `AddUI` made
  are gone; an app that injected `IHubContext<ServerActionHub>`, which nothing documented, publishes
  through `IServerEventPublisher`, and an app that maps hubs of its own calls `AddSignalR()` itself. Proposed and archived through OpenSpec (`openspec/specs/server-events`).
- **2026-10-06 · A char's search checks its start and its count**: `IndexOf(char, int)`,
  `IndexOf(char, int, int)`, `LastIndexOf(char, int)` and `LastIndexOf(char, int, int)` were
  JavaScript's `indexOf` and `lastIndexOf`, which take no count and clamp a start outside the string,
  so `"abcabc".IndexOf('c', 0, 2)` answered 2 where .NET answers -1 and `"abc".IndexOf('a', 4)`
  answered -1 where .NET throws ([#534](https://github.com/eQuantic/equantic-ui/issues/534)). They
  reach the runtime's `indexOfChar` and `lastIndexOfChar`, ported from .NET 10's
  `String.Searching.cs` and measured with `dotnet fsi`: `IndexOf`'s start may stand at the end of the
  string, `LastIndexOf`'s must stand on a char of it (the string overloads step back from one past
  the end instead), an empty string's `LastIndexOf` answers -1 for any start and count, and each
  refusal is in .NET's words, the start checked before the count. The call is built by the runtime
  call the comparing overloads use. 9 of the 16 conformance cases fail on main. The Markdown, Mermaid
  and curly-brace parsers and the SDK's strings, which search a char from a start, now throw where
  the same C# throws on the server. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-10-07 · A null-conditional answers null, and a method group is the delegate C# makes**: a
  null-conditional read that is JavaScript's optional chain was `undefined` in the browser where C#
  answers `null`, and the two part ways where the value is used: a parameter typed `T | null` refuses
  it in the runtime's build, JSON drops the key, and a dictionary looking for null missed it
  ([#633](https://github.com/eQuantic/equantic-ui/issues/633)). It answers null there now, behind a
  guard too, and stays a bare chain where nothing can tell (a call that returns nothing, a statement,
  the left of a `??`, the tail of another chain). A method group bound to a receiver that is a call ran
  the call twice, `c.make().value.bind(c.make())` answering 4 where .NET answers 2
  ([#619](https://github.com/eQuantic/equantic-ui/issues/619)); the bind is a template that reads the
  receiver once. A group on `base` bound `super`, which JavaScript refuses at parse, and an extension's
  group bound a member its receiver never has: the first binds `this` now, and the second goes to the
  home its call goes to, so a BCL extension's group fails the build with EQ2004 instead of throwing in
  the browser ([#655](https://github.com/eQuantic/equantic-ui/issues/655)). Two twins move,
  `CodeDiffLayout` and `Spreadsheet`. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
- **2026-10-06 · A control's press and focus show on its boxes on every target**: the handoff presses
  its buttons with `scale(.985)` and there was no way to say it, and measuring the focus state found
  it dead on both targets ([#508](https://github.com/eQuantic/equantic-ui/issues/508), the second
  slice of [#504](https://github.com/eQuantic/equantic-ui/issues/504)). `BoxStyle` gains `Pressed`,
  and `Focus` becomes the control's: a box is never focusable, so the web's `.cls:focus-visible` could
  not match, and Photon never drew the diff. Both apply to every box inside the `Pressable` while it
  is pressed or focused, in the handoff's order, pressed over focus over hover, which the web holds by
  specificity (0,4,0 over 0,3,0 over 0,2,0) because the server sorts its rules by class and the
  browser inserts them as it lowers. The focus ring was a `box-shadow` rule that replaced a raised
  control's elevation and glow; it is now a slot that leads every shadow list,
  `var(--eq-ring, 0 0 #0000)`, set to the same double ring on focus through a property that does not
  inherit, and a simulated focus draws it too. A control without `PressedBackground` went transparent
  while pressed on the web, because a `var()` with no value computes to the initial value, measured
  in Chromium as `rgba(0, 0, 0, 0)`; only a control with a fill is marked for the swap now. Photon
  glides a state's custom shadows as one list, a shadow a state adds or takes away fading in or out as
  CSS pads the shorter list. The A/B caught a test of the order that passed with the order
  reversed, because a pointer press hides the focus on Photon as `:focus-visible` does on the web; the
  order between press and focus is now asked of a `Simulated` picture. The review found a control
  disabled while it held focus still showing its states on Photon, where the web's families never
  select under a disabled control, and two mechanisms saying one pressed fill, now
  [#616](https://github.com/eQuantic/equantic-ui/issues/616). Copilot's rounds found a surface's
  own transition replaced by the fill's fade (a pressed scale snapped, measured in Chromium), a
  disabled control still arming its fill and ring, shadows with no geometry paired as glide
  positions, and a picture of a disabled control, or an enabled control around one, still reaching
  its boxes; a disabled control's subtree is muted now on all three producers. The group hover and the inherited
  foreground of [#498](https://github.com/eQuantic/equantic-ui/issues/498) are
  [#614](https://github.com/eQuantic/equantic-ui/issues/614). Proposed and archived through OpenSpec
  (`openspec/specs/interaction-states`).
- **2026-10-06 · The conformance harness compares a value as the runtime holds it**: the .NET side
  wrote a value as System.Text.Json writes it and the JS side as `JSON.stringify` writes the runtime's,
  so a long, a decimal, an enum and a float compared backwards: a long that crossed as a BigInt
  printed `"5"` against `5` and failed, and one that became a JS number passed
  ([#596](https://github.com/eQuantic/equantic-ui/issues/596)). The cases returned `.ToString()`
  instead, which hid it. The .NET side writes each kind as the runtime holds it now (`RuntimeJson`: a
  BigInt's digits, a decimal's text, an enum's twin name, a double as JavaScript's `Number::toString`
  writes it, a tuple and a pair as arrays), and the JS side prints a BigInt the same way whether or
  not it imported the runtime, where `return 5L;` threw. 33 of the first 37 cases returning each kind
  directly failed against the old harness, and the double writer matches bun's `String` on 5,000 doubles. Of
  the 3,557 cases already there, one newly failed, and it was a real bug:
  `DateTimeOffset.ToUnixTimeSeconds()` answered a JS number for a long, and rounded an instant before
  1970 toward the epoch; it answers a BigInt cut as .NET cuts it now. Found on the way: the date
  constructors past the second ([#606](https://github.com/eQuantic/equantic-ui/issues/606)).
  Proposed and archived through OpenSpec (`openspec/specs/runtime-dates`).
- **2026-10-07 · A spreadsheet cell sits under its header**: on the web the spreadsheet drew every
  cell one column left of its header, over the row numbers
  ([#613](https://github.com/eQuantic/equantic-ui/issues/613)). The row number strip hugged its row
  headers, whose Stack layers may not grow past them, so its minimum was zero and the browser shrank it
  to 0px beside a wider grid. It is as wide as its header now, a Fixed size that shrinks on neither
  target, measured in Chromium on the dashboard sample. The general case, a hugging Stack that a flex
  line can squeeze to nothing on the web, is [#698](https://github.com/eQuantic/equantic-ui/issues/698).
  Proposed and archived through OpenSpec (`openspec/specs/spreadsheet`).
- **2026-10-07 · Every producer draws the same tree**: five places where the server's realizer,
  its browser twin and Photon drew one tree three ways, one family of the bug sweep. A Text lowers
  as a block on the web, so a 10/15 label in a padded pill is 21px where it sat on the body font's
  26.5px line ([#495](https://github.com/eQuantic/equantic-ui/issues/495)). A pinned header's
  `ScrolledStyle` applies every member on both targets, from the surface it pins to, over
  `Pinned.ScrolledBase`; the web wrote four of seven and Photon none
  ([#506](https://github.com/eQuantic/equantic-ui/issues/506)), and the state builder now draws a
  border along the edges its box draws. A draggable's offset rides `translate`, so an open row keeps
  its box's transform and its hover's, and a swipe that changes nothing glides home
  ([#511](https://github.com/eQuantic/equantic-ui/issues/511)). The hit slop's lift reaches through
  wrappers that draw no box ([#622](https://github.com/eQuantic/equantic-ui/issues/622)); its parity
  case found the browser twin dropping a dark artwork's size. And the server builds at the density
  the browser reports in a session cookie, a served page and the tree a client navigation finds its
  data in alike, and hydration adopts it, switching the whole page at once when they differ
  ([#623](https://github.com/eQuantic/equantic-ui/issues/623)). Measured in
  Chromium on a served page and after a client navigation. Proposed and archived through OpenSpec
  (`layout`, `interaction-states`, `gestures`, `hit-targets`, `hydration-contract`).
- **2026-10-07 · A page requires its authorization**: `[Authorize]` held on Server Actions only, so
  a page's route served anyone and its `IServerPrefetch` ran for an anonymous visitor, writing its
  fields into the HTML ([#673](https://github.com/eQuantic/equantic-ui/issues/673), asked by Cura for
  its backoffice). A `[Page]` and a `MapPage<T>` route carry the page's `[Authorize]` and
  `[AllowAnonymous]` as endpoint metadata, so ASP.NET Core's own authorization decides: a challenge
  for an anonymous full load, 403 without the policy, and the page is never built for a refused
  request. A refused client navigation is a marked 401 or 403, which the router answers with a full
  load, and the runtime and the page modules serve anyone, so a sign-in page comes alive under a
  fallback policy; an asset route serves a file name inside its own directory and nothing else.
  Proposed and archived through OpenSpec (`openspec/specs/page-routes`).
- **2026-10-07 · An exception's message is composed as .NET composes it**: a framework exception's
  arguments were read by position, so `new ArgumentNullException(nameof(x)).Message` was the
  parameter's name, a parameter's name never reached a message and a constructor with no message gave
  an empty one ([#558](https://github.com/eQuantic/equantic-ui/issues/558)). eqc binds them by their
  parameters and reads the text .NET writes where no message, or a null one, was given from .NET
  itself, for the constructor the call binds, where a table gave a `TaskCanceledException` its base's.
  The runtime composes the message .NET writes: ` (Parameter 'x')`, and the actual value and a disposed
  object's name on lines of their own, with `ParamName`, `ActualValue`, `InnerException` and
  `TypeName` reading what the constructor took, an aggregate's inner messages and a type initializer's
  sentence included. Proposed and archived through OpenSpec (`openspec/specs/transpiler-exceptions`).
- **2026-10-07 · A builder's counted and ranged overloads write what .NET writes**: the runtime's
  `StringBuilder` had one shape per method, so `Append('x', 3)` appended one `x`, and
  `Append(text, start, count)`, `Insert(i, text, count)`, `Replace` over a range and
  `ToString(start, length)` took the whole value, a `char[]` written as JavaScript's text of an array
  and a null as `null` ([#650](https://github.com/eQuantic/equantic-ui/issues/650)). The builder takes
  each overload shape by its count of arguments, the `char[]` overloads are methods of their own that
  eqc names from the overload the call binds, and each refusal is .NET's, in .NET's order. 45 of the
  46 new conformance cases fail on the base. The members the runtime does not have are
  [#679](https://github.com/eQuantic/equantic-ui/issues/679). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-10-08 · A Server Action refuses a request from another site**: nothing asked where an action's
  request came from, and the endpoint read a body whatever its content type, so another site's page
  could post a "simple" request, with no CORS preflight, and an anonymous action ran for it as for the
  app's own page ([#678](https://github.com/eQuantic/equantic-ui/issues/678), met on Cura). The endpoint
  answers 403 before reading anything when the `Origin` is neither the app's host (host and port
  compared, a raw `X-Forwarded-Host` never read) nor an allowed origin, `null` included, or, with no
  `Origin`, when `Sec-Fetch-Site` says `cross-site` or `same-site`. An app allows origins in
  `EQuantic:ServerActions:AllowedOrigins` or with `AllowServerActionOrigins`, and a malformed one stops
  it at start. 12 of the 31 server cases fail on the base, the refusals and the start-up check; in a
  browser, a `text/plain` post from `localhost` to `127.0.0.1` is refused in 1 ms and the same post from
  the page's own origin runs. Proposed and archived through OpenSpec (`openspec/specs/server-actions`).
- **2026-10-08 · A dictionary crosses the wire in its order**: a dictionary crossed as a JSON object,
  which the browser parses with every integer-like key first and ascending, so a
  `Dictionary<int, string>` holding 3, then 1 reached a page's state, a Server Action's answer or a
  topic's payload as 1, 3, and the browser reordered one it sent
  ([#437](https://github.com/eQuantic/equantic-ui/issues/437)). It crosses as its `[key, value]` pairs
  both ways, each key written as a value of its type and a NaN or infinite one as its text: `EqJson`
  writes the pairs for every dictionary of .NET's own collections, a frozen, immutable or concurrent
  one behind an interface included, and reads only the pairs, the page's state and a projected service
  stay objects by name, and the runtime's `Dictionary` and `SortedMap` write the pairs that hydration
  reads. 28 of the 33 new and updated cases fail on the base, on the server, in the runtime and in the
  conformance suite with both sides executed; the other 5 are guards. A record key still arrives as a
  plain object ([#706](https://github.com/eQuantic/equantic-ui/issues/706)). Proposed and archived
  through OpenSpec (`openspec/specs/runtime-dictionaries`).
- **2026-10-07 · A type reached through its namespace is imported by what it binds**: inside
  `Falei.Web.Chat`, `Portal.Fold.Text(n)` wrote `Fold.text(n)` and imported nothing, so the page threw
  `Fold is not defined`, while `Fold.Text(n)` under a using worked
  ([#625](https://github.com/eQuantic/equantic-ui/issues/625)). The strategy that strips a namespace now
  registers the type the name binds, which every emitter imports, through part of the namespace, the
  whole of it or `global::`, the expression's case of what #479 did for a base class. A using alias
  wrote its own name, `F.text(n)` and `new F()`, which nothing defines: it writes the type's name and imports it,
  where the browser has a twin. A .NET type imports nothing, and neither does a type the runtime ships no twin
  for: `[ServerOnly]`, as `CurveEvaluator` is since #731, fails with EQ2010 however it is named. Proposed
  and archived through OpenSpec (`openspec/specs/transpiler-names`).
- **2026-10-08 · The image optimizer runs on SkiaSharp**: seven GitHub advisories against
  SixLabors.ImageSharp, five of them reaching the 3.1.12 `eQuantic.UI.Images` resolved, failed
  `build-packages` on every pull request through NuGet's audit, and the only patched version needs a
  Six Labors license key to build in Release
  ([#710](https://github.com/eQuantic/equantic-ui/issues/710)). The optimizer decodes and encodes
  with SkiaSharp now, MIT, its Linux natives referenced by the package. It reads JPEG, PNG, GIF,
  WebP and BMP and answers 400 for the rest, TIFF included, where an unreadable source was a 500;
  refuses a header past 16,383 × 16,383 pixels before it decodes, and a source past `MaxSourceSize`
  whoever hands it over, a caller's own stream included; applies an EXIF orientation to the
  pixels, since its encoders write no EXIF; serves an animated source as it is, as Next.js does,
  where ImageSharp re-encoded the frames; refuses `image/avif` in `Formats` at startup, which no
  encoder writes and which, listed first, answered every browser with a JPEG labelled AVIF; and
  writes sRGB untagged, where a tagged result carried a 472-byte profile. Proposed and archived
  through OpenSpec (`openspec/specs/image-optimization`).
- **2026-10-07 · A date is built by its constructor and read in the browser's zone**: the runtime's
  `dateTime` and `dateTimeOffset` factories took a constructor's components by how many arguments
  they got, so a kind was read as the millisecond, a `DateTimeOffset`'s millisecond as its offset, and
  a microsecond was dropped ([#606](https://github.com/eQuantic/equantic-ui/issues/606)). eqc reads
  the bound constructor and calls one factory per shape, each argument in its parameter's place, a
  `Calendar` overload refused at the build (EQ1004), and the factories refuse what .NET refuses in its
  words. A `DateTime` carries its `Kind`. `DateTimeOffset.Now` carried offset zero with the local
  clock, `LocalDateTime` read the value's own clock and `ToLocalTime()` did not exist
  ([#626](https://github.com/eQuantic/equantic-ui/issues/626), from the Falei.pt app): each reads
  the browser's time zone now, proved on both sides in three zones set through `TZ`. A local time made
  from an instant keeps which of two repeated hours it is, as .NET keeps it beside the kind, and a
  date's text writes its kind (`o`, `K`, `z`, `U`), where `o` wrote no zone and `U` moved a UTC time
  twice. The ISO reader is linear, where 50,000 spaces took 1.5 s. 117 of the first 125 new cases
  failed on the base, and 29 of the review's 50 on the commit before them. Proposed and archived
  through OpenSpec (`openspec/specs/runtime-dates`).
- **2026-10-07 · A collection crosses and compares as .NET's does**: a `Queue`, a `Stack`, a
  `LinkedList` and a `SortedSet` had no `toJSON`, so a Server Action argument was written as the
  class's fields or its node graph ([#597](https://github.com/eQuantic/equantic-ui/issues/597)); each
  writes the array .NET writes now. A dictionary's `Keys` and `Values` were arrays copied when read,
  `EnsureCapacity` answered the capacity asked for and `TrimExcess` did nothing
  ([#463](https://github.com/eQuantic/equantic-ui/issues/463)): the views are live, through a Proxy
  over a snapshot taken again only after a change, and the capacity is .NET's prime. A record's twin
  compared an array member element by element, where .NET compares it by reference
  ([#554](https://github.com/eQuantic/equantic-ui/issues/554)): each member is compared by its type's
  default comparer now (`ElementEquality.Compare`), and so is a tuple's `Equals`: an interface no tuple
  implements, `IReadOnlyList<int>` first among them, by reference or its own `Equals`, a tuple of
  another arity unequal and a null pair equal only to another. A view hands back each element as it
  is, a delegate included, and a copy is sized for what it copies. A LINQ query reading its whole
  source before its first callback is [#685](https://github.com/eQuantic/equantic-ui/issues/685).
  Proposed and archived through OpenSpec (`openspec/specs/runtime-collections`, `runtime-dictionaries`,
  `transpiler-records`).
- **2026-10-07 · A name in the browser is the name C# means**: the emitted code declared bindings of
  its own as a C# local would be named and read globals no C# name was kept away from, so a captured
  `_sum` read the running total, a captured `key` threw before the reduce had set its own, a captured
  `a` sorted by the comparator's element, and a local named `crypto`, `undefined` or `Math` hid the
  global a lowering beside it read ([#397](https://github.com/eQuantic/equantic-ui/issues/397)). Every
  binding the output declares now starts with a `$`, a local named like a global it reads takes one,
  and two guards read the compiler's source for both. A label, a member, a `with` key and a type
  parameter written with the verbatim escape are written without it
  ([#467](https://github.com/eQuantic/equantic-ui/issues/467)); a member reached bare through
  `using static` converts as its qualified spelling, `Now` as `DateTime.Now`
  ([#556](https://github.com/eQuantic/equantic-ui/issues/556)); and a part of a template that sits
  inside the template's own function is bound outside it, so `Intersect`'s and `Except`'s second
  sequence, `Average`'s source and a selector that is a call run once, in C#'s order
  ([#657](https://github.com/eQuantic/equantic-ui/issues/657)). `Sum`, `Average`, `OrderBy`, `GroupBy`,
  `Distinct` and the lookup's indexer moved to the IR. The runtime's twins are regenerated. Copilot's
  first round found four more, each measured: a plain name inside the template's function was read
  per call (a selector that reassigned its own variable summed 201 where .NET sums 6), a part holding
  a lowering of its own was taken to read the function's `$x` and called `Other()` per element, a
  hole past `{9}` stayed text in a comparator of eleven keys, and a type parameter written `@class`
  kept its spelling one level down and in a component's declaration. The second round found a source
  a selector reassigns and a string that quotes a lowering's name. The third found that a receiver
  bound once was typed `any` in TypeScript, which left the callbacks a lowering hands it untyped
  under a strict tsc: it is written bare now, typed by its argument, and a fixture the runtime's tsc
  reads proves it. Found on the way: a grouping's accumulator has no type tsc accepts
  ([#727](https://github.com/eQuantic/equantic-ui/issues/727)). Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-names`, `openspec/specs/transpiler-sequences`).
- **2026-10-07 · An edit under dotnet watch reaches the browser**: hot reload was on in the
  Development environment alone, and an app run under `dotnet watch` without a launch profile is a
  Production one, so eqc never ran again and the page kept the module from before the edit
  ([#627](https://github.com/eQuantic/equantic-ui/issues/627)). It is on under `dotnet watch` too,
  read from the `DOTNET_WATCH` the watcher sets, and that one decision (`UIOptions.HotReloads`) maps
  the stream, sets the modules' cache and tells the page, whose boot listened by `__EQ_DEV__` before.
  Two more defects stood in the way, measured on the dashboard sample. Every file eqc wrote again was
  a file added to the project, and `dotnet watch` stopped on the first one (dotnet/sdk#55335; a plain
  `dotnet new web` app stops the same way): eqc's output folder is declared in `DefaultItemExcludes`,
  which `dotnet watch` ignores, in place of the Content removal, and eqc writes it in place, removing
  what it stopped writing after the rest, where the folder was emptied first and every module
  answered 404 while eqc compiled. And in the watcher's workspace, where a referenced project is
  another compilation, the hydration manifest asked a semantic model of that project's tree and threw
  on every edit (CS8785, [#663](https://github.com/eQuantic/equantic-ui/issues/663)); it reads the
  declarations the compilation holds now (`CompilationSource`). On the sample under
  `dotnet watch --no-launch-profile`, an edit reloads the page with it and `dotnet watch` stays up, a
  shared component's renamed chunk included. The review before it opened found three more: the
  folder's Content removal stays beside the exclusion, for an app that includes wwwroot by hand; the
  stage-one maps, which carry the C#, are served in Development alone, where the overlay reading them
  installs; and stopping the app stops a rebuild still running and ends the streams, where SIGTERM
  mid-rebuild, as `dotnet watch` restarts an app, left eqc writing beside the next build and the app
  took 14 s to exit (3 s now). Copilot's first round found two more in that shutdown: a rebuild past
  its two-minute limit was released, not stopped, and a stream that registered as the app stopped
  waited out the host. Its second round found one more: a shutdown that came while the rebuild's
  process was starting returned before the process existed, and the host waits for nothing after it,
  so the rebuild now starts under the gate the shutdown takes, and the shutdown returns once it ended.
  Its third found eqc itself emptying part of the folder first: the bundler deleted every map before
  bun ran, so a bundle that failed left none; it removes the maps bun did not write only after bun
  has written now, through the real bundler in its tests. Found on the way: a write-once page's state
  does not survive a hot reload
  under any runner ([#664](https://github.com/eQuantic/equantic-ui/issues/664)).
  Proposed and archived through OpenSpec (`openspec/specs/hot-reload`, `generated-files` and
  `hydration-contract`).
- **2026-10-07 · A hot reload keeps the page's state**: the reload captured the page's `_state` bag,
  which no write-once page has, and sent it back through the server-data door, which takes only what
  the hydration manifest lists, so a page's own fields went back to their initializers on every save:
  the dashboard's `Count: 3` came back `Count: 0`, under `dotnet run` and under `dotnet watch` alike
  ([#664](https://github.com/eQuantic/equantic-ui/issues/664)). The page's own fields cross now,
  without the runtime's beside them, and the reloaded page gets them before it builds, each rebuilt
  in the shape its initializer gives it: data only, a record and a `long` included, since a
  controller rebuilt from its JSON came back with maps no map method accepts, as the review before
  the pull request found. Copilot's first round found four values the reload changed instead of
  keeping (a NaN back as null, a controller inside a dictionary back as a plain object, the
  vocabulary's `Point` back at its initializer, a `long[]` back as strings), so each value now crosses
  with the hydration spec of its runtime type and comes back through `hydrate` as the type it was, or
  keeps its initializer. The second round found four more (a negative zero back as 0, a record's store
  back through its setter, `FRec`'s 10 as 20, BigInts handed to a list the edit had made text, and the
  first render's server adoption writing back a field the replay had refused), so a record crosses as
  its stores, a value comes back only into the type the reloaded page declares or initializes there,
  and the server's payload never writes a field the replay decided. The third round found two more:
  an app's class with an `Equals` override and a `With(...)` of its own passed for a record, so eqc's
  record and struct twins now say they are one (`static $record`), and a list with a hole or an
  undefined element, which eqc writes for `Array.Resize` and a vocabulary struct's `default`, came back
  with nulls, so it keeps its initializer. Proposed and archived through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-10-07 · A Photon Text takes the width its parent decides**: Photon measured a Text at its
  own width in every parent, so a centred line in a sized Box or a stretching Column sat at the start,
  centred inside a box as wide as itself ([#659](https://github.com/eQuantic/equantic-ui/issues/659),
  found while fixing #495). A Text takes the width a Box, a stretching Row or Column and the page
  decide, as a block does on the web and as Flutter's does under a tight constraint, keeps the height
  of its lines, and still hugs inside a button. Proposed and archived through OpenSpec
  (`openspec/specs/layout`).
- **2026-10-06 · The code editor shows its completion list**: the view half of the code editor's
  slice 3 ([#297](https://github.com/eQuantic/equantic-ui/issues/297)). `CodeEditor` draws the list
  at the word it completes, through the code surface and in the code's own coordinates
  (`CodeSurface.Options`, `OptionsOrigin`, `HighlightedOption`): one line under the word with its
  labels lined up with it, over the line when a page fits only there, as many rows as fit when
  neither side holds one, and a page that follows the selection; each row is the entry's kind as a
  letter, its label with what the word matched marked, and its detail, and the selected entry's
  documentation shows once it is resolved. A press on a row accepts it while the code keeps the
  keyboard (`Pressable.CanRequestFocus`, Flutter's `canRequestFocus`, in the declarative factory
  too), and the list is the code input's listbox on the web and options after the code field on
  Photon. `CodeEditor.Completions` says what an editor completes from: the language's words and the
  document's unless it says otherwise. Found on the way and fixed: a bounded editor's code was as
  tall as the file, so a press under it landed nowhere
  ([#599](https://github.com/eQuantic/equantic-ui/issues/599)) and a short file left a list no room;
  eqc wrote an enum member named `Value` as a read of an object nothing defines
  ([#631](https://github.com/eQuantic/equantic-ui/issues/631)); and a helper class that takes the
  build context named a type its module could not import, read an optional `typeScale` and called
  `TypeStyle` measures its twin did not have
  ([#632](https://github.com/eQuantic/equantic-ui/issues/632)). Reported: Photon lays a bordered
  box's child over its border ([#629](https://github.com/eQuantic/equantic-ui/issues/629)), a dense
  row's margin takes the presses of the row above it, under a finger and, since a pointer's target
  keeps a 24dp floor, by 3dp under a pointer ([#630](https://github.com/eQuantic/equantic-ui/issues/630)),
  and a null-conditional read is
  `undefined` in the browser ([#633](https://github.com/eQuantic/equantic-ui/issues/633)). The
  author's review found five defects and two holes in the net, each proved failing without its fix:
  on Photon a press under a scrolled editor landed in its code, which ran past the view unclipped
  (fields and sheets do the same, [#635](https://github.com/eQuantic/equantic-ui/issues/635));
  `aria-expanded` sat on the code input, which ARIA does not allow on a textbox; the first build
  wiped a provider an app added to the controller itself; a row longer than the list was cut
  differently on each target; and the whole documentation was measured on every build. Copilot's
  first round found three more: the documentation ran out of the view where the rows just fitted,
  and now takes only the room they leave; a list of providers the parent changed in place never
  handed what it gained; and turning an editor read-only left its list open. Its second round found
  three in what it had not read before: a press under the code was measured from the last line, so a
  diff's fillers after it went to the end instead of to that line; a row was cut by UTF-16 units,
  splitting an emoji and leaving wide characters uncut, and is now cut by the cells the code's grid
  gives each text element; and the editor took its providers out by equality, so one the app added
  that equalled the editor's went in its place. Its third round found two more: every class module
  imported the runtime's `BuildContext`, which an app's own class of that name then declared twice,
  and the list measured all its entries on every arrow key. Proposed and archived through OpenSpec
  (`openspec/specs/code-completion`, `openspec/specs/code-editor`).
- **2026-10-07 · A generic record equals only its own closed type**: .NET compares a record's
  EqualityContract, its closed type, and the twin is one class for every type argument, so
  `new Box<int>(1).Equals((object)new Box<double>(1))`, a `List<object>`'s `Contains` and a `with` copy
  answered true where .NET answers false ([#651](https://github.com/eQuantic/equantic-ui/issues/651)).
  Where C# names the type arguments the value is marked with them (`$eq.closing`), held aside so its
  members and JSON stay its own, and a generic record's or struct's `equals` compares the marks; a
  value built inside generic code carries none and is not taken for another type. The mark is the
  closed type as .NET erases it, a tuple's element names and `dynamic` gone. Of the nine conformance
  cases, the five across type arguments fail on main, and the tuple and `dynamic` cases fail on the
  first mark, which kept the display text. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-records`).
- **2026-10-07 · Photon hit-tests and lays out what it draws**: seven places where Photon took the
  pointer, read it, or laid a child, where the web does not. A target's slop took its neighbours' presses: in a
  list of 20dp rows under a finger, a press in the middle of a row ran the row below it
  ([#630](https://github.com/eQuantic/equantic-ui/issues/630)); a hit region now carries the box its
  pressable is drawn in, and the box under the point wins unless a slop in front of it stands inside
  it, the rule a padded target gives in Flutter. The frame's region lists are sized like the frame
  before's, which pays for that box and brings the pooled steady frame from 73.2 KB to 71.2, its
  ceiling down to 72. A transformed box registered its regions at its layout rect
  ([#513](https://github.com/eQuantic/equantic-ui/issues/513)); the sink places every region kind
  where a transform draws it, a rotated one is tested against its shape through an inverse the frame
  keeps only when something interactive is transformed, and a pressable follows the box it wraps. A
  text field and a sheet past their scroll view took presses outside it
  ([#635](https://github.com/eQuantic/equantic-ui/issues/635)), and carry their visible part as a code
  surface does. A bordered box laid its child over its border
  ([#629](https://github.com/eQuantic/equantic-ui/issues/629)), and the stand-in measurer gave a lone
  space zero width, so a rich paragraph measured narrower than its plain twin
  ([#285](https://github.com/eQuantic/equantic-ui/issues/285)). A field, a code surface, a sheet and a
  canvas under a scale or a rotation turned a press into a caret, a position, a cell or a point by
  subtracting the corner of their box on screen, so a field drawn twice as large put the caret at twice
  the column pressed ([#658](https://github.com/eQuantic/equantic-ui/issues/658)); every conversion
  now goes through the inverse the frame keeps. A scroll view drawn scaled revealed a focused control
  and a caret by their distance on screen, where its offset is one in its own space, and the platform's
  candidate window stood by the caret's unscaled offset
  ([#700](https://github.com/eQuantic/equantic-ui/issues/700)). Copilot's first round found four
  more, each proved failing without its fix: a transform that collapses a box onto a line left the box
  around the line taking the pointer; a row its scroll view clipped away whole kept a drawn box of no
  height on the viewport's edge, which took the lower presses of the last row shown; a turned
  completion list took the presses in the corners of the box around it; and a rich paragraph kept the
  space a break fell on in its width, and skipped the spaces it opens with. Its second round found two
  under a turn: the boxes around two rows turned together nest while the rows lie side by side, so the
  narrow row's slop took the wide row's presses, and a reveal carried a control into its scroll view's
  space as the box around it on screen, which a turn grows until the view scrolls the wrong way; both
  now go by the boxes' own corners. Its third round found that the corners had lost the clips, so a
  moved button clipped at its card's edge reached past the card: the boxes on screen are compared,
  clips included, unless a turn tilts one. Reported: a drag and a pan under a scale or a turn measure
  their travel on the screen ([#734](https://github.com/eQuantic/equantic-ui/issues/734)). Proposed and archived
  through OpenSpec (`openspec/specs/hit-targets`, `openspec/specs/box-layout`,
  `openspec/specs/text-measurement`, `openspec/specs/transformed-surfaces`).
- **2026-10-07 · A field a case apart from a member keeps its own slot**: a plain class's field and a
  property or a method a case apart lowered to one member of the twin, the shape a C# class has most:
  the own field hid a setter, which never ran, an auto-property and its field shared one slot, and a
  call reached the number a field held. Three apps met the component's form of it (equantic-web,
  Falei.pt, Cura), which EQ1007 has refused since #621, while a plain class built silently
  ([#396](https://github.com/eQuantic/equantic-ui/issues/396)). The field moves to a slot with a `$`
  after its name, read and written through its symbol everywhere, and a class with a moved field writes
  its JSON through `twinJson`, which writes the property and never the field. A component, a record and
  a struct keep EQ1007. Copilot's first round found a pattern reading the property: a property
  subpattern named the member by its text, so `this is { value: 1 }` was false where .NET is true, and a
  positional one read the members its `Deconstruct`'s outs are named after, so a `Deconstruct` the app
  wrote is called now, as a deconstruction calls it. The sweep after it found two reads the move itself
  had broken: a call of a delegate field went to the method a case apart from it, so a method that
  forwards to its delegate field (`bool Validate(int n) => validate(n)`) called itself and never
  returned, and a field called `Count` was read as the method `count()`; both reach the field's slot
  now. The second round found a derived field that kept the slot of an inherited field a case apart,
  which the derived constructor wrote over (a slot an ancestor holds is taken now, whatever the
  spellings, and the field takes a `$` more), a `Deconstruct` called once per part in an initializer
  and once per arm or alternative elsewhere where .NET calls it once (a pattern-matching operation
  holds its parts once, in a scope of its own), and a twin's JSON that read a getter twice where a
  moved field and the property's store both stood for it (each name is written once). The third round
  found a field beside an explicit interface implementation a case apart, which the slot rule read by
  the symbol's interface-qualified name (`IReads.Value`): a member's twin name is derived in one place
  now, an explicit implementation's under the name of the member it implements, as the emitter writes
  it. Proposed and archived through OpenSpec (`openspec/specs/transpiler-classes`).
- **2026-10-08 · A code editor keeps its Tab in a dialog, and undo after a pasted carriage return
  restores the text**: on the web a modal layer's focus trap heard Tab in the capture phase, before
  the editor's input, so a code editor at either end of a dialog lost Tab and Shift+Tab to it
  ([#598](https://github.com/eQuantic/equantic-ui/issues/598)); the trap now hears the key on its
  way back up and cycles only a Tab nothing consumed, the question Photon's host asks its code target.
  And an edit recorded a paste as it was handed, which the history split on LF alone while the
  document breaks lines on CR, CRLF and LF: undo after pasting "x\ry" into "abc" left "a" and "ybc"
  ([#600](https://github.com/eQuantic/equantic-ui/issues/600)); an edit now carries the text the
  document holds, and its range breaks lines as the document does. Copilot's first round found the
  history's run of typing still ending at LF alone, so a typed lone CR a host recorded ran on into the
  next character: the edit now says whether it breaks a line, and the history asks it. Proposed and
  archived through OpenSpec (`openspec/specs/code-history`, `openspec/specs/modal-focus`).
- **2026-10-07 · A builder has the members a page reaches**: `AppendFormat`, `AppendJoin`,
  `Capacity`, `MaxCapacity`, `EnsureCapacity`, the `Chars` indexer, `Length`'s setter,
  `Equals(StringBuilder)` and `CopyTo` transpiled to members the runtime's builder did not have, a
  TypeError or an undefined behind a green build
  ([#679](https://github.com/eQuantic/equantic-ui/issues/679)). `AppendFormat` and `AppendJoin`
  append what `string.Format` and `string.Join` write, by the same lowering, and `Capacity` follows the
  chunks .NET allocates through every edit, matching .NET on 41 measured sequences. An interpolated
  `Append` appends each part in turn, as .NET's handler does, where every hole was read first
  (`$"{b.Length}{b.Length}"` held "00"), a named argument is bound to its parameter, and a text longer
  than the browser's string is .NET's `OutOfMemoryException`. A provider other than the current
  culture on `Append`, `GetChunks` and the span overloads fail the build. Proposed and archived
  through OpenSpec (`openspec/specs/transpiler-bcl`).
- **2026-10-08 · A curve in the browser is the record C# reads**: a `Curve` was two other shapes in the
  browser, an array in the generated design system and a preset name in the runtime's `MotionSpec`, so
  `Curve.Standard.X1` and `Motion.Press.Curve.X1` read undefined, and `new Curve(…)` as a transition's
  easing built with no diagnostic and threw "is not a constructor" in Falei.pt
  ([#518](https://github.com/eQuantic/equantic-ui/issues/518)). `Curve` carries `[TwinIsData]` now, as
  `Color` does, and every producer writes its data, `{ x1, y1, x2, y2 }`, each point the single C#
  holds: the design system's presets and motion roles, `TransitionSpec`'s default, the lowering and a
  page's state, and a data twin's text writes a float member as a single. `CurveEvaluator` is
  `[ServerOnly]`, because a web transition is a CSS timing function the browser evaluates, and the
  host-only fence asks about an extension's home instead of its receiver, so `curve.Ease(t)` fails the
  build with EQ2010 where it built and threw; the same hole had let `EffectiveTypeStyle`'s extensions
  through on a `Text` and a `TypeStyle`. 16 of the 19 new conformance cases fail on the base, the other
  three comparing a preset with itself. The review found a record member's method group bound to the
  companion, which carries neither `equals` nor `toString`, so `Curve.Standard.Equals` threw making the
  delegate and `ToString` answered `[object Object]`, on a `Color` as on a `Curve`: each group answers
  through the helper its call uses, the receiver read once. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-vocabulary-values`).

- **2026-10-10 · Type that follows the window**: a handoff sizes its headings as
  `clamp(34px, 4.2vw, 54px)`, and a `TypeStyle` had one size in points, so falei.pt sampled the
  clamp per window class with an `AdaptiveNode` that put every heading in the document three times.
  `TypeStyle.WithFluidSize(min, percentOfWindow, max)` carries a `FluidSize`; the web writes the
  clamp, a unitless line height and an `em` letter spacing on both targets, Photon measures and paints at the window it lays
  out against (`TypeStyle.AtWindow`), an email sets the ceiling, and `WithSize` gives the fluid size
  way to a size in dp ([#652](https://github.com/eQuantic/equantic-ui/issues/652)). Proposed and
  archived through OpenSpec (`openspec/specs/typography`).
- **2026-10-10 · A layout follows its box**: the first external consumer, falei.pt, needed three
  things a fixed point could not say. A `Drawing` takes a `SizeValue` width, so `SizeValue.Fill` draws
  it at its column's width with the height its artwork's aspect gives; a `Positioned` child is placed
  by a fraction of its stack (`TopFraction`, `StartFraction`, …) plus a point offset, and shifted by a
  fraction of its own size (`ShiftX`, `ShiftY`), the way a label centres on a map point; and
  `GridTrack.AutoFill(min)` repeats a column as often as it fits, `repeat(auto-fill, minmax(…))` on the
  web and the same count on Photon. Both web targets lower byte-identically and Photon measures the
  same boxes. `Drawing.Width` is now a `SizeValue`, the one break, listed in Upgrading
  ([#636](https://github.com/eQuantic/equantic-ui/issues/636)). Proposed and archived
  through OpenSpec (`openspec/specs/layout`).
- **2026-10-07 · A record and a struct copy as C# copies them**: a record that declares its own copy
  constructor was copied by `with` onto its prototype, every member and none of the constructor's body,
  so a deep copy it wrote was shared and a member it leaves alone kept the original's value
  ([#589](https://github.com/eQuantic/equantic-ui/issues/589)); and a mutable struct or a value tuple
  was the same object behind every name C# copies it into, an assignment, an argument, a return or a
  boxing, so a write through one showed through all ([#560](https://github.com/eQuantic/equantic-ui/issues/560)).
  `with` copies through a step per level of a record whose chain declares a copy constructor, and the
  twin copies a mutable struct or tuple on write (`ValueCopies`, beside `ValueFlow`), with `this` copied
  where it leaves its struct's member, a boxing a box of its own, and a delegate made from a method of the
  value bound to a copy of it. 23 of the 26 conformance cases fail on main and all pass here; the three
  that hold on main are a closure reading the variable and a base's copy constructor reaching the derived
  level, declared and synthesized, kept as pins. The runtime's structs are
  all readonly, so its twins do not change. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-records`).
- **2026-10-07 · An adaptive arm is laid out where it stands**: three ways an `AdaptiveNode`'s arm
  was not laid out as written, found building eQuantic Auth's landing page
  ([#669](https://github.com/eQuantic/equantic-ui/issues/669),
  [#670](https://github.com/eQuantic/equantic-ui/issues/670),
  [#671](https://github.com/eQuantic/equantic-ui/issues/671)). A gate's name kept a fractional
  threshold's dot, `eq-vc703.7037`, which a selector reads as two classes, so Chromium dropped every
  rule of the gate and each arm showed at every width; the point is an underscore now, and the
  threshold travels as ten-thousandths of a dp, because C#'s `"0.####"` of a float had spelled
  1066.6667 `1066.667` on the server where the browser wrote `1066.6667`. Every arm was lowered on no
  axis and without its parent's rule, so a `Gap` arm vanished and a `Positioned` arm in a `Stack` fell
  into the flow; a container now places each arm as a direct child, inside its gate, in both twins.
  Photon had both of those, and a line and a grid now lay out the arm in the node's place
  (`LaidOutChildren`) while a stack reads `Positioned` off the arm it measured. The node's own
  `AlignSelf` and `GridSpan` are no longer read (Photon read them); an arm's own place it. The pooled
  frame of the perf harness fell from 73.2 to 71.1 KB on the way: the flex pass's `foreach` over its
  node boxed an enumerator on every measure. Measured in Chromium on the server's own output of the
  issues' trees, before and after. Found, not changed: Photon ignores `MediumFrom` and
  `ExpandedFrom` ([#735](https://github.com/eQuantic/equantic-ui/issues/735)), and a component that
  builds a Spacer takes no space in a Photon column
  ([#736](https://github.com/eQuantic/equantic-ui/issues/736)). Proposed and
  archived through OpenSpec (`openspec/specs/adaptive-layout`).
- **2026-10-07 · A Flexible keeps the weight it was given**: the constructor raised a zero weight
  to 1, so `Flexible(child, flex: 0, basis: 540)` rendered on the server as `flex: 1 1 540px` and
  grew, while the browser's twin, which never clamped, wrote `flex: 0 1 540px` for the same node;
  Cura's picture grew from 540 to 657 at a 1440 window and squeezed the text beside it
  ([#680](https://github.com/eQuantic/equantic-ui/issues/680)). A zero weight takes no share now, as
  Flutter's flex 0 and CSS's flex-grow 0 take none: it keeps its basis, or starts from its content
  (`auto` on the web, the main axis decided by the content on Photon), on the server, in the twin
  and on Photon, whose single-line pass used to drop a zero that reached it through an object
  initializer. A negative weight, basis or shrink, and a basis that is not finite, is refused where
  it is written, on the C# accessor and in the twin after its trailing config. Measured in Chrome,
  pinned on each side, in the component parity fixture and on Photon, and proved both ways. The
  review then found Photon taking an overflow back from a zero weight by rules of its own: it stopped
  the item at its child's min-content and ignored its shrink factor, and a zero weight holding text
  was cut first. It gives space back now as the web's `min-width: 0` and shrink factor let it,
  together with the other items that shrink, on Chrome's numbers; and `FlexNode.Wrap` says where
  Photon's wrapping pass still departs from the web
  ([#728](https://github.com/eQuantic/equantic-ui/issues/728)). Copilot's first round found the slot
  painting a fixed child at the item's size: a 400 box in an item shrunk to 300 was drawn at 300,
  where a browser keeps it at 400 and lets it overflow. The item takes the slot now and a fixed child
  keeps its own size, and `Flexible.Shrink` no longer says shrinking never crosses the min-content
  floor. Its second round found the classifier behind that rule reading the declared size of nine
  of the fourteen node types that declare one, so a 320 camera preview was drawn at 300: it reads
  all of them now, a scroller's width only up to the slot as the web caps it, and a test that
  enumerates the vocabulary fails on the next one it misses. The last round found that ceiling
  stopping at a wrapper (`Pinned(ScrollView(…))` kept painting at 400 in a 300 item) and a wrapping
  line that holds still giving a Flexible its child's width instead of its basis: the ceiling now
  reaches the scroller while it measures, a wrapping line builds its items as the slot does, and
  the zero-weight shrink contract is stated for rows, Photon's single-line column taking nothing
  back from an overflow yet. A rehearsal of the merge with #739, which lays an AdaptiveNode's arm out
  in the node's place, found the classifier asking the AdaptiveNode, which declares no size, so an
  arm of 400 was drawn at 300, and a scroller capped on a wrapping line scrolling by 400 where Chrome
  scrolls by 500, because a scroller kept the range of its first measure: the classifiers now ask
  the node a child measured to, the arm for an AdaptiveNode, and a scroller registers the range of
  the measure the tree keeps. The same question, asked of the other flex numbers, found two more. A Spacer raised a weight below 1 to 1,
  in C# and in the twin, and now refuses it where it is written, as Flutter asserts `flex > 0`
  ([#691](https://github.com/eQuantic/equantic-ui/issues/691)). And the twin wrote a basis raw where
  the server wrote it through `TokenCss.Px`, so a basis of 540.125, or the float 540.12 the twin
  holds as 540.1199951171875, hydrated as another class; it goes through `px` now, the twin every
  other length already used ([#692](https://github.com/eQuantic/equantic-ui/issues/692)). Riding
  along, the wiki stopped describing an Image that does not ship: SupportedFeatures names
  `eQuantic.UI.Images` and what it ships, and the email example's logo has the height `Image`
  requires ([#684](https://github.com/eQuantic/equantic-ui/issues/684)); and its button is a Link
  around a painted Box, because an email refuses a Button
  ([#694](https://github.com/eQuantic/equantic-ui/issues/694)). Proposed and archived through
  OpenSpec in seven changes (`openspec/specs/flex-layout`).
- **2026-10-10 · A copy of a generic record or struct keeps its closed type**: main was red since #697
  ([#751](https://github.com/eQuantic/equantic-ui/issues/751)). A mutable struct's `$clone` and a
  record's `with` through a declared copy constructor build the copy without its constructor, so the
  copy carried no closed type, and #689's `sameClosure` takes an unmarked value for any other: a boxed
  `Pair<double>` equalled a `Pair<int>`. The copy is marked as its source was, where it is allocated
  (`$eq.closingLike`, which `withPatch` uses too), so a copy constructor or an `init` accessor that
  compares the copy meets its closed type, and both name their binding `$copied`, as #661's guard asks.
  Main's CI runs had stayed queued, so the suites of the pull requests that merged main found it.
- **2026-10-08 · A null argument is measured over the translated surface, and a twin refuses it by
  name**: one measurement instead of one fix per report
  ([#569](https://github.com/eQuantic/equantic-ui/issues/569)). `NullArgumentConformanceTests` derives
  the surface from the BCL audit's record and reflection, lets eqc's own diagnostics say what it
  translates, and calls each member with a null for each reference parameter on both sides, a control
  without the null beside it. LINQ's `Max`, `Min` and `ToDictionary`, a sequence named by its
  parameter, `CompareTo(object)`, `new Guid(text)`, `GetUnicodeCategory` and the cancellation pair refuse
  a null as .NET does now, 67 probes. The 402 left are a baseline that only shrinks, each with its
  reason, most of them members lowered to JavaScript's own method, where refusing a null by name is a
  guard at every call, a decision. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-exceptions`).
- **2026-10-06 · A nested class is a module of its own, named by its owner**: a class declared inside
  another one had no module, so `Roster.First()` building a private `Row` threw, and where a top-level
  class had its name the nested one resolved to it, so `new Cart().Size()` read the top-level `Item`'s
  3 for its own 9 ([#584](https://github.com/eQuantic/equantic-ui/issues/584)); a nested record wrote
  the module a top-level record of its name writes, and the two were refused (EQ2009); a nested static
  class outside a component had no module. Every class, static class, record and struct declared
  inside another type is a module named by the types that contain it and its own name joined by `$`
  (`Cart$Item`), which no C# type can take, and every reference to it, a construction, a type test, a
  static member, an operator, a zero and an annotation alike, names that twin and imports it, through
  one name the parser, the resolver and the emitters read; one inside a server-only class, an
  exception or an attribute has none, and client code that reaches it, by a name, an alias, `using
  static`, an operator or a zero, is refused with EQ2010, the import every module makes being the net
  under the fences; one inside a type the runtime provides is the runtime's. A record's text keeps its
  C# name. The runtime's one nested type is `CodeBlock$CodeMetrics`. The server names the page it
  serves by the same rule, one file linked into both (`TwinName.OfType`): a page declared inside a
  class asked the browser for a module named by its simple name, which nothing writes any more, and
  one inside an owner that never crosses has no route and cannot be mapped. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-10-07 · A collection and an indexer answer as .NET's do**: a list built with an argument and
  an initializer took one or the other, `new List<int>(10) { 1, 2 }` empty and
  `new List<int>(source) { 3 }` a second declarator
  ([#564](https://github.com/eQuantic/equantic-ui/issues/564));
  `ToDictionary` refused every comparer, `StringComparer.Ordinal` included, `GroupBy` too, `ToLookup`
  called one as an element selector and `Distinct` dropped whatever it was handed
  ([#578](https://github.com/eQuantic/equantic-ui/issues/578)); a range over a type with a
  `Slice(int start, int length)` called JavaScript's `slice(start, end)` on the twin, three elements
  where .NET slices two ([#585](https://github.com/eQuantic/equantic-ui/issues/585)); a twin read
  through `IReadOnlyList<T>` or `IList<T>` read a subscript and a `length`, null where .NET says 19
  ([#586](https://github.com/eQuantic/equantic-ui/issues/586)); and `ICollection<T>`'s `Add` and
  `Clear` were an array's `push` and `splice`, which a set, a linked list and a dictionary's pairs
  lack ([#593](https://github.com/eQuantic/equantic-ui/issues/593)). A list is one array, what its
  constructor copies and then its elements; a LINQ operator's comparer passes the collection fence
  (EQ2007), dropped where it asks for the default; a range over a twin calls its `Slice` with a
  length, in the order C# reads its parts, and one handed to an indexer over `Range` fails the build
  (EQ2004); a list's face reads, writes and counts through the runtime's `item`, `setItem` and
  `count`, which answer an array and a twin alike, a twin counted by its own `Count` before a `Length`
  beside it; and `ICollection<T>`'s `Add` and `Clear` reach the runtime's `add` and `clear`. The
  review before the pull request opened found a complex element initializer written as an empty object
  and an indexer over `Range?` taking the slice path, Copilot's first round a read through a null face
  answering 0 and GroupBy's named arguments read by their position, and its second a list's capacity
  dropped unread, which never ran its call and built a list where a negative one throws, all fixed; a
  `T[]` behind the faces grows where .NET refuses, as it did before,
  [#711](https://github.com/eQuantic/equantic-ui/issues/711). 97 of the 115 new conformance cases fail
  on main, and 14 of the 16 new Compiler cases; all of them pass here. One gap of the null-argument
  baseline closes with it, ToLookup's null comparer, 402 entries to 401. The served runtime grows 686
  gzipped bytes over what main serves, the twins' reads through a list's face and the runtime's
  helpers behind it. Proposed and archived through OpenSpec (`openspec/specs/transpiler-bcl`,
  `transpiler-sequences` and `transpiler-expressions`).
- **2026-10-08 · A class of the app's dispatches, enumerates and throws as .NET does**: a method that
  hides an inherited one, with `new` or the same signature and no `override`, was the override of the
  hidden one on its twin, so the build refused `A a = new B(); a.Name()` where A was the app's (EQ1007)
  and ran B's where it was .NET's, `public new int GetHashCode()` answering every hash of the object
  ([#563](https://github.com/eQuantic/equantic-ui/issues/563)). It holds a name of its own on its twin
  (`name$1`), which every call the model binds to it reaches. A class that implements `IEnumerable<T>`
  had no `[Symbol.iterator]`, so `foreach`, a spread, `string.Join` and LINQ threw over it
  ([#612](https://github.com/eQuantic/equantic-ui/issues/612)): each consumer walks the
  `GetEnumerator()` C# binds for it, a `foreach` over the class its public one and LINQ the interface's,
  an enumerator the app wrote and a struct's included. An exception class of the app's was an `Error`
  built by its symbol, with none of its members
  ([#611](https://github.com/eQuantic/equantic-ui/issues/611)): it is a class over the runtime's
  exception base, whose base call hands what a `new` of its .NET base hands since #558, a generic one
  carrying its construction's types before its constructor runs. Visual Studio's exception template
  builds as it is written: the constructor only .NET's serialization calls is no branch of the twin, and
  a call of one the browser would make is refused (EQ1009). What a twin cannot answer as C# does is
  refused too: a type that implements `IEnumerable<T>` over two types, a non-generic `GetEnumerator()` or
  a `Current` that does not hand back the answer of the member the twin keeps (EQ1007), and an exception
  built or tested where a type argument it carries is a type parameter (EQ2014). An exception class
  declared inside another type is a class too, named by its owner, and what an exception class declares
  crosses as it does: #654 had kept both out while an exception had no module. 66 of the 71 new
  conformance cases fail on the head this merges over, the queue's at f03bcb62, and the five that pass
  are answers it had right; the 13 Compiler cases of the second review fail before it and pass after.
  The served runtime grows 500 gzipped bytes over what that head serves, the exception base and the
  walk of an enumerator the app wrote. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`, `transpiler-sequences` and `transpiler-exceptions`).
- **2026-10-06 · A number and a date print in the page's culture**: the browser wrote a number with no
  specifier as JavaScript's invariant text wherever C# writes one, a concatenation, an interpolation
  hole, `ToString()`, `Convert.ToString`, a `StringBuilder` and a record's text
  ([#454](https://github.com/eQuantic/equantic-ui/issues/454)); the formatter guessed what the compiler
  knew, so a whole double took `D`, a `nint` was a double and the per mille sign was `‰` everywhere
  ([#455](https://github.com/eQuantic/equantic-ui/issues/455)); `DateOnly`, `TimeOnly` and
  `DateTimeOffset` printed through twins that knew no culture
  ([#469](https://github.com/eQuantic/equantic-ui/issues/469)); a custom date picture wrote `/`, `:`,
  `z` and `g` as they stand ([#470](https://github.com/eQuantic/equantic-ui/issues/470)); a page had a
  culture only when the app had a string catalog, and formatted in its host's locale otherwise
  ([#471](https://github.com/eQuantic/equantic-ui/issues/471)); `N`, `F`, `C` and `P` were laid out
  by `Intl`, with ar-EG's own digits, a no-break space and two digits where .NET reads three
  ([#634](https://github.com/eQuantic/equantic-ui/issues/634)); and a plain class wrote `[object Object]`
  and a plain struct a record's text, where .NET writes the type's full name
  ([#570](https://github.com/eQuantic/equantic-ui/issues/570)). The server writes the format culture's
  `NumberFormatInfo` and `DateTimeFormatInfo` on every page and answers a switch from
  `/_equantic/culture/{name}.json`; the browser draws every number and date from them, a calendar's
  names among them, and a page with no culture installed is in the invariant culture. 176 of the 222
  conformance cases, run on both sides, failed against main with the culture installed as main installs
  it on a page with a catalog; the other 46 are neighbours that already held, kept as pins. EQ2109 is
  retired. Ten entries leave #715's null-argument baseline, seven that now answer as .NET does and
  three the build now refuses. The served runtime grew 3,834 gzipped bytes. Proposed and archived
  through OpenSpec (`openspec/specs/page-culture`, `runtime-dates`, `transpiler-bcl`,
  `transpiler-records`).
- **0.2.0-preview.61 released** from `a7d5f3de`: a component that hears the server on a typed topic
  (#647), a page that requires its authorization and a Server Action that refuses another site's
  request (#686, #737), a layout that follows its box and type that follows the window (#648, #665),
  a control's press and focus on every target with a 24dp floor under a pointer (#617, #628), the
  code editor's completion (#618, #653, #733), a hot reload that keeps the page's state (#666, #672),
  the image optimizer on SkiaSharp (#730), one tree drawn alike by every producer with Photon's
  hit-testing and text layout (#688, #690, #699, #739, #741, #749), a number and a date in the
  page's culture (#637), and the browser's answers made .NET's for a class, a record and a struct
  as C# builds and copies them (#608, #621, #654, #689, #696, #697, #708, #752), collections and
  indexers (#594, #668, #707, #709), dates, null-conditionals and null arguments (#660, #588, #656,
  #715), names and imports (#661, #705), strings, builders and exceptions (#607, #667, #748), a
  curve (#731), and an ordinal dictionary with a fragment under a floating header (#579), with a
  page that answers HEAD (#610), the conformance harness's own comparison (#609) and the release's
  own issue (#756).
  *([v0.2.0-preview.61](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.61))*
- **2026-10-11 · A LINQ overload answers as its own .NET overload**: four overloads #715's measurement
  found lowered as a sibling they resemble, and a fifth its review did. A default value was called as a
  predicate ([#720](https://github.com/eQuantic/equantic-ui/issues/720), and `SingleOrDefault`'s,
  [#760](https://github.com/eQuantic/equantic-ui/issues/760)), the third sequence of a `Zip` as a result
  selector ([#722](https://github.com/eQuantic/equantic-ui/issues/722)), a mean of longs through a method
  group added a BigInt to a number seed, a nullable mean divided by its nulls, an empty one answered
  `NaN` and a mean of ints past 2^53 was rounded ([#719](https://github.com/eQuantic/equantic-ui/issues/719)), and `SequenceEqual` with a comparer
  answered its first sequence while the one without compared JSON text
  ([#721](https://github.com/eQuantic/equantic-ui/issues/721)). Each is a twin in `$eq.linq` now, handed
  the bound overload's arguments by the parameter each binds to (`LinqArguments`), a selector named
  first and a string under `?.` included, and `SequenceEqual`'s comparer passes the collection fence. `GroupBy` and `ToLookup` type their
  accumulator in a type-checked module ([#727](https://github.com/eQuantic/equantic-ui/issues/727)). 50
  of the 69 new conformance cases fail at a7d5f3d; the 19 that pass are the neighbours kept as pins. 36
  entries leave the null-argument baseline. The served runtime grows about 700 gzipped bytes. Found on
  the way: a lambda parameter of type `long` or `decimal` annotated `number` in a type-checked module
  ([#758](https://github.com/eQuantic/equantic-ui/issues/758)), a query with `let`, a second `from` or
  `into` that answers something else ([#761](https://github.com/eQuantic/equantic-ui/issues/761)), and a
  value tuple printed as `1,2` ([#762](https://github.com/eQuantic/equantic-ui/issues/762)), and a
  `Decimal` that never overflows ([#764](https://github.com/eQuantic/equantic-ui/issues/764)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-sequences`).
- **2026-10-11 · A queue, a stack and a sorted set copy and combine as .NET's do**: two gaps #715's
  measurement found in the collections. `Queue<T>.CopyTo`, `Stack<T>.CopyTo` and every member of
  `SortedSet<T>` that combines or compares two sets (`CopyTo`, `UnionWith`, `IntersectWith`,
  `ExceptWith`, `SymmetricExceptWith`, the six questions, `RemoveWhere`) were a `TypeError` in the
  browser ([#723](https://github.com/eQuantic/equantic-ui/issues/723)); each is .NET's algorithm in
  the runtime now, its refusals in .NET's words and order, and of two elements a sorted set finds equal
  (`1.0m`, `1.00m`) a union and an intersection keep the one .NET keeps. A null source handed to a
  collection's constructor built an empty collection, or a `TypeError` for a list, where .NET refuses
  it by name ([#726](https://github.com/eQuantic/equantic-ui/issues/726)): eqc hands the factory the
  name of the parameter the source binds to, the queue, stack and linked-list factories tell a
  capacity from a collection as the constructors do, and `new List<T>(collection)` is a twin,
  `$eq.collections.listCopy`, a string read by its UTF-16 chars. 78 of the 86 new conformance cases
  fail at a7d5f3d; 23 entries leave the null-argument baseline. The served runtime grows about 1,500
  gzipped bytes. Found on the way: those collections keep enumerating after they change
  ([#765](https://github.com/eQuantic/equantic-ui/issues/765)), and `RemoveWhere` asks its predicate
  in the set's order where .NET walks its tree breadth first
  ([#766](https://github.com/eQuantic/equantic-ui/issues/766)). Proposed and archived through OpenSpec
  (`openspec/specs/runtime-collections`).
- **2026-10-11 · A release finishes what nuget.org refused**: the tag run of `0.2.0-preview.61`
  pushed 33 of its 50 packages and stopped on three 500s from nuget.org, and five reruns of the job
  died on packages that were already there, since the loop started from the top each time and a
  duplicate answered 500 where it answers 409
  ([#759](https://github.com/eQuantic/equantic-ui/issues/759)). The 17 still owed went up from the
  tag run's own artifact through a one-off workflow, and the release page was written by hand. Now
  one script publishes (`scripts/publish-packages.sh`): it skips what nuget.org lists, goes on to the
  next package when one fails, tries the failed ones again together after 30, 60, 120 and 240
  seconds, and fails at the end naming what is still owed. A push refused for the key is not tried again, and the list goes on.
  `publish-nuget` runs it, and so does `Publish a release`, a workflow run by hand that finishes a
  release from the packages of its tag's own run, any other run refused, and writes its page
  (`scripts/release-page.sh`, which `release-github` runs too). `scripts/check-publish-packages.sh`
  runs the loop against a stub on every pull request, with ten controls that each break it one way
  and must fail the case that guards it. Proposed and archived
  through OpenSpec (`openspec/specs/release-publishing`).
- **2026-10-11 · A string splits, and searches from a start, as .NET does**: two gaps #715's measurement
  found and one #748's review did. `string.Split` was JavaScript's `split` of its first argument: an
  array of separators was one text joined by commas, an empty one cut the text into its characters, the
  count was dropped, `TrimEntries` ignored, and `RemoveEmptyEntries` read from its spelling, so options
  in a variable were lost ([#753](https://github.com/eQuantic/equantic-ui/issues/753)). It is two twins
  of .NET 10's `SplitInternal` now, `$eq.text.split` for one separator and `$eq.text.splitAny` for a set
  (white space where it is null or empty, `Split()` included, so `splitOnWhiteSpace` goes), handed the
  bound overload's count and options by parameter. `IndexOf` and `LastIndexOf` of a string from a start,
  and for a count, were JavaScript's, which take no count and read `lastIndexOf`'s start as where a match
  may begin ([#724](https://github.com/eQuantic/equantic-ui/issues/724)); they are the runtime's ordinal
  searches now, their range and a null value refused as .NET refuses them. A float, a double and an enum
  a `StringBuilder` is handed already printed as .NET prints them since #637, and are pinned now
  ([#750](https://github.com/eQuantic/equantic-ui/issues/750)). 55 of the 73 new split and search
  conformance cases fail at 18509220, and the builder's 10 pass there; 10 entries leave the
  null-argument baseline. The served runtime grows about 680 gzipped bytes. Found on the way: a float
  or an enum boxed into `object` prints as the browser holds it
  ([#768](https://github.com/eQuantic/equantic-ui/issues/768)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-10-11 · Track D's second round: what a phone offers, and how C# reaches it**: every
  developer capability of iOS 26 and 27 (355) and of Android 16 and 17 with Jetpack and Play
  services (323) catalogued with its route from C# and its .NET binding, in
  `docs/platform-catalog/`; half of iOS and 60% of Android is bound today and needs only a contract,
  most of the rest needs a Swift or Kotlin connector the SDK ships, a per-app artefact, or .NET 11,
  and what only Compose or KSP reach has no C# route. The epic
  [#774](https://github.com/eQuantic/equantic-ui/issues/774) holds D8–D34; the design is
  [`PHONE-CAPABILITIES-PLAN.md`](PHONE-CAPABILITIES-PLAN.md), and `ROADMAP.md` gained Track D. Found
  on the way: an app built with the iOS 27 SDK does not launch
  ([#796](https://github.com/eQuantic/equantic-ui/issues/796)), and the Apple shell's callbacks are
  not AOT-safe on a device ([#795](https://github.com/eQuantic/equantic-ui/issues/795))
  ([#809](https://github.com/eQuantic/equantic-ui/issues/809)).
- **2026-10-11 · A value converts, and a date parses, as .NET does**: two gaps #715's measurement found.
  `Convert.ToBase64String`, `ToBase64CharArray`, `ToHexString` and `ToHexStringLower` were `String()` of
  the array, so `new byte[] { 1, 2, 255 }` was `1,2,255` where .NET writes `AQL/` and `0102FF`
  ([#716](https://github.com/eQuantic/equantic-ui/issues/716)); they are twins of .NET 10's `Convert` in
  `$eq.convert` now, handed the bound overload's arguments by parameter, line breaks and refusals
  included, and a span that is not a collection expression fails the build. `TryParse(string, out T)` of
  a `DateTime`, a `DateTimeOffset`, a `TimeOnly` and a `TimeSpan` called a `tryParse` the runtime did
  not have, and `DateOnly`'s answered the date or null
  ([#718](https://github.com/eQuantic/equantic-ui/issues/718)); each answers true or false over its
  `Parse` now, the type's default in the out argument where it fails, and the DatePicker says
  `DateOnly.TryParse` as its comment wanted to; their other overloads (a provider, styles, a span) fail
  the build, since the twin would read the text and never write the out argument. `TimeOnly.Parse`
  reads .NET's invariant grammar, so `9:30 PM` is 21:30 where it was half past nine in the morning,
  `25:00` and trailing text are refused, and a fraction rounds to the tick as .NET rounds it. 99 of the
  102 new conformance cases fail at 20069215; 35 entries leave the null-argument baseline, 17 answered
  and 18 refused at the build. The served runtime grows about 1,150 gzipped bytes. What `TryParse`
  inherits from `Parse` is filed: the invariant culture read where .NET reads the current one
  ([#806](https://github.com/eQuantic/equantic-ui/issues/806)), and the forms `DateTime`,
  `DateTimeOffset`, `DateOnly` and `TimeSpan` do not read, or read wrongly
  ([#807](https://github.com/eQuantic/equantic-ui/issues/807)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-10-11 · An Android app keeps its screen, turns, and answers back**: three of the blockers
  between an app built with the SDK and the Play Store, measured on the Android emulator (API 36,
  Vulkan) at 1850922. The Wallet sample came back on its first tab after Home, because the activity
  built a new host whenever Android handed its surface back
  ([#771](https://github.com/eQuantic/equantic-ui/issues/771)); the host now lives as long as the
  activity, follows dark mode and density itself, and the generated launcher handles a resize and a
  hardware keyboard too. Back left the app with a dialog still open
  ([#772](https://github.com/eQuantic/equantic-ui/issues/772)): `PhotonHost.Back()` now runs the
  Escape binding the open layer already declares, `CanGoBack` says up front whether there is one, the
  activity registers for back only while it is true so predictive back keeps its "leave the app"
  animation, the back key takes the same path, the launcher declares predictive back, and a
  `ListDetail`'s compact detail binds Escape to `OnBack`. Every rotation crashed the app, on `main`
  as well ([#794](https://github.com/eQuantic/equantic-ui/issues/794)): the swapchain tested for
  `VK_SUBOPTIMAL_KHR` under a value Vulkan does not define, and with that fixed the buffer was still
  one rotation behind the window. It now declares its images upright and takes the window's own size.
  Found on the way: a local function's return type is lost in the transpiled TypeScript
  ([#793](https://github.com/eQuantic/equantic-ui/issues/793)), and a screen's state resets when the
  window crosses an adaptive breakpoint, as a phone does when it turns
  ([#797](https://github.com/eQuantic/equantic-ui/issues/797)). Proposed and archived through
  OpenSpec (`openspec/specs/system-back`, `openspec/specs/native-app-lifecycle`).
- **2026-10-11 · A phone opens its keyboard**: the first blocker between a Photon app and a store
  ([#770](https://github.com/eQuantic/equantic-ui/issues/770), under #195). The phone shells handed the
  host touches only, so no keyboard ever opened and a field on a phone took no character. A phone's
  keyboard edits a document rather than sending keys, so the host now takes the field's whole new state,
  Flutter's `TextEditingValue`, through `PhotonHost.UpdateEditingValue`, with the composition inside the
  text and drawn underlined, and a platform-free `TextInputSession` tells a shell after each frame
  whether the keyboard opens, starts over, closes or takes a value the app changed, never echoing an
  edit back to the keyboard that made it. A code surface and a sheet stay on the desktop's keys. The
  keyboard's area is the host's `ViewInsets`: the tree lays out above it, the safe area under it counts
  once, a frame laid out shorter reveals the field being edited, and where nothing scrolls the screen is
  lifted until the field shows. The keyboard's Done submits and puts the keyboard away. Android answers with an input
  connection over a mirror of the field; iOS edits an invisible text view at the caret, so UIKit's own
  autocorrection, dictation and composition run against it. A keyboard attached to the phone copies,
  cuts and pastes through the system clipboard, which both shells now give the host and register as
  `ITextClipboard`, so a page's own Copy button works on a phone too
  ([#776](https://github.com/eQuantic/equantic-ui/issues/776)): without it, a cut from that keyboard
  deleted the selection and kept it nowhere. The Android activity now runs the app as every other
  entry point does: it never had, so a component's `context.GetService` answered null on Android and a
  `SetState` from another thread was not marshalled there
  ([#829](https://github.com/eQuantic/equantic-ui/issues/829)). Found on the way and filed: a code
  block's short line drawn cut with an ellipsis on both phones
  ([#831](https://github.com/eQuantic/equantic-ui/issues/831)), and ⌘V on iOS asking to paste text
  another app copied ([#832](https://github.com/eQuantic/equantic-ui/issues/832)). Proposed and
  archived through OpenSpec (`openspec/specs/phone-keyboard`).
- **2026-10-12 · A type of a referenced project that a page uses is a module of the bundle**: a
  component that used a type of ANOTHER project of the solution built with no diagnostic and failed in
  the browser, `new Cursor(0)` and `Palette.Names` written into the page's module with nothing
  importing them ([#624](https://github.com/eQuantic/equantic-ui/issues/624)). eqc tells a type it
  writes a module for by asking whether it is declared in source, and a referenced project reached it
  only as the assembly MSBuild resolved, where no type has one. The SDK now writes the projects the
  app references, directly or through another, from the references the build already resolved, and
  eqc compiles each one's source as a compilation of its own that the app references in place of the
  assembly, so each keeps its global usings and its internal types. A type of one is a module when a
  written module imports it, and only then: the build follows the imports and compiles a type where
  it is reached, so a Domain or a Persistence project costs what the pages use of it, and a Server
  Action's body names its server code freely. A reached type is held to the app's own rules at its
  own file, a `[ServerOnly]` one is refused where the page names it, and two reached types of one
  name are EQ1005. A member marked `[ServerOnly]` is refused in the code of its own type too, which
  an app with no library gains as well: a component's own `Build` calling its `[ServerOnly]` method
  was written as a call to a member the twin does not have, and is EQ2010 now. A catalogue's id is
  decided once for the build, so an app's `Strings` and a library's do not share a key, and a
  referenced project's catalogue contributes the keys read. What a module names is read from what is
  written and nothing else: a Server Action's body, a `[ServerOnly]` method, `nameof`, an attribute
  and a constant written as its value reach nothing, each by the rule of whoever leaves it out. The
  app is known to the build by the assembly name its project evaluates to, which the SDK hands, so
  an app named apart from its project file is the friend a library's `InternalsVisibleTo` names. A
  list of projects that was handed and does not hold stops the build (EQ0001) and is never read as
  fewer projects. One
  case is stricter than it was: a record of a referenced project that crossed as data alone has a
  twin now, the whole record, so a method of it that a browser cannot run fails the build at that
  method though no page calls it ([#826](https://github.com/eQuantic/equantic-ui/issues/826)). The
  build loop left the CLI's top-level statements for the compiler library (`AppBuild`), where 62
  tests run it over a solution written to disk, and each piece of the change, taken back in turn,
  fails at least one of them. An app that references no project writes byte for byte what it wrote,
  the dashboard sample's 289 files, and a real solution of five referenced projects writes the same
  files with and without the list, within the noise of a run. `samples/SharedLibrary` is the proof in
  a browser, read by CI after it builds (`scripts/check-shared-library-sample.sh`). Found on the way
  and filed: a Server Action that reads a file is refused as client code
  ([#816](https://github.com/eQuantic/equantic-ui/issues/816)), the app's own `[ServerOnly]` type
  called from a page builds in silence
  ([#823](https://github.com/eQuantic/equantic-ui/issues/823)), a page that reads a string imports a
  module nothing writes ([#824](https://github.com/eQuantic/equantic-ui/issues/824)), and choosing
  the neutral language asks for a catalog that does not exist
  ([#825](https://github.com/eQuantic/equantic-ui/issues/825)). What is not there yet is filed too:
  a factory for a referenced project's component
  ([#818](https://github.com/eQuantic/equantic-ui/issues/818)), a page or a Server Action declared in
  one ([#819](https://github.com/eQuantic/equantic-ui/issues/819)), what a source generator writes in
  one ([#820](https://github.com/eQuantic/equantic-ui/issues/820)), an edit to one while the app runs
  ([#821](https://github.com/eQuantic/equantic-ui/issues/821)), and a static member read off a
  package's type ([#822](https://github.com/eQuantic/equantic-ui/issues/822)). A referenced project's
  source is read as the app's own is, from its directory and with no `#if` symbol defined, which is
  not what the C# compiler was given, for either
  ([#828](https://github.com/eQuantic/equantic-ui/issues/828)). A module's import is still mapped
  back to a declaration by its name, so a type named where no reference is written (a cast, a
  `default`) is reached when the app has a type of that name
  ([#830](https://github.com/eQuantic/equantic-ui/issues/830)). Proposed and archived
  through OpenSpec (`openspec/specs/referenced-projects`).
- **2026-10-12 · What a review of #827's last commits found**: three defects, each measured on main
  after #827 merged. A constant or `nameof` handed where C# applies a user-defined conversion was
  written with that conversion and no import of the type that declares it: the reader of a module's
  names left the node out, and what it converts to went with it. The conversion is asked of the node
  now and read as a call ([#833](https://github.com/eQuantic/equantic-ui/issues/833)). An
  interpolation hole's alignment was written as its source text, so `{name,Widths.Name}` named a
  member the twin does not have and the text was never padded, in every app. It is the model's
  constant now, for an interpolated string and for one handed to a `StringBuilder`
  ([#834](https://github.com/eQuantic/equantic-ui/issues/834)). And a list of projects that was handed
  and holds no project was read as no list, where #827 stopped the build on every other list that does
  not hold ([#835](https://github.com/eQuantic/equantic-ui/issues/835)). Filed beside them: what the
  SDK hands eqc does not survive a `$` in a name or a `|` in a path
  ([#836](https://github.com/eQuantic/equantic-ui/issues/836)), and three more shapes of a type named
  where nothing is written joined [#830](https://github.com/eQuantic/equantic-ui/issues/830). Proposed
  and archived through OpenSpec (`openspec/specs/referenced-projects`, `openspec/specs/transpiler-bcl`).
- **2026-10-12 · The SDK hands eqc a file, and no value of the project goes through a shell**: every
  argument was written into the command the SDK ran eqc with, and a shell read that command first.
  Measured on macOS, an assembly name `Cash$Flow` reached eqc as `Cash`, so a library's
  `InternalsVisibleTo` for the real name opened nothing (EQ2006), and a backtick ran as a command. And
  the list of referenced projects was one line a project, `assembly|project file`, cut at the first
  bar, which a path on macOS and Linux may hold (the C# compiler itself does not build under such a
  folder, CS0006, so this half keeps eqc whole and turns no build green). The SDK writes eqc's
  arguments to `obj/…/equantic.eqc.rsp`, one a line, each kept whole as an item's metadata, and the
  command names the compiler and that file by its name, in the folder eqc runs in, which MSBuild sets.
  The bundler hands bun the project's folder rather than eqc's, since bun names a shared chunk by its
  modules' paths from the folder it runs in, so no chunk is renamed. And it hands bun each path as an
  argument of its own: a command line of quoted paths lost every double quote a folder's name held.
  eqc reads `@<file>`, through `AppBuildOptions.ReadArguments` and `FromArguments`, which hold what
  its CLI read inline, and the list is two lines a project. `CompileEQuanticUI` is three targets, so a
  test runs the one that writes the file, as it ships, in a real MSBuild under a folder whose name
  holds what a shell reads ([#836](https://github.com/eQuantic/equantic-ui/issues/836)). Proposed and
  archived through OpenSpec (`openspec/specs/referenced-projects`).
- **2026-10-12 · A TimeSpan writes the format it is given**: a `TimeSpan` written with a format wrote
  its constant text whatever the format asked for, so `ToString(@"hh\:mm")` of an hour and two minutes
  was `01:02:00` where .NET writes `01:02`, and a format .NET refuses wrote a value
  ([#837](https://github.com/eQuantic/equantic-ui/issues/837)). The formatter handed a TimeSpan to the
  twin's own `toString`, which takes no format, and eqc lowered `ToString(format)` to it directly. The
  runtime writes .NET 10's standard formats now, the general ones with the culture's decimal separator,
  and its custom formats token by token, with its refusals in its words; eqc hands a TimeSpan's
  `ToString` to the formatter as it hands a date's, so its provider is the culture it names where it
  was a name no browser defines, and a null `TimeSpan?` writes nothing where it was read through null.
  The review found a provider named before its format (`ToString(provider: null, format: "g")`) read
  as the format, for a number and a date as well: `ToStringStrategy` now asks the parameter each
  argument binds to. 45 of the first 50 conformance cases, run in five cultures, fail at d5097bc2, and
  the 7 the review added fail before that fix; one entry leaves the null-argument baseline. The served
  runtime grows about 900 gzipped bytes. Proposed and archived through OpenSpec
  (`openspec/specs/runtime-dates`).
- **2026-10-12 · An iOS app launches under the scene life cycle**: built with the iOS 27 SDK, an app
  without it does not launch (TN3187), and on Xcode 27 every app already is: the native link takes
  the installed Xcode's SDK whichever .NET pack resolves, so the Wallet sample built with the default
  26.5 pack carried `sdk 27.0` ([#796](https://github.com/eQuantic/equantic-ui/issues/796)). The window
  now belongs to a `UIWindowSceneDelegate`, the app delegate answers which delegate a scene gets in C#,
  and the SDK's `PhotonApp.plist` declares the scene manifest. The screen lives for the process, so a
  scene the system connects again shows the same page, and its clock pauses in the background. CI's
  `samples` job launches the Wallet on a fresh simulator and reads its self-test line from the unified
  log (`scripts/check-ios-launch.sh`); its image has no Xcode 27 yet, so the iOS 27 half was measured
  on a developer machine: on a fresh iOS 27.0 simulator, main's Wallet stopped at launch with UIKit's
  "UIScene life cycle is required for apps built with this SDK", and this change's drew its frames.
  Proposed and archived through OpenSpec (`openspec/specs/native-app-lifecycle`).
- **2026-10-12 · A date is read in the culture the call names**: `Parse` and `TryParse` of the five
  time types read the invariant shapes whatever culture the page was in, so `01/02/2024` was the 2nd
  of January on a pt-BR page where .NET reads the 1st of February, and a value written with
  `ToString()` did not read back ([#806](https://github.com/eQuantic/equantic-ui/issues/806)); a
  provider crossed as the name `CultureInfo`, which no browser defines, and so did `ParseExact`,
  `TryParseExact` and `GetDateTimeFormats` ([#717](https://github.com/eQuantic/equantic-ui/issues/717)).
  The runtime reads the numeric forms a culture writes, as .NET 10's `DateTimeParse` reads them, in the
  page's culture or the invariant one, with .NET's refusals in its words; eqc reads every overload by
  the parameter each argument binds to, any other culture is EQ2108, and the exact readers are left to
  the fence. Measuring them found `Convert.ToDateTime` answering the text of its argument for every
  overload ([#844](https://github.com/eQuantic/equantic-ui/issues/844)), which now reads a text as
  `Parse` does. 242 of the 280 conformance cases, run in ten cultures, fail at c25b177e, and 49 still
  failed before a review of the whole diff found a clock written with points, the ISO form, the order
  of the parts and `Convert`'s words read narrower than .NET; 60 entries leave the null-argument
  baseline. What .NET reads beyond the numeric forms stays #807's. Proposed and archived through
  OpenSpec (`openspec/specs/runtime-dates`, `openspec/specs/transpiler-bcl`).
- **2026-10-12 · The Apple shells call back through entry points a device build prepares**: the
  shared Apple shell turned delegates into native function pointers, which a JIT wraps on demand and
  an iPhone's ahead-of-time build never does, so the camera, location, biometrics, motion and network
  status would have failed at their first callback on a device
  ([#795](https://github.com/eQuantic/equantic-ui/issues/795)). A block now calls a static
  `[UnmanagedCallersOnly]` entry point and carries its context as a `GCHandle` after its descriptor
  (`ObjCBlock.Context<T>`), and the methods registered with the Objective-C runtime are static entry
  points that find their object in a handle the delegate carries in an ivar (`ObjCDelegateClass`), so a
  second camera session no longer takes the first one's frames. A reply that answers once lets only its context go and keeps
  its block, which the framework releases after the call returns: the biometric reply freed its block
  from inside that call. `AppleCallbackTests` fails when the shared Apple shell or the
  iOS shell calls `Marshal.GetFunctionPointerForDelegate`, and the block tests run against the real
  runtime on the Mac. The run on a physical iPhone belongs to the device pass
  ([#792](https://github.com/eQuantic/equantic-ui/issues/792)). Proposed and archived through OpenSpec
  (`openspec/specs/native-callbacks`).
- **2026-10-12 · Every program the SDKs start goes through RunProgram, with no shell**: the two SDKs
  started every program with MSBuild's `Exec`, which writes the command into a script for `/bin/sh` or
  `cmd.exe`, and each read it first: with the NuGet package folder under a folder named `nuget $b`, a
  build stopped at `chmod +x` on bun's own path, before eqc ran. `eQuantic.UI.Sdk.Tasks`, a
  netstandard2.0 assembly both SDK packages ship under `tools/netstandard2.0/`, holds `RunProgram`, a
  ToolTask that hands a program a list of arguments whose values are item metadata, and `LinkDirectory`,
  which makes the `node_modules` link through the system's own call where `mklink /D` was a command of
  `cmd.exe`. The 26 `Exec` tasks of the two SDKs are gone, and a guard fails on one under `src/`. eqc runs
  in the project's folder again, its response file named by its full path. A program that fails in
  silence is EQ4004, naming its arguments, and the notary's password is not echoed, which ToolTask did
  whatever `EchoOff` said. Measured on the way: MSBuild's own command line drops the double quotes of a
  project's path, and ToolTask turns every backslash of a command line into a slash on macOS and Linux
  ([#841](https://github.com/eQuantic/equantic-ui/issues/841)). Proposed and archived through OpenSpec
  (`openspec/specs/build-programs`).
- **2026-10-12 · The renderer lets go of a texture nobody draws**: the shared renderer kept every
  raster it ever uploaded for its own life, and on Vulkan each one held descriptor sets out of a pool
  of 1,024, so an Android app that drew a thousand different texts died at the 1,025th with
  "descriptor set allocation failed": measured on the emulator with a text changing every 16 ms, about
  17 seconds in, with no camera in the app
  ([#858](https://github.com/eQuantic/equantic-ui/issues/858)). A raster that went undrawn for more
  than thirty frames now gives its texture back, a few a frame and never fewer than the frame before
  uploaded, on every backend: on Metal `MetalTexture.Dispose` was an empty body, and the real
  device's allocated size is what the test reads. A Vulkan pool that is full hands over to a new
  one. On the emulator the same text then ran past 6,400 different contents with fewer than a
  hundred sets allocated, and a screen of 1,296 different texts took its 1,025th set from a second
  pool. Found while proving the camera preview of
  [#775](https://github.com/eQuantic/equantic-ui/issues/775). Proposed and archived through OpenSpec
  (`openspec/specs/renderer-textures`).
- **2026-10-12 · The embedded bun is 1.4.3, and the code engine's cell widths follow its Unicode 17**:
  the six platform runtime packages move from bun 1.3.14 to 1.4.3, each the build it replaces, taken
  from the release, checked against its `SHASUMS256.txt` and repacked as the packages hold them.
  `Bun.stringWidth`, the oracle `CellWidthOracleTests` holds the code engine's width table to, went
  from Unicode 15.1 to 17 with it, and 616 characters changed their answer. The table and its twin
  follow where a font agrees: the Yijing and Tai Xuan Jing symbols and the newest emoji take two
  cells, and a directional embedding, override or isolate takes none. A Hangul vowel or final that
  begins an element keeps its cell, though the oracle now counts none: a browser draws every one of
  them with an advance, and the test names the parting
  ([#860](https://github.com/eQuantic/equantic-ui/issues/860)). The pin's regeneration
  (`EQ_UPDATE_BUN_MANIFEST=1`) wrote `$1` before each digest, and one that starts with a digit lost
  its line's key: four lines of six, on the pin's first update
  ([#854](https://github.com/eQuantic/equantic-ui/issues/854)).
  Proposed and archived through OpenSpec (`openspec/specs/code-cells`).
- **2026-10-13 · A camera preview shows on Android**: the Android shell registered no `ICamera`, so
  a `CameraPreview` drew its unavailable state there while `UseCamera` still wrote the permission
  ([#775](https://github.com/eQuantic/equantic-ui/issues/775)). It now realizes the contract through
  Camera2 over Mono.Android, with no CameraX connector: the permission is asked inside
  `StartPreviewAsync` and reads `Denied` only once Android will not prompt again, frames arrive as
  YUV and the engine's `Yuv420.ToRgba` turns them into upright RGBA, written into the one of two
  arrays the renderer was not handed (`FramePair`) so a frame is drawn whole, `Capture()` answers a
  JPEG, and the camera is given up and taken back as the app leaves the screen and returns. Proved
  on the emulator (API 36) against the camera service's own list of clients, and turned both ways
  beside the system's camera app. Found on the way: a preview with a session and no frame yet did
  not ask for the next frame, on every shell. The wiki's Capabilities page says which shell answers
  which contract, and `WikiShellRealizationsTests` compares it with the registrations. Proposed and
  archived through OpenSpec (`openspec/specs/device-camera`).
- **2026-10-12 · A text changes case as .NET changes it**: `ToUpper` and `ToLower` and their
  invariant pair were the engine's full mappings, which lengthen `ß` to `SS` and read a final sigma in
  its context, where .NET changes a code unit to exactly one other
  ([#848](https://github.com/eQuantic/equantic-ui/issues/848)), and eqc dropped the culture a call
  named, so a tr-TR page upper-cased `i` to `I` and a char's null culture was never refused
  ([#725](https://github.com/eQuantic/equantic-ui/issues/725)). The runtime cases a text by .NET 10's
  simple mappings, the two i's by the culture's language and the code points a later Unicode cases and
  .NET 10 does not over a Linux or Windows server's ICU left alone (.NET on macOS 26 cases them by
  Apple's ICU, so the conformance cases that read them are skipped on such a Mac); eqc reads the culture as it reads a date's, any other being EQ2108, and
  `new DateOnly(…, calendar)` fails the build as `DateTime`'s does. The ordinal comparison that ignores
  case reads the same table. 72 of the 96 conformance cases (12, each run in eight cultures, four of
  them over every code unit of the BMP) fail at 9b43eb2b; 3 entries leave the null-argument baseline,
  which were the whole of #725. Proposed and archived through OpenSpec (`openspec/specs/transpiler-bcl`,
  `openspec/specs/runtime-dates`).
- **2026-10-12 · The commit-message guard refuses a signature line and a link to a session**: a
  pull request opened from a Claude Code project carries, in its body, a comment naming the
  attribution, a link to the conversation it was requested in and a signature line that links to the
  tool, and a squash merge takes the body. Six squash commits on main carry all three, two of them
  with the link to a session and the signature's link text wrapped in two, and the `commit-messages`
  job passed each one, since none of the three was on its list
  ([#851](https://github.com/eQuantic/equantic-ui/issues/851)). The guard names them, reads its named
  phrases across a line break, and holds a fixture that isolates each new entry; over main's 1,422
  commit messages it refuses those six and the five it refused before, and nothing else. The squash
  now takes the pull request's commits' messages, which the job reads before the merge, and never its
  body. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-10-12 · A TimeSpan is read as .NET reads it**: `TimeSpan.Parse` and `TryParse` read one
  shape, `[-][d.]hh:mm:ss[.f]`, and checked no part against its bound, so `10` and `1:2` were refused,
  `24:00:00` was a day where .NET reads twenty-four, and `00:60:00` an hour where .NET answers none
  ([#857](https://github.com/eQuantic/equantic-ui/issues/857), split from
  [#807](https://github.com/eQuantic/equantic-ui/issues/807)). The runtime reads a text as .NET 10's
  `TimeSpanParse` does with no format: by how many numbers it has and the runs between them, against
  the invariant pattern and the culture's own, each part against its bound, a long fraction rounded
  as .NET rounds it and the whole a long's arithmetic, with .NET's FormatException and
  OverflowException in its words. Over 9,305 texts in three cultures whose decimal separators differ,
  its 27,915 answers are .NET's; all 36 conformance cases fail at 9b43eb2b. Proposed and archived
  through OpenSpec (`openspec/specs/runtime-dates`).
- **2026-10-13 · A walk over a collection ends when the collection changes**: a `foreach` over the
  runtime's `Queue`, `Stack`, `LinkedList` or `SortedSet` went on after the collection changed under
  it. A queue and a stack walked a copy, and a linked list and a sorted set walked themselves, so
  `foreach (var x in s) s.Add(x + 10);` never ended in the browser
  ([#765](https://github.com/eQuantic/equantic-ui/issues/765)); a sorted set's `Reverse()` was a
  TypeError. Each now keeps a version, bumped where .NET 10 bumps its own, a sorted set's `Add` of an
  element it holds and its set operations along .NET's path included, and refuses a change at the next
  step with .NET's `InvalidOperationException`, in CoreLib's words for a queue and System.Collections'
  for the other three. 25 of the 36 conformance cases fail at 9b43eb2b; the 11 that pass are the walks
  with no change in them. Measuring them found a `List<T>` that keeps walking
  ([#863](https://github.com/eQuantic/equantic-ui/issues/863)), the sorted dictionary's and sorted
  list's views walked as a copy ([#864](https://github.com/eQuantic/equantic-ui/issues/864)), and
  members of the four that compile and are TypeErrors in the browser, `GetViewBetween`
  ([#865](https://github.com/eQuantic/equantic-ui/issues/865)), `TryDequeue` and `TryPop` among them
  ([#866](https://github.com/eQuantic/equantic-ui/issues/866)). The served
  runtime grows 208 gzipped bytes. Proposed and archived through OpenSpec
  (`openspec/specs/runtime-collections`).
- **2026-10-13 · The README shows the samples, and asks for a new picture when a screen changes**:
  the root README, which is also every package's readme on nuget.org, showed no picture of anything
  it describes. It now shows the three samples as they build: the dashboard in a browser, on its
  first page and three more, the component gallery drawn by Photon in dark and in light, and
  the Wallet on an iPhone and on Android, each a Markdown image named by its path in the
  repository, which GitHub draws on every branch. The first version named each picture by its
  address on `main`, and on the pull request's own branch all ten were broken. nuget.org draws
  nothing from a path, so a package's readme is written when it packs (`WritePackageReadme`): the
  README with each picture at its address under the release's tag, by a task MSBuild compiles,
  since MSBuild's own tasks packed the README's `\e` as `/e` on a Mac. Every picture is still: the
  page opened with a GIF of the dashboard's pages that looped for good, and nuget.org gives an
  animated image no control to stop it (WCAG 2.2.2), so a test refuses a picture that moves.
  `scripts/check-package-readme.cs` reads the readme inside every package CI packs.
  They are captures `scripts/capture-readme.sh` takes with nothing clicked, since each sample opens a
  screen by configuration: a headless Chrome, `--Photon:ScreenshotPath`, a simulator of its own and
  the running emulator. `assets/readme/captures.json` names the files each picture's screen is
  written in, and `ReadmeCapturesTests` fails when one changes, naming the picture and its target,
  until the picture is taken again and the files are recorded (`EQ_UPDATE_README_CAPTURES=1`). A
  capture that drew nothing is refused: two of the first six iOS captures were a black screen, taken
  before the app's first frame, a fixed wait gave a third, which the check stopped, and a simulator
  just booted refused a launch, so the script asks until the app starts and photographs until the
  screen holds a picture. A picture is a Markdown image, since nuget.org shows a readme's HTML as
  text: the README's own badges and title are on the package's page as tags
  ([#882](https://github.com/eQuantic/equantic-ui/issues/882)). Found on the way: in the light theme the Android shell leaves the status bar's icons white
  on a light screen ([#881](https://github.com/eQuantic/equantic-ui/issues/881))
  ([#880](https://github.com/eQuantic/equantic-ui/issues/880)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **0.2.0-preview.62 released** from `7bdb0a81`: a phone that opens its keyboard (#812), an Android
  app that keeps its screen, turns and answers back (#811) and shows a camera preview (#869), an iOS
  app that launches under the scene life cycle (#842) and calls back through entry points a device
  build prepares (#846), a renderer that lets go of a texture nobody draws (#861), a type of a
  referenced project that reaches the browser (#827, #838), a build that starts no program through
  a shell (#843, #855), the embedded bun at 1.4.3 (#862), and the browser's answers made .NET's for
  LINQ's overloads (#763), a queue, a stack and a sorted set (#767, #867), a string split and
  searched (#769), a value converted and a date parsed (#808, #850), a time span written and read
  (#840, #859) and a text's case (#856), with a release that finishes what nuget.org refused (#773),
  the commit-message guard (#853), Track D on the roadmap (#810) and the release's own issue (#875).
- **2026-10-13 · Every member of a queue, a stack, a linked list and a sorted set answers or fails the
  build**: eqc lowered any member of `Queue<T>`, `Stack<T>`, `LinkedList<T>`, `LinkedListNode<T>` and
  `SortedSet<T>` to its camel-cased name whether or not the runtime's twin carried it, so `TryDequeue`,
  `TryPop`, `TryPeek`, `TryGetValue`, the capacity members and a linked list's node operations compiled
  and were TypeErrors in the browser, `LinkedList.Remove(node)` removed nothing, and
  `new LinkedListNode<T>(value)` built a linked list
  ([#866](https://github.com/eQuantic/equantic-ui/issues/866)). The twins now carry them, a capacity
  grown, sized and trimmed by .NET's own rules and a node that belongs to one list at a time, and
  `QueueStackStrategy`, moved onto the IR, claims each type by a members table and refuses any other
  member with EQ2004, `SortedSet.GetViewBetween`
  ([#865](https://github.com/eQuantic/equantic-ui/issues/865)) and `Comparer` included, so the BCL
  audit counts them as fenced where it counted them native. 73 of the 74 conformance cases fail before
  the change. The served runtime grows 971 gzipped bytes. Proposed and archived through OpenSpec
  (`openspec/specs/runtime-collections`, `openspec/specs/transpiler-bcl`).
- **2026-10-13 · A library's code reads the projects it references**: Cura's shared library read its
  theme project's font through a constant and nothing else, and on 0.2.0-preview.62 both of Cura's
  apps stopped with `EQ2006: 'Serif' does not bind`, while the C# compiled. eqc compiled each
  referenced project against the projects its assembly referenced, and a constant is copied into the
  code that reads it: the library's assemblies referenced `System.Runtime` and
  `eQuantic.UI.Primitives`, and not the theme. A type used only inside a method met the same, since
  the reference assembly the SDK hands keeps no body. The order is the restore graph's now: the SDK
  hands eqc the app's assets file (`--project-assets`), and projects handed with no graph stop the
  build (EQ0001). The test solution hands reference assemblies and an assets file as the SDK does,
  and the shared-library sample gained `SharedLibrary.Theme`, read through a constant alone: it
  fails EQ2006 on main's compiler, and shows `Newsreader` in the browser with the fix. Found on the
  way: a class named `Type` in a referenced project gets no module and no import
  ([#888](https://github.com/eQuantic/equantic-ui/issues/888))
  ([#887](https://github.com/eQuantic/equantic-ui/issues/887)). Proposed and archived through
  OpenSpec (`openspec/specs/referenced-projects`).
- **2026-10-13 · The wiki's guards read every language a page is written in**: the wiki gained
  Spanish, French and German beside English and Portuguese, and its guards knew two. An allowance to
  name a retired spelling was one entry per page file, so the new copies of `PackageArchitecture`,
  which tell the history of `eQuantic.UI.Core` their English page is allowed to tell, failed the
  `test` job of every pull request reading the wiki's master. An allowance now covers every copy of
  its page, and the Diagnostics and Capabilities guards read each language the page is written in,
  the Capabilities one failing on a language it has no word for. The working agreement says a page
  changes in every language it is written in, and a new page is written in all five
  ([#885](https://github.com/eQuantic/equantic-ui/issues/885)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-10-13 · A link opens the app on a phone**: `IDeepLinks` was realized on the desktop and
  `builder.Bundle.UrlScheme` reached only the Mac's bundle, so a link opened nothing on a phone
  ([#777](https://github.com/eQuantic/equantic-ui/issues/777)). The same declaration now writes the
  iOS URL type and the Android link filter, both phone shells feed a relay, and the relay is told
  what the app was started with (`StartedWith`), so `Launch` is null for an app opened from its icon
  whatever arrives later. On Android an app that declares a scheme is a single task, only a declared
  scheme is a link, and a tree is taken down with its activity (`PhotonHost.Unmount`), where it had
  gone on hearing every link beside the live one. Found on the way
  ([#872](https://github.com/eQuantic/equantic-ui/issues/872)): on iOS nothing an app declared reached
  its `Info.plist`, because the partial manifest was handed over after Apple's packaging had compiled
  the first one, and the Wallet shipped without its Face ID sentence. It is handed over where the
  final manifest is written, and `scripts/check-ios-launch.sh` compares the two and fails with main's
  targets. Proved on the Android emulator and the iOS 27 simulator.
  Proposed and archived through OpenSpec (`openspec/specs/deep-links`).
- **2026-10-13 · A class named as .NET names one of its types is a module the page imports**: a
  library's `static class Type` reached the page as `Type.family()` with no import and no module of
  `Type`, the build said nothing, and the browser met a name nothing defined. The emitter keeps a list
  of names it takes for .NET's (`Type`, `Uri`, `Console`, `Convert`, `Math`, `Regex` among them) and
  dropped the import of any name on it before it asked whether the build writes a module of that
  name, and the rule that takes a name ending in `Exception` for .NET's did the same to a library's
  own exception class. Both now ask the module's own symbols, since the name alone made a file that
  calls `System.Math` import an app's own `Math`, which review of the first form found. Six names of
  the list, the app's own class named `Type`, a library's exception class and a solution's `Math`
  beside a file that calls `System.Math` each fail on main's emitter, and a page that calls
  `System.Math` with no class of that name still imports nothing. Found while testing #887, whose
  test library's class was first called `Type`. Left for its own change: a file that names both a
  solution's `Math` and `System.Math` has one binding for the two
  ([#890](https://github.com/eQuantic/equantic-ui/issues/890))
  ([#888](https://github.com/eQuantic/equantic-ui/issues/888)). Proposed and archived through
  OpenSpec (`openspec/specs/module-imports`).
- **2026-10-13 · A ledger entry is a file, so two pull requests never write the same line**: every
  pull request added its entry at one point, the chronology's end, so any two open ones conflicted
  there and each merge into main left the others with a conflict to resolve by hand. The pull
  request of #885 met it twice in one afternoon. A merge GitHub performs reads no attribute a tree
  commits, measured through its API between scratch branches: a file marked `merge=union` conflicted
  where git merges it, and a text file under `*.metal binary` merged where git refuses it. And the
  conflict is the shared point alone: with `git merge-file`, a branch whose entry is the
  chronology's last conflicts with an entry main gained, and with its entry one place up it merges.
  An event is now a file of its own under `docs/ledger/`, which a release folds into the chronology
  in order of date (`./scripts/fold-ledger.sh`). On GitHub two branches that each add a file there
  merge, and two that each write at the chronology's end conflict. `LedgerTests` fails on a file
  that is not one dated event citing its evidence, and on a chronology no fold wrote, saying where
  an event goes. Of the 175 dated entries on record the guard accepts 171, every one since issues
  were cited
  ([#892](https://github.com/eQuantic/equantic-ui/issues/892)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-10-13 · The entry of #888 waits as a file, and main's chronology is what the last fold
  left**: #891 and #893 merged 39 seconds apart, #891 first, and the branch of #893 had not taken
  main in after it. Main held the entry of #888 in the chronology while `docs/ledger/folded.json`
  recorded the chronology without it, and `LedgerTests` failed on main: 189 entries where the last
  fold left 188. The entry left the chronology for a file under `docs/ledger/`, which put the
  chronology back to the record byte for byte, as the rule asks of an event
  ([#894](https://github.com/eQuantic/equantic-ui/issues/894)).
- **2026-10-14 · 0.2.0-preview.63 released** from `85b0ab52`: a link that opens the app on a phone,
  with what an iPhone app declares reaching its Info.plist (#879), a library's code that reads the
  projects it references, a constant included (#889), a class named as .NET names one of its types
  imported as the module it is (#891), every member of a queue, a stack, a linked list and a sorted
  set answered as .NET's or refused by the build (#876), the README that shows the samples (#883),
  the wiki's guards in five languages (#886), and the ledger written as files and folded at a
  release for the first time (#893, #895), with the release's own issue (#896). All 50 packages
  restored cold from nuget.org six minutes after the publish, and the package's page there draws
  the README's ten pictures
  *([v0.2.0-preview.63](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.63))*.
- **2026-10-14 · A conformance case fails where the build refuses its code**: the conformance
  harness ran what the converter wrote for a case without reading what the build refuses, so a
  construct a build stops at ran its fallback as if it had compiled. #761 took a query's `let` for an
  answer of 3 where .NET answers 6, and the build refuses the query (EQ2008), so nothing of it ever
  reaches a browser. Every entry of the harness now reads the build's refusals where the build reads
  them: the converter's errors over the text the case would run, a warning refusing nothing, and the
  build's own verdict on the prelude's declarations, asked of `ComponentCompiler` with the scan eqc
  hands it, which brings every check a build runs beside the converter (EQ1007 and EQ2010 among them)
  with nothing encoded twice. A refused
  case fails before either side runs, naming each refusal by its id and text, and a case written for
  a fence declares it (`AssertStatementsRefusedByTheBuild`) and runs nothing. The module harness reads
  every module before it keeps the ones that wrote text, where a module refused before its emitter
  ran was dropped with its refusal. The whole suite with the rule refused four cases that had been
  passing: a dictionary keyed by `^1`, the gap of #394, now pinned as its EQ1004, and three refusals a
  build should not make, each pinned until it is fixed: `Task.FromException` (EQ2004,
  [#910](https://github.com/eQuantic/equantic-ui/issues/910)), `Equals(object)` on a builder (EQ2004,
  [#909](https://github.com/eQuantic/equantic-ui/issues/909)) and a number parsed with
  `(IFormatProvider?)null` (EQ2108, [#908](https://github.com/eQuantic/equantic-ui/issues/908)). The
  three queries of #761, a `let`, a second `from` and an `into`, are cases that expect EQ2008 now,
  pinned from the runner's side
  ([#907](https://github.com/eQuantic/equantic-ui/issues/907),
  [#761](https://github.com/eQuantic/equantic-ui/issues/761)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-10-14 · A page's boundary reads only what crosses**: the client boundary (EQ2102–EQ2107,
  EQ2112) was a validator that walked every invocation of a stateful page's file, so a Server Action
  or a `[ServerOnly]` member that read a file was refused while a stateless page was never read, and a
  construction, a read or a method group built and threw in the browser. It is asked now where the
  conversion writes a symbol, matched by namespace, once a site; a `[ServerOnly]` method reaches no
  twin whatever type declares it ([#816](https://github.com/eQuantic/equantic-ui/issues/816)). A type
  the build writes no module for, the app's own top-level `[ServerOnly]` class or an attribute among
  them, is refused with EQ2010 where client code names it, as a nested one was; measured on main, a
  page that called `Vault.Key()` built and threw `Vault is not defined`
  ([#823](https://github.com/eQuantic/equantic-ui/issues/823)). A call through a contract a
  `[ServerOnly]` method fulfils, the interface member it implements or the method it overrides, is
  refused with EQ2010 too wherever its receiver can be the type that keeps the method, read over the
  whole build; measured on the branch, `((IShape)new Circle()).Area()` built and threw a TypeError
  ([#816](https://github.com/eQuantic/equantic-ui/issues/816)). Review then found more ways client
  code reached a member or a type no twin holds, each now refused with EQ2010 where it is written: a
  bare method group, a `[ServerOnly]` operator or conversion applied (`Amount a = 7` wrote
  `Amount.fromInt(7)`), an extension block's `[ServerOnly]` member, which was also emitted, an instance
  member of a kept-out type read off a value, a `[ServerOnly]` `Deconstruct`, `GetEnumerator` or
  `Dispose` reached implicitly through deconstruction, `foreach`, `[.. xs]` or `using`, the `MoveNext`,
  `Current` or `Dispose` of the enumerator a spread reads, and a `[ServerOnly]` `GetEnumerator` a LINQ
  operator reaches; a closed generic contract (`Bag : IEnumerable<int>`) now scopes its refusal to
  matching type arguments, a variant one (`ISource<object>`) to what its variance admits, a string
  literal no longer counts as a type reference, and a method the app names `@nameof` is no longer
  skipped as the `nameof` operator ([#944](https://github.com/eQuantic/equantic-ui/pull/944)). Proposed and archived through OpenSpec
  (`openspec/specs/client-boundary`).
- **2026-10-14 · A phone opens a link**: `IUrlLauncher` (`OpenUrlAsync`, `CanOpen`) is a contract of
  its own, registered by every Photon shell, and `IWorkspace` keeps the doors for a file. On the
  Android emulator `tel`, `sms`, `mailto`, `geo` and `https` open the dialer, Messages, Gmail, Google
  Maps and Chrome; on the iOS simulator `https`, `sms` and a map open Safari, Messages and Maps. The
  build writes what a phone asks about from `builder.Workspace.Opens…`: `LSApplicationQueriesSchemes`
  on iOS and a `queries` overlay on Android, without which every `CanOpen` on the emulator answered
  false, `https` included. A scheme built at run time is `EQ3007` on a phone
  ([#778](https://github.com/eQuantic/equantic-ui/issues/778)). Proposed and archived through
  OpenSpec (`openspec/specs/opening-links`).
- **2026-10-14 · A .NET read nothing in the browser carries fails the build**: a property or a field
  of a .NET type that no strategy translated went out as its camel-cased name with no diagnostic, so
  `CultureInfo.CurrentCulture.Name` threw a ReferenceError and `Environment.NewLine`,
  `typeof(T).Name` or a list's `Capacity` read undefined, while a call of the same kind of member was
  already EQ2004. A read now fails the build with EQ2004 naming the member, once per chain and through
  `?.` too, unless the browser carries it by its name: a string's or an array's length, an
  exception's twin, a dictionary's pair, an interface's member. Every read of the kind the suites
  make was logged first, which found a char's casing converting its culture as a value. The BCL
  audit's 16 reads that were `native` and named nothing are fenced, and a decimal's `Scale`, which
  the runtime's `Decimal` keeps, is held against .NET instead; a property pattern is still not asked
  (#920) ([#847](https://github.com/eQuantic/equantic-ui/issues/847)). Proposed and archived
  through OpenSpec (`openspec/specs/transpiler-bcl`).
- **2026-10-14 · A sorted collection answers through live views, and a sorted set gives a view of a range**:
  a `SortedDictionary`'s and a `SortedList`'s `Keys` and `Values` were arrays copied when read, their
  walks refused a change in CoreLib's words and went on where .NET's red-black tree counts a change, a
  change asked of a view changed a copy, `TryAdd` on a sorted dictionary was a ReferenceError, and
  `SortedSet.GetViewBetween` failed the build with EQ2004. The three dictionaries now share one live view
  that refuses a change in each collection's words, and a view of a sorted set shares its set's elements
  and takes .NET's paths through the set operations, the count its `ExceptWith` reads included. The
  review of the diff found that a lookup went to the dictionary under its name alone, an extension of the
  app's own included, and that a `Remove(key, out _)` which found nothing counted as a change. Copilot
  found that two sorted sets of one enum had two comparers, and that an extension of the app's own
  declared in System.Collections.Generic still went to the dictionary. Each is fixed; 113 conformance
  cases executed on both sides
  ([#864](https://github.com/eQuantic/equantic-ui/issues/864),
  [#865](https://github.com/eQuantic/equantic-ui/issues/865)). Proposed and archived through OpenSpec
  (`openspec/specs/runtime-dictionaries`, `runtime-collections`, `transpiler-bcl`).
- **2026-10-14 · A sorted dictionary's keys find a key**: `SortedDictionary<TKey, TValue>.KeyCollection`
  declares its own `Contains`, and only a `Dictionary`'s keys' was mapped, so `d.Keys.Contains(k)` on a
  sorted dictionary failed the build with EQ2004 although the runtime's live view answers it. #919 added
  the case and #914 made a refused build fail its case; each pull request's CI ran without the other, so
  `main` failed that case once both merged. The call now lowers to the view's `contains`; two cases
  executed on both sides, both refused by the build before
  ([#928](https://github.com/eQuantic/equantic-ui/issues/928)). Proposed and archived through OpenSpec
  (`openspec/specs/runtime-dictionaries`).
- **2026-10-14 · A ToString method group and a composite key answer as .NET does**: a LINQ operator that
  holds its keys or its elements held them in a JavaScript `Map` or `Set`, which find a key by
  reference, and `Distinct` found a record or a struct by the text `JSON.stringify` writes of it. A join
  by an anonymous object or a tuple key matched nothing, `Union`, `Intersect`, `Except` and the `By`
  forms kept every anonymous object and tuple, a record, a decimal and a date were compared by
  reference, a class that overrides `Equals` was never asked it, two records holding different arrays of
  the same items were one by their JSON, and `GroupBy` made each NaN a group of its own
  ([#922](https://github.com/eQuantic/equantic-ui/issues/922)). Every operator now reads the decision
  `ElementEquality` makes for a dictionary, a set, `Contains` and `IndexOf`: a join and the set
  operators hold their keys in the runtime's dictionary and set by the key type's equality, `Distinct`
  too, and `GroupBy`, `ToLookup` and a lookup's indexer compare a key by the comparison it writes, with
  `===` kept where that answers the same. A null key matches nothing in a join, as .NET's join lookup
  skips it, where a `Map` paired two null keys, a string's on main already. The `ToString` method group
  of an array, a list, a dictionary, a set, a delegate and an enum wrote JavaScript's text where the
  call writes the type's or the member's name
  ([#913](https://github.com/eQuantic/equantic-ui/issues/913)), and now writes what the call writes,
  through `$eq.text.group`. Both were found by the second round of review on #906, which merged before
  they did. 19 of the 21 conformance cases fail at dfce1158, the two that pass being a null array's
  group and a dictionary keyed by a tuple that already answered as .NET, and the first version of this
  fix, which held by value only what `LinqKeys.ComparesByValue` names, fails 7 of them. Proposed and
  archived through OpenSpec (`openspec/specs/transpiler-sequences`,
  `openspec/specs/transpiler-expressions`).
- **2026-10-14 · A tuple and an anonymous object answer Equals and ToString as .NET does**: a value the
  browser holds without a class of its own answered its object members as JavaScript does. An
  anonymous object's `Equals` threw `equals is not a function`, as a call and as a method group
  ([#743](https://github.com/eQuantic/equantic-ui/issues/743)), and its text was `[object Object]`; a
  value tuple's text was `Array.prototype.toString`'s `1,2` where .NET writes `(1, 2)`, through
  `ToString`, a hole, a concatenation, `Join`, `Format`, a builder, `Convert`, `Zip`'s pairs and a
  record's member ([#762](https://github.com/eQuantic/equantic-ui/issues/762)), and its `Equals` method
  group and a `Nullable` tuple's `Equals` threw. eqc now writes both texts from the static type, each
  element and member as its type writes it in the culture in force, through `StringConversion`, which
  `ValueFlow` already called for a value on its way into text; a hole with a format or an alignment and
  `string.Format` hand the formatter that text, as neither type is `IFormattable`. An anonymous
  object's `Equals` is the comparison generated from its members' types, which takes only another
  anonymous object of the same members in the same order, and `StructuralEqualsStrategy` crossed to the
  IR. 63 of the 69 conformance cases fail at 85b0ab52, in the invariant culture, pt-BR and sv-SE; the six
  that pass are the `==`, `GetHashCode` and tuple `Equals` rows that already answered as .NET, and a fix
  sending an anonymous object's `Equals` to `$eq.equals` fails three of the others. A tuple boxed into a
  concatenation is read where it stands, without the copy a boxing takes, which taken around its text
  spread the string into its characters, `(,1,,, ,2,)`, while this was measured. A value held as
  `object` still prints as the browser holds it. A `Color` and a `Curve`, held as data too, write their
  record text in an aligned hole, a hole with a format and `string.Format`, where they wrote
  `[object Object]`, and `Distinct` over anonymous objects keeps the first of each, where a `Set` kept
  every one. The first review of the pull request found five more, each measured and fixed: a tuple or
  an anonymous object of other element or member types (a byte and an int) equalled in the browser,
  which holds both alike, and `Equals(object)` now reads the other value's type before C# boxed it; an
  anonymous object's `Equals` and `ToString` through null, and the delegates of their method groups,
  answered where .NET throws, and now refuse the receiver as a string's instance methods already did; and
  an array, a list, a dictionary, a set and a delegate printed `1,2` or a function's source where .NET
  writes the type's name, `System.Int32[]`, on their own and inside a tuple or an anonymous object. A
  value held only as `object`, or handed to an `Equals` method group's delegate, still compares by what
  the browser holds ([#768](https://github.com/eQuantic/equantic-ui/issues/768)). The served runtime
  grows about 170 gzipped bytes.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-records`).
- **2026-10-14 · A decimal computes in the browser what it computes on the server**: the runtime's
  `Decimal` added, subtracted and multiplied on an unbounded mantissa and divided to 28 places
  whatever the dividend, so `decimal.MaxValue + decimal.MaxValue`, and a `Sum` or an `Average` of
  them, printed a number no decimal holds, a product kept every place past 28, and `4.00m / 2m`
  printed `2`. Each operation now follows .NET 10's `DecCalc`: past 96 bits or 28 places a result
  rounds half to even to the places that fit, or throws .NET's `OverflowException`; a quotient keeps
  the places that fit, and its scale, a remainder's and a zero product's are .NET's. Half a million
  random operations on every width and scale `DecCalc` takes a path for answered 44% differently
  before; 1.5 million answer alike now, and 24 of the 32 new conformance cases fail without the
  change ([#764](https://github.com/eQuantic/equantic-ui/issues/764)). Proposed and archived through
  OpenSpec (`openspec/specs/runtime-decimal`).
- **2026-10-14 · The Element and the theme slots come before 1.0**: Edgar took the three decisions
  1.0 waited on. The Element is built before the release, the spreadsheet's engine leaves Primitives
  as the code editor's did, and per-component theme slots ship in it
  ([#169](https://github.com/eQuantic/equantic-ui/issues/169),
  [#185](https://github.com/eQuantic/equantic-ui/issues/185),
  [#186](https://github.com/eQuantic/equantic-ui/issues/186)). `docs/ELEMENT-TREE-PLAN.md` designs the
  first and the last together, since a slot resolved per component needs a theme found per position,
  on an inventory re-measured that day: four spellings of identity, six path-keyed stores of twelve
  dictionaries and a set, twelve `AsyncLocal` channels, and a frame that builds the whole tree on any
  `SetState`. Its six slices are two features under the 1.0 epic
  ([#937](https://github.com/eQuantic/equantic-ui/issues/937),
  [#938](https://github.com/eQuantic/equantic-ui/issues/938)). The measurement found two defects that
  became their own bugs: a stateful root gains a handler on every Photon frame (101 after 100,
  [#935](https://github.com/eQuantic/equantic-ui/issues/935)), and a theme's code palette never
  reaches the browser ([#936](https://github.com/eQuantic/equantic-ui/issues/936)). The audit records
  the spreadsheet's road and the slots' shape and order.
- **2026-10-14 · The roadmap says what the tree is**: `ROADMAP.md`'s current state still described
  the project before its hardening, an advanced alpha with a Tailwind integration the tree excised in
  August. It is rewritten from what the tree measured on 2026-10-14: a preview whose next milestone is
  the 1.0 epic, what exists, what does not yet and the issue that holds it, and no count that moves
  with a release. The pillars, the phases, the definition of production-ready (each line now says
  whether it is met) and the visual editor's source-map correction follow it, and the wiki's Roadmap
  page gained the 1.0 section in its five languages, its Spanish, French and German copies linking
  the English pages where no translation exists. Nine READMEs under `src/` that no package packs
  showed registration calls that do not exist (`AddLucideIcons()`, `AddEquanticUI()`), the dissolved
  `eQuantic.UI.Core`, a runtime size and a picture on a local disk; they are gone, and the Material
  one says how a seed color selects its theme
  ([#325](https://github.com/eQuantic/equantic-ui/issues/325)).
- **2026-10-14 · What 1.0 promises, and to which assembly**: every shipping assembly says its surface
  class in its own metadata, `contract`, `tool` or `experimental`. Of the 39, 25 are the contract, the
  compiler and the code writers are tools, and the 12 of the native track carry .NET's
  `[Experimental("EQX0001")]`, which the native SDK suppresses for the app that chose it and which
  stops any other project that uses one. The analyzer declares their API with the `[EQX0001]` prefix.
  The preview's rule now follows the version in `Directory.Build.props`: the day it loses its
  prerelease label, the build of a contract project refuses a `*REMOVED*` line, an `[Obsolete]` has
  to carry an `EQO` id, a URL and the major it leaves in, and a contract line of the developer surface
  cannot leave. Each guard was run with what it holds taken away, and failed
  ([#899](https://github.com/eQuantic/equantic-ui/issues/899),
  [#324](https://github.com/eQuantic/equantic-ui/issues/324),
  [#323](https://github.com/eQuantic/equantic-ui/issues/323)). Proposed and archived through OpenSpec
  (`openspec/specs/release-contract`).
- **2026-10-14 · What eqc writes names what C# declares**: a name spelled with C#'s `@` went out as it
  was spelled, so `public static class @Shelf` was `export class @Shelf` in a module named `@Shelf`, a
  record printed `@Point { X = 1 }`, a `new Store.@Failure()` imported nothing and a member typed
  `@Point` was annotated `@Point`; a field moved aside for a member a case apart only in its own type,
  so a derived class's `Amount` was hidden by the base's `amount` and answered the field; a lambda over
  a `long` or a `decimal` was annotated `number`, which the runtime's `tsc` refuses; and a public
  component nested in a class the generated file cannot reach, or in one eqc writes no module for, got a
  factory that did not compile. Every name eqc reads from syntax is now its value, guarded by a test
  that refuses `Identifier.Text` and, asked of the model, `ToString()` on a type's syntax; a field moves
  aside for a member any class derived from it in its project declares, and one in another project is
  refused with EQ1007; a lambda's parameter is annotated `bigint` and `Decimal`; and a factory is
  written only for a component that crosses. Sixteen verbatim-name cases and three inherited-member
  cases executed on both sides, three referenced-project tests, the generator's eleven unreachable
  owners beside the top-level components that keep theirs, and the shared library's `tsc` pin them, and
  each bug failed them before ([#704](https://github.com/eQuantic/equantic-ui/issues/704),
  [#740](https://github.com/eQuantic/equantic-ui/issues/740),
  [#758](https://github.com/eQuantic/equantic-ui/issues/758),
  [#703](https://github.com/eQuantic/equantic-ui/issues/703)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-names`, `transpiler-classes`, `transpiler-expressions`,
  `component-factories`).
- **2026-10-17 · A struct's operator over nullable values is lifted as C# lifts it**: two nullable record
  structs compared with `==` or `!=` were JavaScript's `===` and `!==`, so two equal values built apart
  were unequal in the browser, which the spreadsheet's engine met comparing two `SheetRange?` and
  sidestepped; a `Color?` was compared the same way; and a struct's own operator over a nullable value
  was handed the null, so `a == b`, `a == null`, `a < b`, `a + b`, `-a` and `m += x` threw reading a
  member of it, and a conversion between two nullable types built a value holding null. The bound
  operator decides now: a lifted equality whose operator no twin carries takes `$eq.equals`, which is
  C#'s lift itself, and every call of a struct's own operator and conversion is lifted where the bound
  tree lifts it, an equality answering an absent value without the operator, a relation false and any
  other operator null, a tuple's nullable element included. An operator declared over the nullable
  values themselves is still called as written. Sixty-seven cases, and nine through an app's module
  graph with the spreadsheet's range among them, executed on both sides, pin it; 28 of the first and 3
  of the second failed before ([#948](https://github.com/eQuantic/equantic-ui/issues/948)). Proposed
  and archived through OpenSpec (`openspec/specs/transpiler-expressions`).
- **2026-10-17 · A name the browser lacks fails the build, or answers as .NET does**: a method group
  of a .NET member went out as a name, so `Func<string, string> f = ts.ToString` was an unbound
  `ts.toString`, `items.Select(DateTime.Parse)` called the twin's parse with no text and handed
  `Select`'s index to its culture flag, `Select(Convert.ToDateTime)` named a `Convert` nothing defines
  and `Math.Round` as a delegate rounded a half up; the date, time and span strategies camel-cased
  every member of their types, so `ts.TryFormat(…)`, `ts.Multiply(…)`, `DateTime.Compare(…)` and 37
  other members named what no twin had, and `ts * 2` and `-ts` were NaN;
  `FormattableString.Invariant($"…")` and `string.Create(provider, $"…")` were refused as calls
  nothing translates; and a package's static, `Status.Label`, and a construction, `new Gauge("a")`,
  `new Random()` or `new Func<int>(…)`, named a class nothing defines. A method group of a member no
  twin carries is now the delegate its call is, bound where the group is written by a speculative
  model and translated as that call is, its receiver read once and a null one refused as .NET refuses
  it, and a group whose call has no translation fails the build with the call's own refusal; the date,
  time and span strategies claim only what their twins carry, and the twins gained the arithmetic
  members they lacked; an interpolation is written in the culture a call names; and a package's static
  or construction, and a construction of a .NET type no strategy builds, fail the build with EQ2004
  naming it. Thirty cases executed on both sides, 28 of them in the invariant culture, pt-BR and
  sv-SE, 37 refusal and build tests and the BCL audit's 10 moved verdicts pin them, and each case
  failed before ([#822](https://github.com/eQuantic/equantic-ui/issues/822),
  [#839](https://github.com/eQuantic/equantic-ui/issues/839)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`, `transpiler-bcl`, `runtime-dates`, `referenced-projects`).
  Copilot's first review of #958 found nine more in the same family, each pinned on both sides and
  fixed: a span scaled by a long, a nullable number or a char and in place, a date's named
  arguments in another order, a FormattableString's holes formatted before the later ones ran, an
  object hole in the invariant culture, a delegate's capture hidden by its own parameter, one with
  an out built from another, and a package's collection built target-typed.
- **2026-10-17 · Four names #958 left answer as .NET does or fail the build**: found by Copilot's
  second review of #958. A span scaled or divided by a value its own type converts to a double, a
  `Factor` with an implicit conversion, was JavaScript's `*`, NaN, because the dispatch asked the
  operand's type; the operator C# bound decides now, in a binary and in place. A method group inside a
  `?.` chain or a query was refused with EQ2004, its call bound at the rebuilt node no model knows: a
  regression for `values?.Select(Math.Abs)`, which main at d702ca101 built and ran and #958 refused,
  while the query form named a `Func` nothing defines on main as well; the call is bound where the
  group was written now. A package type's static `Count` and a package interface's static were written
  as names, `Status.count` and `IStatus.label`; both are refused with EQ2004 now. Each path's case
  failed over #958's tree and passes at the fix, and a fifth finding, an interface-typed hole in
  `FormattableString.Invariant`, did not reproduce and stays as a pin
  ([#961](https://github.com/eQuantic/equantic-ui/issues/961)). The review before the pull request
  opened found two more: a `DateTimeOffset` beside a `DateTime` ran JavaScript's own operators, on main
  too, and converts the date as C#'s implicit operator does now, and a package type named like a .NET
  one (`Vendor.Guid.Empty`, `Vendor.DateTime.Now`) was read through a name shortcut before the fence,
  refused now. Copilot's first review of #964 found two more: a package's static reached through
  an alias named like a type a strategy claims by its spelling (`Int32.MaxValue` under `using Int32 =
  Vendor.Status` was 2147483647), refused now by the dispatcher before any strategy is asked, and a
  null `DateTime?` made a `DateTimeOffset?`, which threw a TypeError and stays null now. Its second
  review found that the date was one case of a class: a nullable struct with a conversion of its own,
  a `Factor?` scaling a span, handed its null to the twin's static, which read it and threw, and a
  null curated glyph became a glyph. Every lifted user-defined conversion, an app's, the vocabulary's
  and the date's alike, lets a null through now, and an operator that takes the nullable itself still
  receives it. Its third review found a chain from a refused package static told again where it went
  on, `Status.Make().GetType()` reporting `object.GetType` as well: the fence records what it refuses
  now, and so does the construction fence, whose `new Stopwatch().Elapsed` told `Stopwatch.Elapsed`
  again, so each chain is told once, at its root. Proposed and archived through OpenSpec
  (`openspec/specs/runtime-dates`, `transpiler-bcl`).
- **2026-10-17 · Object and enum members answer as .NET does**: `object.Equals(a, b)` went out as
  `object.equals(a, b)` (`ReferenceError: object is not defined`,
  [#902](https://github.com/eQuantic/equantic-ui/issues/902)); `GetType()` and `MemberwiseClone` built
  with no diagnostic and threw in the browser (`getType is not a function`,
  [#903](https://github.com/eQuantic/equantic-ui/issues/903)); `Equals(object)` inherited from `object`
  was refused on a class receiver, and a `List<T>` held as `object` compared by its items where .NET
  compares it by reference ([#909](https://github.com/eQuantic/equantic-ui/issues/909)); `Equals` and
  `ToString` on a null record, class instance or string answered `false`, `""` or `"null"` instead of
  throwing `NullReferenceException` ([#912](https://github.com/eQuantic/equantic-ui/issues/912)); an
  enum's `Equals` threw (`equals is not a function`) and its `GetHashCode` hashed its camelCase name
  instead of its underlying number ([#926](https://github.com/eQuantic/equantic-ui/issues/926)); and an
  enum member that aliases another (`Gray = Grey`) crossed as a key of its own, unequal to its target in
  `==`, `switch`, pattern matching, `ToString` and dictionary keys
  ([#927](https://github.com/eQuantic/equantic-ui/issues/927)). The static `object.Equals(a, b)` now
  answers as its first parameter's own `Equals`, chosen from that operand's type before C# boxed it and
  bound by parameter, so `Equals(objB: x, objA: y)` asks `y`, with the second operand's type read only
  where the first one's says nothing, and a value of a type that refuses every other is unequal to one
  known to be another (a byte and an int, a char and a string, a tuple and an array), both still
  evaluated; an inherited `Equals(object)` compares an array, a list and a class that does not override
  it by reference wherever either value's type is in sight, and through an override where one exists;
  instance `Equals` and `ToString` refuse a null receiver after evaluating any argument; `GetType` and
  `MemberwiseClone` are refused with one `EQ2004` across calls, chains and method groups; an enum's
  `Equals`, a `Nullable` enum's method group included, compares by its underlying value, and its
  `GetHashCode` hashes that value as the underlying type does, a `long` enum's by the long's two halves;
  a `Nullable` tuple's `Equals` method group, which threw where it was made, is its value's; and an
  aliased member takes the first member's key and name, so `ToDictionary` accepts an enum with
  aliases. A list, an array, a tuple or an enum held as `object` on both sides has lost the type .NET
  reads, since the browser holds the first three as one JavaScript array and an enum as its member's key,
  so two lists or two arrays held so still compare by their elements, which a tuple held as `object`
  needs: the first version of this change compared every array by reference and broke a tuple in a
  `HashSet<object>`, a `Dictionary<object, …>`, `Distinct`, `Equals` and a generic record's `Equals`,
  five cases that now pin it. Copilot's first review found seven of the defects fixed here (a `Nullable`
  enum's group, a null string's `ToString`, a long enum's hash, the operands' order, the first operand's
  override, two primitive types the browser holds alike, a tuple beside an array); the other two are that
  gap. Proposed and archived through OpenSpec (`openspec/specs/transpiler-bcl`).
- **2026-10-17 · Photon keeps an element per position, and a frame builds what changed**: E1 of the
  element tree (docs/ELEMENT-TREE-PLAN.md). `Element`, `ComponentElement`, `NodeElement` and
  `BuildOwner` are written in `eQuantic.UI.Primitives`, host-only until the browser drives them, and a
  Photon host keeps its tree in one across frames: a stateful instance is held by its position, matched
  as the paths always matched it, and `ComponentInstanceStore` is gone. A frame builds before it lays
  out, so a box that measures its child twice and intrinsic sizing read one subtree, with the child's
  own state, and a grid's hug column stopped probing every candidate at one shared path. A `SetState`
  marks its element, the owner asks the host for a frame, and only marked positions build; input and
  invalidations still rebuild everything. The host listens to its owner once, which closes the
  handler that a stateful root gained on every frame ([#935](https://github.com/eQuantic/equantic-ui/issues/935)),
  and a request for a frame made after the build is no longer written over at the frame's end. The
  dense scene's steady frame went from 64.2 KB to 38.3 KB and a stateful one's from 98,480 to 28,742
  bytes; the budgets are tightened to match. Run through eqc, the engine is refused in three places,
  recorded for E3 ([#950](https://github.com/eQuantic/equantic-ui/issues/950)). Proposed and archived
  through OpenSpec (`openspec/specs/element-tree`).
- **2026-10-17 · The client boundary's spec says what the build does**: after #944 merged, its spec
  refused a kept-out type named only in a base list, which the build never did and should not, since
  no twin writes the argument: `Home : StatelessComponent, IMark<Ledger>`, `Home : Shell<Ledger>` and
  `LedgerHolder : Holder<Ledger>` build, in the app and from a library, and no module names `Ledger`.
  The spec now lists the base list, a dictionary's key or value type and a string literal among the
  positions written as nothing, and says what #944's last commit refuses: the enumerator's protocol in
  a spread and a LINQ operator, and a call through a variant receiver. A test pins the three headers,
  the ledger entry of #944 no longer claims the refusal, and the wiki's EQ2010 row says all of it in
  its five languages ([#945](https://github.com/eQuantic/equantic-ui/issues/945)). Proposed and
  archived through OpenSpec (`openspec/specs/client-boundary`).
- **2026-10-17 · The spreadsheet's engine leaves the vocabulary**: `SheetController`, its document,
  its editing, its keymap and its model lived in `eQuantic.UI.Primitives`, because `SheetSurface`
  took the controller and both realizers drove it directly, each turning a press into a cell with its
  own copy of the same prefix sums. They are an assembly of their own now, `eQuantic.UI.Sheet`, one
  type per file, which both SDKs add to an app as they add `eQuantic.UI.Code`, and `SheetSurface`
  takes an `ISheetSurfaceModel` that says what a host may tell the engine: a key, typed text, a
  pointer and the clipboard's events. The window the surface draws went with them (`SheetGrid`,
  handed over by the component as it builds), so what a press means is answered once: `PhotonHost`
  keeps only which surface a press began in, and the web half imports nothing of the engine. The
  breaks, for an app: `using eQuantic.UI.Sheet;` where it names the engine's types, `CopyTsv` and
  `PasteTsv` are `CopyText` and `Paste`, and a hand-built surface's `FirstRow`/`FirstCol` are
  `SheetController.Grid`. One behaviour moved with the protocol: on Photon a cut with no clipboard
  no longer clears the cells it could not copy, a cut writes the clipboard before it empties anything
  (on the code surface too, where a refused write had already deleted the text), and a press the
  system takes away reaches the engine as a new `PointerPhase.Cancel`, as does a browser press whose
  release the page never heard, so a fill nobody let go of pours nothing. And driving the dashboard's sheet to prove the move
  found an older defect: the web half focused the sheet before reading where it was pressed, the
  focus scrolled the scroller 127px, and the first press selected the cell five rows below. The point
  is read first now, and the focus takes no scroll. The spreadsheet's goldens and suites pass
  unchanged on both targets ([#185](https://github.com/eQuantic/equantic-ui/issues/185)). Proposed and
  archived through OpenSpec (`openspec/specs/spreadsheet`).
- **2026-10-18 · The spreadsheet is planned to stand beside Excel and Google Sheets**: Edgar set the
  bar for the shared `Spreadsheet`, and `docs/SPREADSHEET-PLAN.md` lays it out after driving the
  component in Chromium found seventeen defects and reviewing the plan an eighteenth: inside a
  scrolling page the sheet lays out at its full height and its headers scroll away, nothing keeps the
  active cell in view, the column headers drift from their columns in a narrow window, there is no
  horizontal scroll, text arrives only through `keydown`, and a cell key packed into an `int` cannot
  address a row past 131 071. Decided with Edgar: a two-dimensional viewport with pinned bands in the
  vocabulary, Excel's 1 048 576 by 16 384 grid, the cell editor on the code editor's engine, the
  formula bar and the status bar as components of their own, in a family assembly beside the charts',
  formulas in an opt-in package, and interaction before values, formatting and formulas. Twelve
  slices, each a story under
  [#981](https://github.com/eQuantic/equantic-ui/issues/981), which supersedes #304.
- **2026-10-18 · What a Photon node keeps lives on its element**: the first half of E2 of the
  element tree (docs/ELEMENT-TREE-PLAN.md). A scroll view's offset, a drag, an `InView`'s last report,
  a `Presence`'s entrance and a transition's tracks moved from five stores keyed by layout path onto
  the node's element (`NodeElement.State`), and leave the tree with it, so a node drawn at the place of
  another starts with its own: a page that replaces another no longer opens its list scrolled where the
  old page's was, a box mounts at its width instead of gliding from the old one's, and a `Presence`
  replaced at its place fades out while the new one enters, as on the web. A presence hands its last
  paint to the host's clock when its element leaves, and the realizer ends the frame before it draws
  the exits, so a layer that closes fades from the frame it closed in. What was left of each store is
  the host's clock for it (`ScrollClock`, `DragClock`, `TransitionClock`, `PresenceClock`), and
  `InViewStore` is gone: an `InView` reports in a tree that is drawn again. A transition's tracks are
  found by a value now, not by strings formed every frame, and a new scene of gliding cards went from
  73,669 to 39,133 bytes a frame ([#975](https://github.com/eQuantic/equantic-ui/issues/975)).
  Proposed and archived through OpenSpec (`openspec/specs/element-tree`).
- **2026-10-18 · A nullable struct answers as .NET does**: a member a struct declares, read through `?.`
  on a nullable value of it, was translated by its name, so `a?.Value` answered the struct itself,
  `a?.HasValue` whether it was null and `c?.Count` a `length` no struct has
  ([#966](https://github.com/eQuantic/equantic-ui/issues/966)); `NullableStrategy` now answers only the
  members `Nullable<T>` declares, by the symbol the model binds, and a count is read on the value's type.
  An empty nullable unwrapped to a value carried its null on, so `(Cents)n` over a struct's own
  `explicit operator Cents(int)` built a `Cents` holding null, and a cast, a `foreach` element and `Value`
  answered null ([#967](https://github.com/eQuantic/equantic-ui/issues/967)); every unwrap the bound tree
  applies now goes through `$eq.nullable.value`, which throws .NET's `InvalidOperationException`.
  `Equals` over a nullable struct, `Nullable.Equals` and `EqualityComparer<T>.Default.Equals` failed the
  build with EQ2004 ([#968](https://github.com/eQuantic/equantic-ui/issues/968)) and lower now to the
  comparison the type's default comparer is, two empty values equal and an empty one unequal to any; a
  struct's or a class's own `Equals` that is the app's code is asked every time, a value compared with
  itself included, behind a base that overrides nothing too, through `$eq.equalsOwn`, and
  `$eq.equalsOwnGeneric` in generic code, where an identity check had answered first (`v.Equals(v)` and
  `v.Equals(null)` over a struct value since #947), a record's synthesized `Equals` keeps the reference
  check C# writes into it, and only `EqualityComparer<T>`'s own `Default` is taken for the comparer. A
  comparison that reaches an `Equals` marked `[ServerOnly]`, which no twin holds, fails the build with
  EQ2010 at the call, as a call bound to it does, where it fell back to identity or to the members a
  struct's twin compares.
  The spreadsheet's fill move compares its preview as C# reads it, `FillTarget != before`, with no answer
  changed ([#969](https://github.com/eQuantic/equantic-ui/issues/969)). Ninety-five cases, and fifteen
  through an app's module graph, executed on both sides, pin it; 73 of the first and 14 of the second
  failed before. The `ToString` group of a nullable value, which wrote JavaScript's text when it was
  reported, was measured answering as .NET's already, and six more cases pin it
  ([#955](https://github.com/eQuantic/equantic-ui/issues/955)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`, `openspec/specs/transpiler-bcl`,
  `openspec/specs/client-boundary`).
- **2026-10-18 · A probe's build cannot hang the Web suite**: the suite hung, every thread waiting,
  until someone killed it, on about every other run, twice caught in the case that builds a scratch
  project through `SdkProbe.Run`. `dotnet test` sets `MSBUILDENSURESTDOUTFORTASKPROCESSES=1` for its
  own build and the test host hands it to every child, so MSBuild started each worker node of a probe's
  build on the probe's own stdout and stderr. The node is reusable and outlived the build, and the
  probe read both streams to their end with no deadline: measured, a probe's build exited after 2.4
  seconds and its streams were still open 30 seconds later, held by the node it left. One owner,
  `tests/Shared/ChildProcess.cs`, now starts every process a test starts and holds the exit and the
  end of both streams to one deadline, so a late run fails as a `TimeoutException` naming the
  command, and it starts `dotnet` without that variable and with node reuse and the build servers
  off. A guard fails on a process started anywhere else under `tests/`, where fourteen files had
  started their own: five `dotnet`, and git, Bun, Node and a stand-in rebuild in the rest. Two
  cases pin it, a shell that leaves a thirty-second sleep holding its stdout and a build that starts
  a worker node of its own on the probe's pipes: on the helper as it was, the first waited out the
  sleep and the second held the test host until the blame collector's timeout. The Web suite then ran whole five times in a
  row, 1,175 tests each, and every run passed, in 96 to 111 seconds. And CI's test step stops a test
  that hangs after fifteen minutes and names it, where a hang held the runner until the job's own
  timeout ([#971](https://github.com/eQuantic/equantic-ui/issues/971)).
- **2026-10-18 · The Photon host finds a control by its position**: the second half of E2 of the
  element tree (docs/ELEMENT-TREE-PLAN.md). The press, the keyboard focus, the field being edited and
  the hover chain follow the element of the control they belong to, where they followed its layout
  path, and a path is a place, not a control: a page that replaced another under the focus handed it
  to the new page's button, and a key that changed on a slot holding one child left a press on the
  newcomer, so a release ran a handler nobody pressed. A focus whose position leaves the tree is
  forgotten, as a browser's is. Every position takes an integer id when it mounts (`Element.Id`), a
  linked run takes one its paragraph's position keeps (`NodeElement.PartId`), and the macOS, iOS and
  Android bridges name a node by it (`SemanticNode.Id`, `PhotonHost.Activate`, `Adjust`, `FocusedId`).
  The path is gone from the layout, the realizer and the host. A frame after input builds what its
  handlers marked with `SetState`, where it rebuilt every component: a press on one card of a dashboard
  went from 94,190 to 31,246 bytes a frame. A field's or a surface's handler that calls no `SetState`
  still gets a frame that rebuilds everything, so a key always shows. Work posted to the thread that
  draws no longer rebuilds every component either
  ([#976](https://github.com/eQuantic/equantic-ui/issues/976)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-10-19 · A message names its culture**: `EmailRenderer.Render` takes the message's culture as
  a `CultureInfo`, names it on `<html lang>` by its IETF tag (`zh-Hans` for the legacy `zh-CHS`) and
  renders the tree under it, so the numbers, dates and looked-up texts its components write are in the
  language the attribute names, where every message said `en`. The markup stays invariant in every
  culture, a message given no culture or the invariant one says English, and the caller's cultures are
  back after the render, a failed one included. eQuantic.Auth, which sends its e-mails in English and
  Portuguese, rewrote the attribute after rendering until now
  ([#942](https://github.com/eQuantic/equantic-ui/issues/942)). Proposed and archived through OpenSpec
  (`openspec/specs/email-realizer`, a new spec).
- **2026-10-19 · 0.2.0-preview.64 released** from `fddeecdb`: the compiler answering as .NET does,
  or stopping the build where it went quiet, at a page's boundary (#944, #946), at a .NET read, a
  method group, a package's static or a construction the browser lacks (#921, #958, #964), in object
  and enum members (#947), a tuple and an anonymous object (#906), LINQ's keys (#925), a decimal
  (#923), sorted collections' live views (#919, #929), names spelled with `@` (#931) and nullable
  structs and their lifted operators (#972, #977); Photon's element tree (#960, #978, #994); the
  spreadsheet's engine in `eQuantic.UI.Sheet`, a new package (#949); a phone that opens a link
  (#918); an e-mail that names its culture (#1000); and what 1.0 promises, and to which assembly
  (#901), with the release's own issue (#1001). All 51 packages answered the version on nuget.org
  eleven minutes after the publish, the new `eQuantic.UI.Sheet` among them, and an app scaffolded
  from the published templates restored them cold and built with no warning
  *([v0.2.0-preview.64](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.64))*.
- **2026-10-19 · A table scrolls Excel's whole sheet on both axes, on both targets**: the
  spreadsheet could address 131 071 rows and scroll one axis, because its cell key packed into an
  `int` and its viewport was a vertical list. The vocabulary gains `TableViewport`, a window onto a
  grid with pinned leading rows and columns whose scroll model it carries, and the components gain
  `TableView`, which builds only the cells in view; both realizers own the offset, since Chromium
  draws an element at most 16 777 214 px tall and a million rows of 28 reach 29 million. Every shell
  reads both axes of the wheel, and the cell key is a `long`. Proved in Chromium on the dashboard's
  `/table` and on Photon in the gallery, and benched at 1 048 576 by 16 384: 1.2 ms a step inside the
  window on Photon, 14.6 ms a rebuild
  ([#982](https://github.com/eQuantic/equantic-ui/issues/982)). Proposed and archived through
  OpenSpec (`openspec/specs/table-viewport`).
- **2026-10-19 · The code editor shows its problems and explains the code**: slice 4 of
  `docs/CODE-EDITOR-PLAN.md`, its problems and its hover. `CodeDiagnostics` holds what the app reports
  and what its providers answer, asks them once typing pauses with one request out at a time, and
  carries every problem through each edit (`CodeEdit.Carry`; undo and redo now raise the edit they
  make) until whoever reported it reports again. `CodeHoverSession` waits for a pointer to rest, or
  answers ⌘K ⌘I and F8 at once, and holds the card's problems and answers. `CodeEditor` draws a
  problem as a wave in its severity's colour, or three dots for a hint, marks a line's worst error or
  warning in the gutter, and draws the card as a note of its code surface (`CodeSurface.Notes`), a
  polite live region when a key brought it up; both hosts report a pointer at rest to the model.
  `Task.Delay` waits in the browser as .NET waits, its cancellation and its argument checks included.
  Found on the way: an answer that found the same problems made a parent that builds on them build
  again without end, the three new properties never reached the editor a position keeps, and on the
  web the card F8 brought up stood where the view had been before the code slid to the caret
  ([#299](https://github.com/eQuantic/equantic-ui/issues/299),
  [#1005](https://github.com/eQuantic/equantic-ui/issues/1005)). Proposed and archived through
  OpenSpec (`openspec/specs/code-diagnostics`, `openspec/specs/code-hover`, new specs).
- **2026-10-21 · A page uses a passkey, from one C# contract**: D35 of Track D. `IPasskeys` creates a
  passkey from the relying party's creation options and signs with one from its request options, both
  the W3C Web Authentication JSON in and out, so an app relays its server's text to the device and the
  device's back without learning a field of either. Each ceremony answers a `PasskeyResult` whose
  `PasskeyOutcome` says how it ended (`Succeeded`, `Cancelled`, `AlreadyRegistered`, `Failed`, and
  `Unavailable`, the zero, so a result nobody filled in never reads as a sign-in), and a cancellation
  token aborts it. The browser realizes it over `navigator.credentials` in a secure context, through
  its own JSON conversions where it has them and the members every ceremony needs where it does not;
  the server render answers unavailable. The documented pattern asks the server for the options when
  the screen opens, because Safari runs a ceremony only inside the person's gesture and a round trip
  between the press and the call can spend it, and renews them on a clock while the screen sits idle,
  because a challenge lapses. The sample's `/passkeys` page creates a passkey, signs in, is refused a
  second one, recovers from a server that fails mid-ceremony and starts no ceremony with lapsed
  options, in a real Chrome over a virtual authenticator, kept as
  `tests/e2e/tests/passkeys.spec.ts` ([#1017](https://github.com/eQuantic/equantic-ui/issues/1017);
  Apple, Android and Windows follow in [#1018](https://github.com/eQuantic/equantic-ui/issues/1018),
  [#1019](https://github.com/eQuantic/equantic-ui/issues/1019) and
  [#1020](https://github.com/eQuantic/equantic-ui/issues/1020)). Proposed and archived through
  OpenSpec (`openspec/specs/device-passkeys`, a new spec).
- **2026-10-19 · The code editor explains the call being written, and its completion waits for no
  provider**: the rest of slice 4 of `docs/CODE-EDITOR-PLAN.md`. `CodeSignatureHelpSession` opens the
  panel on a provider's trigger character or ⌘⇧Space, asks again while it shows, after 120 ms as VS Code
  does and at once on a retrigger character, and lets its providers (`ICodeSignatureProvider`, LSP's
  `textDocument/signatureHelp`, typed) say which signature applies and which argument the caret is on,
  `gap:` included, and close it by answering none. ↑ and ↓ walk the overloads, ⌥↑ and ⌥↓ beside a
  completion list too, the arrows are the caret's while a card hides the panel, and Escape closes it. An
  app's provider keeps the trigger characters it does not declare in the browser too, the runtime carrying
  the interface's defaults.
  `CodeEditor.SignatureProviders` draws it as a note of the code surface over the caret's line, on the
  other side of a completion list, the argument marked in the accent colour, a polite live region. The
  completion applies each provider's answer as it arrives, in the order of `Providers`, keeping the
  entry selected, and a request belongs to its provider, so asking one again no longer drops what a slow
  one still owes ([#298](https://github.com/eQuantic/equantic-ui/issues/298),
  [#620](https://github.com/eQuantic/equantic-ui/issues/620)). Both run the same on the web, sessions
  executed against .NET key by key. Proposed and archived through OpenSpec
  (`openspec/specs/code-signature-help`, a new spec, and `openspec/specs/code-completion`).
- **2026-10-20 · The code editor's keys are commands, and its keymap is data**: the first part of slice 2
  of `docs/CODE-EDITOR-PLAN.md`. Every action a key ran is a `CodeCommand`, and `CodeKeymap.Defaults` is
  a table of `CodeKeyBinding`s from the SDK's `KeyChord` to a command, one for each keyboard convention,
  a chord trying its commands in order until one runs and a binding of two keys waiting only while its
  command could run. `CodeEditorController.Execute` runs a command with no key, `CanExecute` says whether
  it would, and `CodeEditor.KeyBindings` puts an app's own bindings over the defaults, a chord bound to
  `None` going back to the host. A chord names its modifiers exactly: measured over every key and every
  combination of the four modifiers in both conventions and ten states (`CodeKeymapBehaviourTests`), the
  combinations the hand-written keymap claimed by accident went to the host, and every chord the tables
  name answers as before but three, on purpose (⇧Tab and ⇧Enter over a list, ⌥↑ ⌥↓ outside the
  signature panel) ([#1010](https://github.com/eQuantic/equantic-ui/issues/1010)). Proposed and
  archived through OpenSpec (`openspec/specs/code-keymap`, a new spec).
- **2026-10-21 · 0.2.0-preview.65 released** from `9bab1d2d`: a page that uses a passkey from one C#
  contract, realized in the browser (#1021), a table that scrolls Excel's whole sheet on both axes, on
  both targets (#1014), and a code editor that shows its problems and explains the code (#1008), with
  the release's own issue (#1023). The publish pushed all 51 packages, and all 51 restored cold from
  nuget.org an hour and a half after the tag. An app scaffolded from the published templates built in
  Release with no warning, served the Server package's runtime byte for byte, counted in a browser,
  and resolved `IPasskeys` to the browser's realization
  *([v0.2.0-preview.65](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.65))*.
- **2026-10-22 · The spreadsheet scrolls both axes on the table viewport**: the sheet moved into an
  assembly of its own, `eQuantic.UI.Spreadsheets`, and onto slice 0a's viewport, its headers pinned
  rows and columns of the table, so a cell starts under its header by construction and only the cells
  in view are built, at 100 000 × 100 in the gallery and up to Excel's extent. The engine reads a
  press against the live scroll, keeps the active cell in view through a reveal version that carries
  the cell the command left, and scrolls a held drag; the selection is drawn as marks, the colours
  come from the theme's new sheet slot, and the web surface takes pointer events, a finger's tap
  selecting on release and its pan scrolling. Measured in Chromium (headers aligned to 0 px at 400, 900
  and 1 440 px; a drag held below the grid scrolled 1 383 px in a second and stopped on release) and
  benched at 100 000 × 100: a keystroke 2.6 ms on Photon and 9.1 ms in the runtime
  ([#995](https://github.com/eQuantic/equantic-ui/issues/995)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet`, `openspec/specs/table-viewport`).
- **2026-10-24 · The code editor moves, copies, deletes, joins and sorts lines**: the second part of
  slice 2 of `docs/CODE-EDITOR-PLAN.md`. ⌥↑ and ⌥↓ move the lines the selection takes, the selection
  with them, ⇧⌥↑ and ⇧⌥↓ copy them, ⇧⌘K deletes them, ⌃J joins them as VS Code joins (the next line's
  leading spaces and tabs go, and one space joins the text), ⌘↩ and ⇧⌘↩ open a line below and above
  the caret's, and two commands no key runs sort them, case aside and then by code unit, the same on
  both targets. Each operation is one replacement and one undo step, and the history records the
  selection it leaves, so redo selects the lines again. Compared with the twin over the joins of the
  white space .NET and JavaScript disagree on, the sorts of lines whose order only case decides, and
  seeded sessions on a real file (`CodeLinesTwinTests`): the joins fail against a twin that trims with
  JavaScript's own `trimStart`, and the sorts against one that orders by its own lower case
  ([#1011](https://github.com/eQuantic/equantic-ui/issues/1011)). Proposed and archived through
  OpenSpec (`openspec/specs/code-lines`, a new spec).
- **2026-10-24 · The document is the theme's**: the first slice of #1038, under the epic of any design
  system in C# with no CSS (#1035). `IAppTheme` names the document around the components: `TextFamily`
  beside `MonoFamily`, and `Selection`, `OnSelection`, `Placeholder`, `ScrollbarThumb` and
  `ScrollbarTrack`, each defaulting to the value the SDK already drew with, so Photon's goldens hold. The
  web's theme stylesheet writes the body, the selection, every field's placeholder and, when the theme
  sets them, the page's scrollbars from them, on every page (Photon's theme when the app chose none, which also defined the
  variables a table's scrollbars named and nothing declared), and it comes before the app's own CSS.
  `HtmlShellOptions.SetBaseStyles` and `BaseStyles` gave way to `AddStyles`, which appends. Photon sets
  a field's text through the merge a `Text` goes through, and a field's placeholder, a table's
  scrollbars and the code editor's selection read the slots on both targets, the text a selection
  covers in `OnSelection`. A page the server does not render shows a placeholder the theme's
  stylesheet centres, and answers 200: in production an app with a 500 page used to answer every
  `DisableSsr` page with it, because the server told the two apart by the placeholder's text. On the way,
  `IAppTheme.cs`, `UIExtensions.cs` and `TokenCss.cs` split into one type per file, the stylesheet
  generator was renamed `ThemeStylesheet`, and twelve copies of a test rasterizer became one
  ([#1038](https://github.com/eQuantic/equantic-ui/issues/1038)). Proposed and archived through
  OpenSpec (`openspec/specs/document-theme`, a new spec, `typography` and `page-routes`).
- **2026-10-24 · The runtime cases as the newest ICU does**: `ubuntu-latest` moved to Ubuntu 26.04, whose
  ICU is 78, Unicode 17, and .NET 10 there upper-cases `ƛ` to `Ƛ`, where the runtime kept the letters
  Unicode 16 and 17 cased as the servers of Ubuntu 24.04 and Windows keep them: 48 cases of
  `CasingConformanceTests` failed on `main` and on every pull request. Edgar's decision was the newer
  Unicode: the runtime's list of the code points to keep their case became the list of their case pairs,
  written out so that a browser whose own Unicode is older answers as the servers do, and the 48 cases
  pass on macOS 26 and fail there on main's runtime. On a host whose ICU is older the suite leaves those
  letters out of the cases that read every code point and compares every other one
  ([#1032](https://github.com/eQuantic/equantic-ui/issues/1032)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-10-25 · A face a page names loads on the web as it does on Photon**: the third slice of #1038
  ([#1056](https://github.com/eQuantic/equantic-ui/issues/1056)). A family a `Text` names at a call site
  loads wherever it comes from, built by hand or read from a library's catalog. A page the server renders
  declares, in an `eq-faces` style element in its head, the faces of every such family the theme's
  stylesheet does not declare, collected while it renders (`FaceSink`, beside `StyleSink`). A page the
  browser builds declares a family the first time the runtime sets or measures text in it, once every file
  of it is there, as the same `@font-face` rules, unless the document has it, asking for each file by its identity at
  `/_equantic/fonts/<assembly>/<resource>`, which the server sends on to the hashed URL. The web serves a
  face the theme names, or one an eQuantic build embedded in an assembly the app's deployment carries,
  read from the deployment so every instance answers every URL, a library the app names only as text
  included: a family over a font a library embedded another way is
  served nowhere, and logged. A family is declared once, falls back whole when a file fails to load,
  whoever declared it, and the pages that measured text in it measure again. `ServedFonts` became a
  service the render and the routes share. Proposed and archived through OpenSpec (`font-faces`).
- **2026-10-25 · A face from Google Fonts is fetched by the build and served by the app**: the fourth slice of
  #1038 ([#1057](https://github.com/eQuantic/equantic-ui/issues/1057)). An app declares a family in C#,
  `[assembly: GoogleFont("Inter", FontWeight.Regular, FontWeight.Bold, Italic = true)]`, and the build fetches
  the file of each cut before the app compiles (eqicon's `fetch-fonts`, from a target before
  `AssignTargetPaths` in both SDKs), keeps it under `obj/equantic/fonts/google` and embeds it as the faces
  under `Assets` are, so the catalog names `Fonts.Inter` and the server and Photon load it from the app. No
  page asks Google for anything. Each file is pinned in `fonts.lock.json` beside the project, by its URL and
  its SHA-256, written by the SDK and committed by the app as NuGet's `packages.lock.json` is: a pinned file
  that changed or vanished, or a cut added to a family Google has replaced, fails the build (EQ4009) until the
  family is taken out of the lock. No build takes a pin out, since the families a build reads depend on its
  symbols, each build embeds from a folder of its own, and a build that fails leaves the lock as it was. EQ4007 refuses a
  declaration the build cannot read before the compile, and EQ4008 a family, weight or italic Google does not
  have, or Google out of reach. The weights outside `FontWeight` are #1082. Proposed and archived through
  OpenSpec (`font-faces`).
- **2026-10-25 · A number is read in the culture the call names**: `decimal.TryParse(text,
  NumberStyles.Float, CultureInfo.CurrentCulture, out var d)` failed the build (EQ2108), and a number
  read with no provider read the invariant culture in the browser under a warning (EQ2110), where .NET
  reads the current one; the spreadsheet's status bar met it summing `7,01` on a pt-BR page. The
  runtime's number grammar, .NET's `TryParseNumber` with the invariant culture's symbols written in,
  takes the culture's `NumberFormatInfo` and matches it as .NET 10's source does (a no-break space read
  from a typed space, a hyphen for a culture whose minus is U+2212, the currency's separators before the
  number's, a real's infinity and NaN in the culture's words). eqc asks the date readers' policy: no
  provider, the current culture and a null one, a null behind a cast included, read the page's culture,
  the invariant culture passes a flag, any other is EQ2108; `ParseCulture` and EQ2110 are gone. Proved by
  eight cases in nine cultures run on both sides
  ([#1087](https://github.com/eQuantic/equantic-ui/issues/1087),
  [#908](https://github.com/eQuantic/equantic-ui/issues/908)). Proposed and archived through OpenSpec
  with slice 2a (`openspec/specs/transpiler-bcl`).
- **2026-10-25 · An undo step holds the edits one command made, and a moved line keeps its problems**: a
  line operation of #1033 was one replacement over every line it rewrote, so `CodeEdit.Carry` took a
  problem on a moved line to the replacement's ends, over the moved line and the one it passed. A step of
  the history is now the edits one command made, in order: undo takes them back last first, redo makes them
  again, and the editor raises `Changed` once the step is made, with every replacement in the order made, a
  `CodeChange`, where it raised one `CodeEdit` or null. The editor's problems follow each replacement the
  moment the document takes it, as its colours do, so one reported at any moment stands where it was
  reported.
  A move is the line it passes written on the block's other side and deleted where it was, so the block's
  problems travel with it, through the move, its undo and its redo
  ([#1031](https://github.com/eQuantic/equantic-ui/issues/1031)); one of no width at the document's end
  is [#1059](https://github.com/eQuantic/equantic-ui/issues/1059). The history's twin met a transpiler gap
  on the way: a method's outs were declared untyped in TypeScript, and one assigned an empty list failed
  `tsc`; eqc declares them `any` there now
  ([#1034](https://github.com/eQuantic/equantic-ui/issues/1034)). Proposed and archived through OpenSpec
  (`openspec/specs/code-history`, `openspec/specs/code-lines`, `openspec/specs/code-editor`).
- **2026-10-25 · A shipped family crosses hydration whole**: what Copilot's third review of #1062 found
  after it merged ([#1069](https://github.com/eQuantic/equantic-ui/issues/1069)). The theme bridge sends
  a family with its files, so a component reads after hydration the family it read on the server, a
  file's names written escaped inside the script element, and the generated theme writes them the same
  way. A call eqc reads from its syntax places every element it lists for a params parameter in that
  parameter, after a named argument too, where one place a parameter dropped the rest. Android caches a
  face whole or not at all, and a cache that cannot take it is a face that did not register. Proposed and
  archived through OpenSpec (`font-faces` and `transpiler-expressions`).
- **2026-10-25 · A theme ships its faces**: the second slice of #1038, under the epic of any design
  system in C# with no CSS (#1035). A family is a type: `FontFamily` names it and carries its files,
  each a `FontFile` (the assembly it is embedded in, its resource, its weight range, its italic), and
  `TypeStyle.Family`, `IAppTheme.TextFamily` and `IAppTheme.MonoFamily` take it, the string going with
  no conversion beside it. An app declares nothing for its own faces: both SDKs embed every `.ttf` and
  `.otf` under `Assets`, and eqicon reads each file's family, weights and italic into a typed `Fonts`
  catalog, stopping the build on a file it cannot read (EQ4005) or two that claim one face (EQ4006).
  The web serves every file of the theme's families and of the app's catalog by the hash of its bytes,
  immutable, declares each with an `@font-face` rule in the theme's stylesheet and preloads the text
  face's upright files; a page that measured text in a face still loading rebuilds when it arrives.
  Photon registers a family's files with each shell's text engine the first time text asks for it:
  CoreText's font manager on Apple, an in-memory font collection on Windows, typefaces from the cache
  on Android ([#1055](https://github.com/eQuantic/equantic-ui/issues/1055)). A family a page names
  outside the theme and the catalog loads on the web in #1056, and a face from a provider in #1057.
  Proposed and archived through OpenSpec (`openspec/specs/font-faces`, a new spec, and `typography`).
  Its review found eqc deciding a params argument by its type, so a collection that was not an array
  arrived as one element, and recursing until the stack overflowed on a C# 13 params collection listed
  at a call: both are read from the bound tree now.
- **2026-10-25 · Text is set in each of the nine weights, on the web and on Photon**: a task under #1038
  ([#1082](https://github.com/eQuantic/equantic-ui/issues/1082)). `FontWeight` names the nine weights OpenType
  defines, `Thin` (100), `ExtraLight` (200), `Light` (300) and `Black` (900) appended to the five, so
  `GoogleFont` takes all nine. The runtime reads a weight's number from a table generated from the C# enum
  (`FontWeightNumbers`), where a hand-written switch drew the new ones at 400. CoreText is asked for the
  weight itself, its weight trait, with the slant, where it was asked for one bold trait at 600 and above,
  and Android for the weight from API 28. A family that ships files is drawn from the file of its weight and
  slant, opened directly and chosen as a browser chooses (`ShippedFaces.FileFor`), since CoreText's match by
  weight picked neighbouring files of Inter, measured. On Apple a variable file is opened at the weight on its
  axis, which the review of this change found had regressed to the default instance, and a shipped file is no
  longer registered with the font manager, which nothing reads now. Windows still asks DirectWrite by weight
  ([#1099](https://github.com/eQuantic/equantic-ui/issues/1099)). eqicon's catalog reads a static face's weight from its
  `STAT`, where Google's Thin and ExtraLight of Inter, which both carry the weight class 250, say 100 and 200.
  Proved in a browser, in a Photon frame drawn on macOS with no window and on the Android emulator. Proposed and
  archived through OpenSpec (`typography`).
- **2026-10-25 · The board's Roadmap shows real dates and a forecast measured on the board**: the
  view was empty, and nothing on the board carried a size, so a count of issues or of pull requests
  dated 1.0 for the next day. Issues carry points now, Fibonacci from 1 to 13 in the board's
  Estimate field, and a delivered issue nobody pointed gets the points of the lines a person wrote in
  the pull requests that closed it, the files a tool writes left out: the board's 361 delivered
  issues were pointed that way, and its 273 open ones by hand against them. `scripts/roadmap.py`
  measures the pace in points over 28 calendar days (1,141 points, 40.8 a day, on the day it
  landed), plans the open work with a lane per epic at the share each had, writes the real dates of
  what happened and the forecast of the rest on epics and features, and gives each milestone a plan
  date, a range from a thousand runs and the date it would land with all the pace. It never closes an
  issue: a feature here also collects the defects found around it, so one whose sub-issues are all
  closed is listed for a person, which kept the 1.0 security review (#306) open. The slices E3 to E5
  of the Element tree went on the board for 1.0 (#1093, #1094, #1095), and fourteen issues no epic
  held were typed and placed under one
  ([#1090](https://github.com/eQuantic/equantic-ui/issues/1090)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-10-25 · A cell's editor takes every character a keyboard types**: a cell's entry became the code
  engine's document, edited through the platform's own text door on both targets, so a dead key, an input
  method's composition, an emoji and AltGr reach the cell, and a caret, a selection, word moves and undo
  live inside it. Enter and Edit modes, the line break, the fill of a selection, the date and time chords,
  Backspace that edits and an editor that grows over its neighbours came with it, and the formula bar and
  the name box joined the family as components the app places beside the grid, views of one controller.
  Escape releases Tab, so a keyboard can leave a sheet ([#732](https://github.com/eQuantic/equantic-ui/issues/732)).
  On the way a single line of text began keeping its spaces on the web, as Photon and Flutter keep them,
  and the code engine learned to hold one line. Proved in Chromium on the dashboard's `/sheet` and in a
  real PhotonDesktop window through the macOS shell's text input client (dead keys and a Japanese
  composition), and
  benched at 100 000 × 100: a character into an open entry 3.0 ms on Photon and 9.5 ms in the runtime
  ([#983](https://github.com/eQuantic/equantic-ui/issues/983)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet`, `openspec/specs/code-editor`).
- **2026-10-25 · The code editor edits at every caret**: an editor held one selection, so a word renamed
  in five places was five edits and a column of values could not be typed into at once. It holds several
  now, the primary the one placed last, as Rider's is: ⌥⌘↑ and ⌥⌘↓ add a caret above or below every
  caret, ⌘D the next occurrence of the word, ⇧⌘L every one, ⌥ and a press adds or takes away a caret,
  and ⇧⌥ and a drag select a column; carets that meet are made one, as VS Code merges its cursors. Every
  command runs at every caret as one undo step, from the last caret to the first, the carets placed in
  one pass linear in their number; the line operations run once for each block of carets, and Tab, ⇧Tab
  and ⌘/ over lines are an edit a line, so a problem on an indented line keeps its text. A paste spreads
  a line to each caret, a completion goes in at every one, and undo and redo put back every caret
  ([#1012](https://github.com/eQuantic/equantic-ui/issues/1012)). The code block's twin met a transpiler
  gap on the way: an empty list of tuples was left unannotated in TypeScript and inferred as an array of
  arrays; eqc annotates it with the tuple now ([#1063](https://github.com/eQuantic/equantic-ui/issues/1063)).
  Proposed and archived through OpenSpec
  (`openspec/specs/code-cursors`, `openspec/specs/code-history`).
- **2026-10-25 · The code editor goes to a line and a symbol, and back**: an editor of thousands of lines
  had no way to a line but scrolling, no list of what the document declares and no way back after a jump.
  ⌃G opens a field over the code that reads a line and a column as VS Code's "Go to Line" reads them, ⇧⌘O
  lists the document's symbols, from `ICodeSymbolProvider` (LSP's `documentSymbol`, typed as `CodeSymbol`
  and `CodeSymbolKind`), filtered by the completion's matcher, the first word against the name and the
  others against the container, and the field's text keeps VS Code's `:` and `@` so one becomes the other.
  While it is typed the code is centred on what it reads and its lines are washed, the caret where it
  was; Enter goes there and Escape gives back the view exactly as it stood. Every move of the caret is
  heard by the jump list, by the rules of VS Code's navigation history, a jump always a place of its own,
  and ⌃- and ⌃⇧- (Alt+← and Alt+→ elsewhere) walk it, its places carried through every edit as Rider's are.
  The field is the field's own listbox, as a `Select`'s is, on both targets from the same C#. Under it, a
  `ScrollView` can be told where to go after its first frame (`ScrollView.Request`, Flutter's `jumpTo`),
  which no component could do before, and the controller knows the view it is drawn in, so it centres a
  position (`RevealInCenter`) and gives a view back. And eqc annotates an empty `[]` in a typed local
  with its item, as it did `new List<T>()`, where TypeScript refused the untyped array
  ([#1086](https://github.com/eQuantic/equantic-ui/issues/1086))
  ([#1083](https://github.com/eQuantic/equantic-ui/issues/1083)). Proposed and archived through OpenSpec
  (`openspec/specs/code-navigation`).
- **2026-10-25 · The code editor inserts snippets**: a completion could insert only plain text, so an entry
  offering a loop left the person to select its variable and its bound by hand. An entry inserts a snippet
  now, written in the Language Server Protocol's syntax and read as VS Code reads it, never failing:
  `CodeSnippet.Parse`, then `CodeCompletionItem.Snippet`, `InsertSnippet` for an app's own command, and
  `CodeSnippetCompletionProvider` for the snippets an app lists by prefix. A copy goes in at every caret as
  one undo step, taking its line's indentation, and the session walks its stops with Tab and ⇧Tab, every
  place a stop is written selected with it, so a mirror is a caret and is typed with its stop. The stop the
  carets stand at grows at its edges while the others are carried as marks, as VS Code switches a
  placeholder's stickiness; a placeholder typed over takes its nested stops; a choice shows as the
  completion's list; the final stop, Escape, between the panel and the other carets, and a caret that
  leaves end it, and its placeholders are washed on both targets. Three gaps of eqc the engine met are
  closed with it: a `StringBuilder` member is imported where it is named
  ([#1074](https://github.com/eQuantic/equantic-ui/issues/1074)), a function member whose result may be null
  starts as the null a member takes ([#1075](https://github.com/eQuantic/equantic-ui/issues/1075)), and a
  list's own `Reverse` reverses it in place, a range of a list or an array too, where it was LINQ's copy
  thrown away ([#1076](https://github.com/eQuantic/equantic-ui/issues/1076))
  ([#1013](https://github.com/eQuantic/equantic-ui/issues/1013)). Proposed and archived through OpenSpec
  (`openspec/specs/code-snippets`).
- **2026-10-25 · The enum value guard refuses a member it has no line for**: a bug under #849
  ([#1096](https://github.com/eQuantic/equantic-ui/issues/1096)). `EnumValueAbiTests` refused a recorded member
  whose number moved or that vanished, and passed over one never recorded: 18 members of `CodeCommand`, 2 of
  `SheetEditMode` and 2 of `SheetEntryView` had been appended that way, unpinned, so the next member inserted
  above one of them would have renumbered it with every suite green. A member with no line fails now, named,
  until it is recorded with `EQ_UPDATE_ENUM_VALUES=1`, and the 22 are recorded beside `FontWeight`'s four.
- **2026-10-25 · The grid selects as Excel does**: slice 2a of the spreadsheet. Several ranges at once
  (⌘/Ctrl press and drag, Shift+F8's add mode), headers read by the engine with their modifiers (a band
  pressed, dragged, stretched with Shift, added with ⌘/Ctrl), Excel's row, column, region, page and corner
  chords in both keyboard traditions, Ctrl+End to the last cell in use, Ctrl+Y, the Tab-Enter column, the
  active cell kept where the selection began, each range one outlined rectangle with header emphasis and a
  dimmed selection when the grid loses the keyboard, a cell cursor that glides through a keyed table mark
  and jumps under reduced motion, and `StatusBar(controller)`, the Sum, the Average and the Count in the
  page's language and culture. The macOS shell offers a key to the app before the input method while
  nothing is composed, so Shift+Space selects there as on every other shell; a dead key and a Japanese
  composition were proved through the shell's input client in the sheet, a text field and the code
  editor. Benched over Excel's 1 048 576 rows by 100 columns, all selected, with a hundred thousand cells
  in use: the summary costs 13 ms in .NET and 83 ms in the runtime, and a key that moves nothing reads it
  from the cache
  ([#984](https://github.com/eQuantic/equantic-ui/issues/984)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet`, `openspec/specs/table-viewport`).
- **2026-10-26 · The grid is read aloud**: slice 2b of the spreadsheet. A `TableView` says what it is to
  a reader (`TableRole`: a group as before, a table or a grid) and what each cell is (`TableCellRole`, and
  `Selected` and `Current` in a grid). The web writes a table or a grid whose rows own their cells across
  the pinned bands by `aria-owns`, each cell with its role, its column and what it spans and the grid with
  its whole row and column count, the server's first pass and the runtime alike; Photon announces five new roles (`Table`,
  `Grid`, `Cell`, `ColumnHeader`, `RowHeader`) with each cell's place and the table's extent, in AppKit's,
  Android's and UIKit's words, over a tree that stays flat until #1105 nests it. The spreadsheet's table is
  that grid, named after the sheet, its headers heading their columns and rows, and its surface announces
  each move and each growing range in the page's culture (`SheetSurface.Announcement`, from
  `SheetController.Moved`): a polite status on the web, its field's value marked live on Photon. A reader's
  activation of a cell or a header is a tap at its centre on both targets. Found on the way and fixed:
  Photon's live region announcer recorded a change inside its quiet window as said, so the second of two
  quick arrows was never heard; only the macOS shell posted an announcement, which iOS and Android now do
  too; and a heading's level reached VoiceOver as garbage on macOS (#1107). Heard with VoiceOver in Safari,
  the hidden corner put each column's header a column early, since WebKit places a cell by its order in its
  row: every cell a table holds is now one a reader reaches, the corner an empty header and a cell the
  builder leaves empty a blank one. VoiceOver's own navigation cannot yet walk into a Photon window on macOS
  (#1111). The code surface's accessible value and invalid state is #1078, next
  ([#1081](https://github.com/eQuantic/equantic-ui/issues/1081),
  [#1107](https://github.com/eQuantic/equantic-ui/issues/1107),
  [#1111](https://github.com/eQuantic/equantic-ui/issues/1111)). Proposed and archived through OpenSpec
  (`openspec/specs/table-viewport`, `spreadsheet`, `native-accessibility`).
- **2026-10-26 · The board's sprints are filled from what closed and what the plan finishes**: the
  Iteration field held three two-week sprints from 2026-09-15 and no issue. `scripts/roadmap.py` keeps
  them now on the same grid, back to the sprint holding the repository's first day, 2026-01-22,
  which is Sprint 1, and forward as far as the plan reaches (Sprint 23 to 2026-12-07). A delivered
  issue sits in the sprint it closed in and an open one in the sprint the plan finishes it in, moving
  as the plan moves, and the report gives each sprint the points its issues delivered, the lines a
  person wrote on main, which the months before the board have as their only measure, since the work
  went to main without pull requests until mid-August, and the points it is planned to hold. Sprints
  18 to 20 delivered 314, 678 and 463 points ([#1103](https://github.com/eQuantic/equantic-ui/issues/1103)).
  Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-10-27 · Android draws a shipped file the catalog weighs bold as the file draws, with no fake bold**: a
  task under #1038 ([#1109](https://github.com/eQuantic/equantic-ui/issues/1109)), found reviewing #1099. From
  API 28 the Android shell asked its engine for the style's weight over the file `ShippedFaces.FileFor` chooses,
  and minikin lays a fake bold over a face asked for 600 or more and 200 above the weight its file declares, so a
  file the catalog weighs at 700 that declares 400 drew bolder there than on every other target. The rule #1099
  wrote into the Windows shell moved into the framework, `ShippedFaces.IsDrawnAsItIs`, and both shells read it: a
  static file asked for its catalog's weight or a lighter one, or weighed bold and asked for a heavier one, is asked
  for at the weight its typeface reads in the file. Proved on the emulator three ways, rasterizing through
  `AndroidTextService` and comparing byte for byte: the change, the shell as it was and the change without the
  clause for a bold file. Proposed and archived through OpenSpec (`typography`).
- **2026-10-27 · The code editor folds its regions**: the engine had a fold contract and a row map that hides
  lines under a header, but nothing asked the contract, kept what was folded or drew a way to fold. A chevron
  beside the line numbers now marks every line a region starts on, down while open and right while folded, a
  button for a screen reader named by its lines, and a press toggles it; a folded header shows `⋯` after its
  text, which unfolds it, and the caret steps over the lines it hides. `CodeEditorController.Folding`
  (`CodeFolding`) asks `ICodeFoldProvider` (LSP's `foldingRange`, now asynchronous) once the text rests, or the
  indentation's provider when there is none, and joins the answers as VS Code's `sanitizeAndMerge` does. VS
  Code's seven keys fold and unfold in both conventions (⌥⌘[ ⌥⌘], Ctrl+Shift+[ ], ⌘K ⌘[ ⌘K ⌘] ⌘K ⌘L ⌘K ⌘0
  ⌘K ⌘J), and a fold never hides what is worked on: the regions are carried through every edit, an edit or a
  caret reaching a hidden line unfolds it, a fold over a caret puts it at the end of the header, and an answer
  never folds a region over a caret, as VS Code's folding model blocks those lines
  ([#1119](https://github.com/eQuantic/equantic-ui/issues/1119)). Proposed and archived through OpenSpec
  (`openspec/specs/code-folding`).
- **2026-10-27 · The code editor goes to a definition and its references**: the editor reached a line, a
  symbol and back, but not what a name means. F12 goes to where the name at the caret is defined, ⌘F12
  (Ctrl+F12) to where it is implemented and ⇧F12 finds where it is used, from `ICodeDefinitionProvider` (LSP's
  `definition`, `declaration`, `typeDefinition` and `implementation`, one method told which by
  `CodeDefinitionKind`) and `ICodeReferenceProvider` (`references`), as VS Code's `SymbolNavigationAction`
  answers them: one place gone to, near the top of the view and recorded as a jump, several listed in the
  go-to field with their lines, filtered by what is typed, none said in a card at the caret, and the
  references instead on the definition itself. F4 and ⇧F4 walk the places of the last list, shown or not,
  carried through every edit. ⌘ over a name (Ctrl elsewhere) underlines it when a provider says where it is
  defined, the pointer a hand over it, and a click goes there, as VS Code's `ClickLinkGesture` does. A place
  in another document is handed to the app (`OpenRequested`, `CodeEditor.OnOpenRequested`), which owns its
  documents. Under it, a code surface says what the pointer looks like over it (`ICodeSurfaceModel.CursorAt`),
  the hosts hand it the modifiers a pointer passes with and a hover again when they change at rest, and the
  macOS shell's press reads ⌥ and ⌃, which it dropped, so ⌥ and a press now adds a caret in a macOS window
  ([#1084](https://github.com/eQuantic/equantic-ui/issues/1084)). Proposed and archived through OpenSpec
  (`openspec/specs/code-navigation`, `openspec/specs/code-editor`).
- **2026-10-27 · The development overlay speaks only C#**: a frame of the app is its C#, and a frame
  inside the SDK is named as the SDK's, by its own C# file and line where eqc transpiled it into the
  runtime and by the runtime's module elsewhere. No frame reaches a developer at a JavaScript position,
  while the maps load or after one fails. The served runtime gained the map that makes it possible: the
  Server's build writes it with the bundle and eqc composes it (`eqc compose-map`) with the map now
  committed beside each transpiled module, naming the sources from `src/` with no text; the Server
  embeds it and answers it at `/_equantic/runtime.js.map` in Development alone. An error raised inside
  the SDK says the fault is the SDK's, names the app's call to check when there is one, and hands over a
  report to copy, with the SDK's version the configuration now carries in Development. The title is
  Unhandled Runtime Error, where every error read Build Error, and the browser's ResizeObserver loop
  notice opens nothing. The served runtime grew 1 257 bytes gzipped (to 300 401), inside its budget
  ([#1108](https://github.com/eQuantic/equantic-ui/issues/1108)). Proposed and archived through
  OpenSpec (`openspec/specs/dev-error-overlay`).
- **2026-10-27 · Windows draws a shipped family from the file of its weight, as the other targets do**: a task
  under #1038 ([#1099](https://github.com/eQuantic/equantic-ui/issues/1099)). The Windows shell handed DirectWrite
  every file of a family in one collection and asked for the family by name and weight, so DirectWrite decided by
  what it reads in the files, where every other target follows the family's catalog. Measured on the Windows
  runner, the case #1099 expected does not occur: DirectWrite tells Inter's Thin and ExtraLight apart, whose files
  both declare 250. Two others did: a file the catalog weighs at 700 that declares 400 drew with a bold
  DirectWrite simulates, and a family the theme names otherwise than its file fell back. Each shipped file is a
  collection of its own now, text is set from the collection of the file `ShippedFaces.FileFor` chooses, under
  the theme's name when the file carries it, and a static file the catalog holds at the weight asked, or weighs
  bold, is asked for at the weight DirectWrite reads in it. Proved on the Windows runner three ways: the change,
  the shell as it was and the change without the catalog's weight. Proposed and archived through OpenSpec
  (`typography`, `font-faces`).
- **2026-10-29 · A concrete lookup answers its indexer and Contains by its keys**: a bug under #849
  ([#1168](https://github.com/eQuantic/equantic-ui/issues/1168)), found reviewing #1145. A receiver typed as the
  concrete `Lookup<TKey, TElement>`, the class `ToLookup` builds, reached by a cast, an `as` or a type pattern, was
  not the lookup eqc knew: its `Contains(key)` was an element search among the groups, false for every key, and its
  indexer an array's, which threw. `LookupStrategy` claims the class beside `ILookup<TKey, TElement>`, so both
  members search the groups by the key type's equality as the interface does. `ContainsStrategy` takes a
  `System.Linq` `Contains` only when it is an extension, LINQ's own, so a lookup's `Contains` no strategy claims is
  EQ2004 at build rather than a quiet `false`. Proposed and archived through OpenSpec (`transpiler-sequences`).
- **2026-10-29 · A list adds and inserts a range of any size, as .NET's does**: a bug under #849
  ([#1060](https://github.com/eQuantic/equantic-ui/issues/1060)). eqc lowered `AddRange` to `push(...items)` and
  `InsertRange` to `splice(index, 0, ...items)`, which hand every element to one call as its arguments, and an
  engine caps those by its stack: measured with a spread into `push`, about 638,000 in JavaScriptCore (Safari's
  engine, and the embedded Bun) and 124,000 in V8, so a million elements threw a RangeError in every browser. The
  same spread threw a TypeError for a null collection, added a string's code points, inserted at an index .NET
  refuses, and put a named collection in the index's place. The runtime adds and inserts one element at a time
  now (`$eq.collections.addRange`, `insertRange`), copying the collection as `new List<T>(collection)` copies it,
  which also asks a sorted set's view its count as .NET does, and eqc calls them for the bound overload with each
  argument in its parameter. With no model, `Max` and `Min` fold the values instead of spreading them. Measured at
  a million, `Concat`, `ToList`, `new List<T>(items)`, `..items`, `RemoveAll` and a bound `Max` were already
  bounded. Proposed and archived through OpenSpec (`transpiler-bcl`, `runtime-collections`).
- **2026-10-29 · A lookup's Contains asks for a group of that key**: a bug under #849
  ([#1145](https://github.com/eQuantic/equantic-ui/issues/1145)). `ILookup<TKey, TElement>.Contains(key)` lowered
  as a collection's `Contains`, `$eq.collections.contains(l, key, 'item')`, which looked for an element equal to
  the key among the groups `ToLookup` builds, so it answered false for every key. eqc answers it now from the
  lookup's own groups, with the search its indexer already made: `some` where the indexer runs `find`, by the key
  type's equality, so a record, a decimal and a date are found by value, a NaN equal to itself, a class by its own
  `Equals` and a null key like any other, the key evaluated once. The lookup's two members are one strategy,
  `LookupStrategy`, which replaces `LookupIndexerStrategy` in the compiler's surface, and the indexer's output
  does not change. Proposed and archived through OpenSpec (`transpiler-sequences`).
- **2026-10-29 · A module numbers its own temporaries, whatever the build emitted before it**: a bug under #849
  ([#1138](https://github.com/eQuantic/equantic-ui/issues/1138)). The emitter reset its converter before a
  component's module and never before a plain class's or a static helper's, so those numbered their temporaries
  after the module written before them (`SheetController` began at `$n88`), kept every earlier module's trees in
  the node cache, and an edit to one class renumbered every twin written after it, which is how two open pull
  requests conflicted in twins neither touched. Every module now starts in one place, `BeginModule`, from a reset
  converter with its own model and class, and the record emitter's module resets the converter it is handed.
  Proved by a plain class, a static helper and a record emitted after one that binds two temporaries, which fail
  against `main` (`$n2`) and match their module emitted alone; nine twins regenerate, by the names of their
  temporaries alone. Proposed and archived through OpenSpec (`transpiler-names`).
- **2026-10-29 · A pattern reads its input once, a member's getter included**: a bug under #849
  ([#1149](https://github.com/eQuantic/equantic-ui/issues/1149)). An `is` pattern settled single evaluation
  of its input with a rule of its own: a call was bound in an arrow, and a path of names (`c.Value`,
  `this.value`) was read again at every mention, where a property's getter runs each time. Measured with a
  getter that counts its reads, `c.Value is 2 or 1` answered 21 where .NET answers 11, through every shape
  of pattern and the binary type test, and `f() is var _` never called `f`. The test is now a
  `JsExpr.Template` over the input, so the writer binds it once wherever the test reads it twice, as for
  every other translation, and the writer reads a template's holes in its code only, a string spelling
  `{0}` left as it is. A member read inside the pattern is still read once per mention, which #1150
  follows. Proposed and archived through OpenSpec (`transpiler-expressions`).
- **2026-10-29 · A property pattern reads its member as a member access reads it**: a bug under #849
  ([#1147](https://github.com/eQuantic/equantic-ui/issues/1147)), with the fence half of the same rule under #845
  ([#920](https://github.com/eQuantic/equantic-ui/issues/920)). `PatternConverter` named a pattern's member with a
  table of its own, where a member access goes through the member-access strategies, and the type of the value
  read from was handed down from the subject alone. A nested pattern had none, so `{ Roles: { Count: 1 } }` over a
  set and `{ Inner: { Count: 2 } }` over an app's record counted an array's `length`, in a positional part and a
  list's element too; a tuple's `Item1` was read as a field; a dictionary's `Keys` as a member the Map has not; and
  `list is { Capacity: 8 }` was written with no diagnostic. Each was false in the browser where .NET said true. A
  pattern's read is now a member access on a placeholder that stands for the value, handed to the converter, with
  the type the bound pattern narrows to at every depth, so every strategy and fence of a member access holds for
  it, and EQ2004 refuses what the browser cannot read. `PatternConverter.BuildCondition` and `CollectBindings`
  lose their `accessType` parameter. Proposed and archived through OpenSpec (`transpiler-expressions`).
- **2026-10-29 · A [ServerOnly] method is known by its symbol, so an alias or a partial definition keeps it out of every twin**:
  a bug under #849 ([#1140](https://github.com/eQuantic/equantic-ui/issues/1140)). Whether a method stays on the
  server was read off its own attribute lists by name, and two spellings C# accepts carry the attribute where those
  lists do not show it: an alias of `ServerOnlyAttribute`, and the defining half of a partial method, whose
  attributes C# merges with the implementing half's. Measured on main for a class, a static class, a record, a
  struct, a static class nested in a component and a component, built as eqc builds an app and compiled on its own:
  each wrote the method into its twin with its body, named the app type the body constructs, and failed the build
  with EQ2112 and EQ2103; the EQ1007 guard refused such a method beside its overload. The rule asks the method's
  symbol now wherever a model holds its tree, and every reader hands it its model: the parser, the emitters, method
  lowering, the import and refusal scans and the overload guard. A member that writes no attribute and is no
  partial method binds nothing. The same proof found a record that takes a `[ServerOnly]` interface default
  refused with EQ1008, however the attribute was spelled, where a class left the default out, and Copilot's review
  found a private helper only such a default calls crossing with it (EQ2112) and the EQ1007 guard counting the
  default: the shared discovery of defaults leaves a server-only one out now, before its helpers are collected. Proposed and archived through OpenSpec (`client-boundary`).
- **2026-10-29 · Every member of a type holds a name of its own on its twin, whatever kind it is**: a bug under
  #849 ([#1146](https://github.com/eQuantic/equantic-ui/issues/1146)). EQ1007 refused two methods of one name and
  a record's state beside a member of its name; every other pair that lowered to one key of the twin passed the
  build, and the browser kept one of them. Measured on every emitter: a static field beside a static property or
  method of its name, which took its place when the class was defined, a component's field beside its property,
  whose getter it hid, a property beside a method, an event beside either, an extension block's property or
  indexer beside a method, two `operator +` of one type, a conversion beside `FromInt`, and members on names the
  twin writes itself (`With(int)` on a record, `ToString(string)`, `Constructor()`, `static Prototype`). A new pass
  puts every member on the key the emitters write it under and refuses the second, keeping what the twin holds as
  one member (a moved field, a property's accessors, an override of `Equals(object)`, `GetHashCode()` or
  `ToString()`). The record emitter now writes such an override in place of its own and nothing else there, and a
  `[ServerOnly]` override, which is no member of the twin, leaves the twin's own in place: a server-only
  `GetHashCode()` had left a record no hash at all, so two equal records hashed apart. A component's twin
  holds every parameter of its primary constructor, read or not, unless it only initializes the member of
  its name, and is asked the runtime's names as any value is, and a static class nested in a component is
  checked once, as the module it is, so a `[ServerOnly]` one is checked nowhere. Every
  SDK source the runtime embeds, every sample and every template transpile with it, refused nowhere. Proposed and
  archived through OpenSpec (`transpiler-names`).
- **2026-10-29 · An empty collection expression builds the collection its target names**: a bug under #849
  ([#1144](https://github.com/eQuantic/equantic-ui/issues/1144)). `Dictionary<string, int> ids = [];`, the form
  the IDE suggests for `new()`, went out as a JavaScript array, and so did a sorted dictionary, a sorted list, a
  queue, a stack and a linked list started with `[]` or `[with(…)]`: a dictionary's first write threw and its
  count was null, a queue had no `enqueue`. eqc builds each one as `new()` builds it now, with the capacity
  `with(…)` hands the constructor, and refuses with EQ1004 an element only an `Add` of the app's own could add.
  It was found measuring a report that a `Dictionary<string, T>` lowers to a plain object, whose `__proto__` key
  goes to the prototype's setter: since #443 every dictionary is the runtime's class, held by a `Map`, and
  conformance tests now pin `__proto__`, `constructor`, `toString`, `hasOwnProperty` and `valueOf` through every
  construction form and through the code diff engine. A lookup's `Contains`, wrong for every key, was found on
  the way and filed as #1145. Proposed and archived through OpenSpec (`runtime-dictionaries`,
  `runtime-collections`).
- **2026-10-29 · Every component's configuration reaches its kept instance, and a test hands each one a second
  configuration to prove it**: a task under #160 ([#1142](https://github.com/eQuantic/equantic-ui/issues/1142)).
  A `StatefulComponent` learns what its parent hands it on a rebuild only through its hand-written `AdoptConfig`,
  and nothing checked the list: `CodeEditor` shipped three settings outside it (#1008), and every test passed
  until one handed a second configuration. `AdoptConfigCoverageTests` now does that to every concrete
  `StatefulComponent` beside it, one public `set` or `init` property and one constructor argument at a time, and
  fails naming what the kept instance does not carry; a baseline that only shrinks names what is read once on
  purpose (`CodeEditor.InitialCode`, an `Accordion`'s `openIndex`). Its first run found ten components dropping
  inputs: `Disabled` in `DatePicker`, `DateTimePicker`, `TimePicker`, `Select` and `TextInput`, three more
  `TextInput` settings, `ListView`'s `Overscan`, `Width` and `Height`, `Menu.Placement`, `Accordion.Multiple`,
  `Calendar.Label`, and `CookieConsent`, which had no override at all. Each is carried now: an `init` setting
  is backed by a field the override writes, and `CookieConsent` keeps the fresh instance whole. eqc wrote such
  a field of `SizeValue` as `= undefined`, which `tsc` refuses, where it leaves a property of one alone; it
  leaves the field alone too now. Proved both ways by removing a line from an override, and the emitter's fix
  against the emitter as it was. Proposed and archived through OpenSpec (`element-tree`, `transpiler-classes`).
- **2026-10-29 · Every spelling of a char literal is measured on both sides**: a task under #849
  ([#1165](https://github.com/eQuantic/equantic-ui/issues/1165)). #527 made a char literal cross from its
  value where it had crossed as its C# token text, and its cases left out two spellings JavaScript reads
  otherwise when handed the token: measured in the embedded Bun and in Node, `'\x007'` is two characters
  and `'\x0041'` three. The conformance suite now runs every spelling of a char on both sides, one case
  each, `'\a'`, `'\e'`, `'\x7'`, `'\x007'`, `'\x0041'`, `'\0'`, a space and a letter, and the five
  JavaScript reads otherwise fail on the token-text arm, each on its own. The translation did not change.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-expressions`).
- **2026-10-29 · An explicit interface implementation holds its member's name once**: a bug under #849
  ([#1139](https://github.com/eQuantic/equantic-ui/issues/1139)). eqc wrote every explicit implementation under
  the name of the member it implements, and the overload check left them out on purpose, so two of one name
  were both written and the browser kept the last: `IFoo.Run()` and `IBar.Run()` both answered as `IBar`'s, one
  handing off to the other, written last, called itself until the stack overflowed, and so did an explicit
  property reading the type's own. One that hands back what the member holding its name answers, its parameters
  passed through, is not written now, so that member answers through each interface, and a method of the type's
  own it hands off to keeps its name instead of being refused for answering another interface. What the twin
  would still hold twice along its chain, two explicit implementations with answers of their own, one beside a
  property, an event or an override of its name, or one on the name of a base's member, is refused with EQ1007,
  naming the interfaces. A component's parser dropped a method beside an explicit implementation of its name,
  taking it for an overload, and keeps it now. Routing a call through one interface to a name of its own would
  need every type implementing that interface to answer it, so it was not done. Proved against main both ways:
  20 of the first 23 compiler tests and the conformance test fail there, the conformance test by a refusal and,
  with that case set aside, by a module that never finished. Proposed and archived through OpenSpec
  (`transpiler-interfaces`).
- **2026-10-29 · The code editor's notes are built by one builder, and a builder is no component**: the
  hover card and the signature panel each built the same note over the code, and the panel copied the
  card's frame, measuring and placement, whose members had been widened to `internal` only so it could.
  `CodeNoteBuilder` owns them now: the two faces and their line heights, the width of the longest line
  rounded up to a whole pixel and capped at 80 columns and the view (the pixel a copy forgets, and a
  browser's layout then cuts the line with an ellipsis), the parts stacked with their height, the frame,
  and where a note stands over the line, on the side another note leaves free. The card, the not-found
  message and the panel build through it, and a third note (the find widget, code actions) will too.
  Nothing a person sees changed: the goldens `code-problems-*` and `code-signature-*` match byte for byte
  ([#1141](https://github.com/eQuantic/equantic-ui/issues/1141)). The builder met two transpiler bugs on
  the way. eqc took a class declaring `Build` for a component even where the compilation said it derived
  from nothing but `object`, and wrote its twin over `StatelessComponent`; the parser and the dependency
  resolver now ask the chain of bases wherever the compilation binds it, and a method's name only where a
  base does not bind ([#1164](https://github.com/eQuantic/equantic-ui/issues/1164)). And a plain class's
  member of a struct with no zero of its own started as a bare `undefined`, which the runtime's strict
  build refused; it is said to be one, `undefined!`, as a reference's `null!` already was
  ([#1169](https://github.com/eQuantic/equantic-ui/issues/1169)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-10-29 · A bounded code editor's code fills its viewport by layout, and a short file never scrolls**: a
  bug under #419 ([#1143](https://github.com/eQuantic/equantic-ui/issues/1143)). The code was as tall as the height
  the vertical scroll view reported (#599), and on the web the sideways scroll view's scrollbar stood under it
  wherever scrollbars take space: measured in Chromium with 17px scrollbars, a two-line file with a long line in a
  pane 300 tall was 317 tall and scrolled by 17. The number also lagged a frame (the first frame drew the code as
  tall as the file, and a pane that shrank ran the code past it), and an editor with no line numbers cut a long
  file at its pane's bottom with nothing to scroll. `ScrollView.FillViewport` says the content is never smaller
  than the viewport, decided by layout on both targets: a flex line over the scroller's content box on the web,
  which leaves the scrollbar out, and a second measure at the viewport's size on Photon, where a stretched
  scroll view now takes the stretched size. Both of the editor's scroll views fill, its row of gutter and code is
  always there and stretches, and `CodeBlock.MinHeight` goes. Proved by Photon layout and component tests, the
  lowering specs and a parity case, each failing first, and in Chromium on the dashboard's `/code` page with
  scrollbars that take space. Proposed and archived through OpenSpec (`scrolling`, `code-editor`).
- **2026-10-29 · The VS Code extension's packaging tooling moves past sixteen advisories**: a task under #306
  ([#1178](https://github.com/eQuantic/equantic-ui/issues/1178)). Dependabot reported seventeen open advisories
  against the extension's lockfile, all in the tooling that packages it (`@vscode/vsce` and what it pulls), none
  in the `.vsix`, which carries no `node_modules`. Sixteen closed inside the declared ranges: `undici` 7.30.1,
  `markdown-it` 14.3.3, `fast-uri` 3.1.9 (its override's floor raised to the patched version) and
  `brace-expansion` 5.0.12, and no other package moved. Proved by the job that reads the lock, `npm ci` and
  `npm run package`, whose check spawns the packaged design host. The seventeenth, `@azure/msal-node`, waits on an
  `@azure/identity` that accepts MSAL 7 (#1179).
- **2026-10-30 · A fence holds at every spelling, and for what the runtime calls itself**: a Server Action
  is known by its symbol, so an alias of the attribute or a partial method crosses as its stub and never
  with its body ([#1148](https://github.com/eQuantic/equantic-ui/issues/1148)). A `[ServerOnly]` override of
  `ToString`, `Equals(object)` or `GetHashCode` on a type that crosses fails the build with EQ2010 where it
  is declared, since the runtime calls those on its own and the browser printed what .NET would not
  ([#943](https://github.com/eQuantic/equantic-ui/issues/943)), which inverts what #1146 pinned for a
  record. A type test or `as` of a package's type fails with EQ2004, where it was a null check true for any
  value ([#951](https://github.com/eQuantic/equantic-ui/issues/951)), and a refused call on a keyword is
  told once ([#953](https://github.com/eQuantic/equantic-ui/issues/953)). Proposed and archived through
  OpenSpec (`openspec/specs/server-actions`, `openspec/specs/client-boundary`).
- **2026-10-30 · A gesture reads the space its surface was laid out in**: two Bugs under #166
  ([#702](https://github.com/eQuantic/equantic-ui/issues/702), [#734](https://github.com/eQuantic/equantic-ui/issues/734)).
  A surface under a transform took the pointer where it was drawn and then measured the gesture on the screen. On
  Photon a 40dp drag at 2× stored 40dp and was drawn 80 away, a track turned a quarter heard nothing along itself,
  and a pan wrote screen distances into the scroll offset and the fling. A captured gesture now reads every point
  through the inverse the press found, held until the release. On the web a normalized drag divided by a rect that
  includes the surface's own scale while its rest is a percentage of the untransformed box, so a surface at
  `scale(.5)` jumped back 11px from a 14px move (Chrome 152: 400, 389, 415); it stays under the finger now (400, 414,
  440). Proposed and archived through OpenSpec (`transformed-surfaces`, `gestures`).
- **2026-10-30 · A position in a sequence is read once and checked as .NET checks it**: bugs under #849
  ([#394](https://github.com/eQuantic/equantic-ui/issues/394),
  [#1160](https://github.com/eQuantic/equantic-ui/issues/1160)). `a[^n]` over an array, a list or a string was
  text that named its receiver twice, so `Get()[^1]` and every write through it called `Get` twice, and a
  deconstruction's target was refused; it is a place now, read and written through the subscript with the receiver
  evaluated once, the offset, then the length. The issue's other worry, an offset spliced bare, did not hold when
  measured: `a[^(i + 1)]` already answered right, since the parentheses its author wrote survive the text. Review found that the place's template broke two neighbours: an `out` target was assigned through its read, and an
  `await` beside a bound receiver landed in a synchronous arrow, which the template writer now makes async and awaits,
  the guard of a null-conditional assignment too. An `out` target after code that runs is refused (EQ1004), and a `ref`
  target's receiver still runs twice (#1190). A list's `Insert`, `RemoveAt`, `RemoveRange` and `GetRange` placed a
  named argument by its position in the call and clamped a position .NET refuses (`Insert(5, 9)` on a list of one
  appended); they take each argument in its parameter's place and check it in .NET's words through the runtime's
  `utils/list.ts`. Proved by the conformance suite on both sides, failing before. Proposed and archived through
  OpenSpec (`transpiler-expressions`, `transpiler-bcl`).
- **2026-10-30 · A stack's layer keeps what it carries on the web**: two Bugs under #166
  ([#698](https://github.com/eQuantic/equantic-ui/issues/698), [#940](https://github.com/eQuantic/equantic-ui/issues/940)).
  Every cell of a `Stack` was written `min-width: 0; min-height: 0`, which keeps a scroller's content from swelling
  the stack and also took a fixed layer out of the stack's own minimum, so a row squeezed a hugging stack to 0 while
  its content overflowed at the same edge (the spreadsheet's row-number strip beside its grid, 44 on Photon). A cell
  is capped now only where Photon caps the layer: on an axis it fills, on one a scroller hugs, and on both when it
  holds a scroller further down. And the anchor a
  stack builds for a `Positioned` never passed through the funnel, so its key, its bookmark and its origin were
  dropped by both producers and a link to it led nowhere; the anchor carries them. Measured on the web realizer's
  own HTML in Chrome 152, 0 before and 44 after, with the scrollers still capped at 482, and on the dashboard's code
  editor at 700 wide. Proposed and archived through OpenSpec (`layout`).
- **2026-10-30 · A Server Action runs in the culture of its page, and a switch asks for no catalog the build
  did not write**: the actions endpoint has no culture segment, so a Portuguese page with an English
  browser got its handler's answer in English
  ([#580](https://github.com/eQuantic/equantic-ui/issues/580)). Every call now names the page's culture in
  the query keys ASP.NET's own `QueryStringRequestCultureProvider` reads ahead of the cookie, so the app's
  `UseRequestLocalization` applies and checks it, with no transport of the SDK's. Switching to an app's
  neutral language asked for `en.json`, a 404, on the way to `neutral.json`
  ([#825](https://github.com/eQuantic/equantic-ui/issues/825)): the page now names the catalogs the build
  wrote, and the walk asks only for those. Proposed and archived through OpenSpec
  (`openspec/specs/server-actions`, `openspec/specs/page-culture`).
- **2026-10-30 · Photon resolves a flex line as CSS does**: four Bugs under #166
  ([#693](https://github.com/eQuantic/equantic-ui/issues/693), [#728](https://github.com/eQuantic/equantic-ui/issues/728),
  [#744](https://github.com/eQuantic/equantic-ui/issues/744), [#747](https://github.com/eQuantic/equantic-ui/issues/747)).
  Photon's single-line pass shared a whole row by weight and never started a weighted Flexible from its basis
  (720 | 720 where Chrome gives 990 | 450), its wrapping pass broke a weighted Flexible without a basis at its
  child's natural size (two lines where Chrome shares one), a column took nothing back from an overflow (a zero
  weight 240 past its column's end), and a row that stretches asked a hand-kept list whether a cross size was
  explicit, which stretched a fixed Stack, Canvas, CameraPreview or ScrollView. Every item now starts from its flex
  base size and only the leftover is shared, weights under one sharing only that fraction, which also makes a
  weight animated to zero glide onto its basis instead of snapping there; a column gives its Flexibles' height
  back, and what fills it shares the overflow, so two Fill siblings in a column are 150 | 150 where `SizeKind.Fill`
  documented the second past the end; and one classifier, `DeclaredSizeKind`, answers both axes, asked of what a
  child measured to, through a component to what it built. Measured on the web realizer's own HTML in Chrome 152 and proved both ways on
  Photon. Proposed and archived through OpenSpec (`flex-layout`).
- **2026-10-30 · The embedded bun is unpacked into the user's cache, under its zip's SHA-256**: every place
  that ran the bun unpacked it beside its zip, and only when no binary was there. From packages that was
  the NuGet package cache, so an app's first build failed against a cache restored read-only, baked into
  an image or shared on a volume ([#364](https://github.com/eQuantic/equantic-ui/issues/364)), and in a
  source tree a worktree went on running bun 1.3.14 after its zip moved to 1.4.3, bundling every module
  with it and failing two cell-width cases nothing else failed
  ([#932](https://github.com/eQuantic/equantic-ui/issues/932)). One owner, `ProgramArchive` behind the task
  `UnpackProgram`, now unpacks it into the user's cache in a folder named by the zip's SHA-256 that
  appears whole in one rename, for the SDK, the Server's bundle, the Runtime's tests and the conformance
  harness alike, and CI builds the web template against a read-only package cache restored from the
  packages it just packed. Proposed and archived through OpenSpec (`openspec/specs/build-programs`).
- **2026-10-31 · A number narrowed to an integer answers .NET's value**: bugs under #849
  ([#401](https://github.com/eQuantic/equantic-ui/issues/401),
  [#1015](https://github.com/eQuantic/equantic-ui/issues/1015)). `Convert.ToInt32` and its siblings of anything
  but text were `$eq.math.round`, with no range, no BigInt, a decimal handed back and a char read as a number;
  they go by the overload C# bound now, through the runtime's `utils/number-convert.ts`, in .NET's words, and an
  `object` is read by what it holds when the call runs. An explicit cast of a double or a float wrapped where
  .NET 9 and later saturate; it saturates now. The issue asked for every width to saturate at its own ends and
  the measurement said otherwise: a width under `int` takes the low bits of the saturated `int`, so `(byte)300.0`
  is 44 and `(byte)1e12` is 255. A constant the compiler folds is its own case: `unchecked((int)1e12)` is 0. Proved by the conformance suite on both sides: 56 of the first 65 cases fail on
  main. Proposed and archived through OpenSpec (`transpiler-bcl`, `transpiler-expressions`).
- **2026-11-03 · A drawing's shapes are inputs**: [#674](https://github.com/eQuantic/equantic-ui/issues/674), under
  Feature #194. A `VectorShape` with `OnPressed` is pressed where its path is painted, by its fill rule, reached by
  Tab, pressed by Enter and Space, announced as a button by its `Label` with `Selected` as its state, and painted
  in its `Hover` (fill, stroke, opacity) under the pointer; the keyboard's focus strokes its outline. On the web
  each one is a `path` with a button's role and `pointer-events: visibleFill`, the same tree from the server and
  the client; on Photon a hit region tests the path by its winding number under a part id of the drawing's
  position, so the press, the focus, the semantics and an activation name the same shape. The dashboard sample
  shows it at `/map`. Proposed and archived through OpenSpec (`drawing-inputs`).
- **2026-11-03 · An implicit conversion is applied whole, and a native integer is 64 bits**: bugs under #849
  ([#649](https://github.com/eQuantic/equantic-ui/issues/649),
  [#911](https://github.com/eQuantic/equantic-ui/issues/911),
  [#970](https://github.com/eQuantic/equantic-ui/issues/970)). A user-defined conversion and the standard one beside
  it are two conversions on one node of the bound tree, and `ValueFlow` applied only the one around the node, so
  `long l = new Count(5)` kept a number; it applies each now, inner first, and asks the pair of types for the
  standard conversions a tuple's element has no tree to show. A tuple converted to wider elements passed its array
  through; each element converts now. An `nint` was a number or a BigInt by where it came from; it is a BigInt,
  64 bits wide as on every target the SDK ships to, so an array it sizes, or a `long` sizes, takes its number, and a
  `ulong`'s math and bit members answer as a `long`'s do. Proved by the conformance suite on both sides. Proposed and
  archived through OpenSpec (`transpiler-expressions`).
- **2026-11-04 · A page uploads files: `IUploads`, `Upload` and `FileUpload`**: the third and last slice of
  #1212 ([#1215](https://github.com/eQuantic/equantic-ui/issues/1215)). A page held the files a person chose and
  had no C# way to send them to the endpoint slice B mapped. `IUploads.Start(file, policy)` answers an `Upload`
  with its state, progress, error and result, `Pause`, `Resume`, `Cancel` and an `IDisposable` subscription; the
  browser realizes it over a small tus client of the runtime's own, in parts of 8 MB with progress inside each,
  a failed part sent again from the server's offset after a growing pause, and a page reloaded halfway going on
  with the same file from an address kept in `localStorage`. `UploadPolicy.Accepts` and `RefusalOf` are now the
  one rule the page asks before it sends and the server asks again, in the same words. `FileUpload` is the drop
  area, the button and a row per file, its strings in every culture the SDK ships, enabled only once mounted
  because hydration keeps the server's disabled markup (measured on the sample). Proved by vitest against an
  in-memory tus server and over the transpiled component, the conformance suite for the policy's rule, and a
  Playwright spec that sends a file of three parts through the sample's real server and checks the SHA-256 its
  Server Action read. The served runtime grows by about 4.8 KB gzipped. Proposed through OpenSpec
  (`file-uploads`).
- **2026-11-04 · A person chooses files on the web, by a picker or by dropping them**: a task under #1212
  ([#1213](https://github.com/eQuantic/equantic-ui/issues/1213)), the first slice of uploading files. The vocabulary
  gains `PickedFile`, a file a person chose with its name, MIME type, size and content and never a path, which a
  browser does not give and a phone answers otherwise; `IFilePicker`, the portable way to ask a person for files,
  realized in the browser through the file input the photo library already opened, which both now share; and
  `DropTarget`, a layout-transparent area that hands over the files dropped on it and says when files are carried
  over it. The web realizer declares the four drag events and the runtime answers them, keeping the set of
  elements a drag entered on the area's element, because a counter drifted when the "over" report re-rendered
  the area; once a page has shown a drop area, a file let go outside every area is refused instead of opened over
  the page. `FileFilter` gained its runtime twin. Photon renders a drop area's child and takes nothing, a door
  #1216 closes for the desktop shells, and D15 (#782) for the phones. Proposed and archived through OpenSpec
  (`file-picking`).
- **2026-11-04 · The server receives files in resumable parts and hands them to a Server Action**: the second
  slice of #1212 ([#1214](https://github.com/eQuantic/equantic-ui/issues/1214)). A Server Action took JSON of at
  most 1 MB, so a file of real size had no way to reach the app's server. An app now declares an `UploadPolicy`
  once, in C# its pages and its server both read (a name, the formats as `FileFilter`s, the largest size), and
  `UseUploads(u => u.Accept(policy))` on `AddUI` maps `/api/_equantic/uploads`, which speaks tus through
  `tusdotnet` with no tus type public. A creation the policy does not accept is refused with a reason (400, 401,
  413, 415, 429); an upload belongs to the signed-in person or else to the browser, by a strictly necessary
  cookie, and only its owner continues, inspects, deletes or receives it, after a restart too; `EQuantic:Uploads`
  sets the folder, the unfinished uploads allowed and the expiry, past which a hosted service removes an upload
  finished or not, since `tusdotnet`'s own expiry removes only the unfinished (measured). A Server Action takes
  an `UploadedFile`, bound from its id alone for its owner once complete, and streams it with `OpenRead`, which
  the build refuses in client code. Proved by real tus requests through the real endpoint, each owner, limit and
  sweep rule failing with its check taken out, and by the conformance suite for the three runtime twins.
  Proposed through OpenSpec (`file-uploads`).
- **2026-11-05 · 0.2.0-preview.66 released** from `0b00fc32`: a page that takes files with no
  JavaScript, in parts that survive a dropped connection, read by a Server Action as a stream (#1212),
  a theme that ships its own faces in nine weights and Google Fonts fetched by the build, the
  spreadsheet on the two-axis viewport selecting and editing as Excel does, and the code editor's
  folding, navigation, snippets and every caret, 53 pull requests in all. It is the first release
  through nuget.org's trusted publishing (#1224): the tag's run met an expired key on all 52
  packages, `Publish a release` pushed 49 of them from that run's artifact once the policies were in
  place, and the last three once the eQuantic organization co-owned them as it owns the rest. An app
  outside the repository restored the packages it uses cold from nuget.org and took a 20 × 30 × 40 mm
  STL through its upload page end to end
  *([v0.2.0-preview.66](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.66))*.
- **2026-11-05 · A release reaches nuget.org with no key that expires**: the tag run of
  `0.2.0-preview.66` passed every job and then met nuget.org's 403 for an expired key on all 52
  packages, since nuget.org now caps a key's life at weeks. Both workflows that publish log in
  through nuget.org's trusted publishing instead, in the `nuget` environment, with a key that lives
  an hour, and `scripts/check-publish-packages.sh` fails a pull request that brings a stored key
  back ([#1224](https://github.com/eQuantic/equantic-ui/issues/1224)). Proposed and archived
  through OpenSpec (`openspec/specs/release-publishing`).
- **2026-11-05 · A wiki snippet implements an SDK interface as the interface is**: the DesignSystem
  page's "The document is the theme's" went on writing `public string? TextFamily => "…"` in all five
  languages after `TextFamily` became a `FontFamily?` in 0.2.0-preview.66, because the snippet was
  never transcribed into `WikiClaimsCompile`, the only thing that compiled the wiki. The page writes a
  `FontFamily` now, and `WikiImplementationsTests` compiles every C# block of every page and language
  against the SDK's assemblies and compares each member a type writes over an SDK interface with the
  interface's own, 160 members in 40 pages, with no transcription. It failed on the wiki's master
  naming the five copies and their lines. `eQuantic.UI.Web.Tests` references `eQuantic.UI.Server`,
  without which 35 snippets over the server's contracts went unread, and an SDK interface the guard
  cannot resolve fails it ([#1226](https://github.com/eQuantic/equantic-ui/issues/1226)). Proposed and
  archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-06 · An embedded document is handed what its page may use**: a `WebFrame` could loosen
  its isolation (script, origin, forms, new windows) and hand the document nothing of its page's, so
  a payment provider's checkout framed by myartwork3d offered the card and never Apple Pay or Google
  Pay, which a browser refuses a cross-origin frame without `allow="payment"`. `WebSandbox` names
  `Payment`, `Camera`, `Microphone`, `Location`, `Fullscreen`, `CopyToClipboard` and `Passkeys`, and
  both halves of the web target write them into the iframe's `allow`, pinned against one fixture the
  server's half writes and the browser's reads. The wiki's Components page documents `WebFrame` in
  all five languages ([#1228](https://github.com/eQuantic/equantic-ui/issues/1228)). Proposed and
  archived through OpenSpec (`openspec/specs/embedded-documents`, a new spec).
- **2026-11-06 · A Portuguese app outside Brazil reads the SDK in Portuguese**: the SDK's strings had
  catalogs for English, `es` and `pt-BR`, and .NET walks `pt-PT`, `pt-AO` and every Portuguese
  culture but Brazil's through `pt`, never through `pt-BR`, so an app in `pt-PT` read every built-in
  text of the components in English ("Choose files" on myartwork3d's upload page). The SDK ships a
  neutral `pt` catalog in European Portuguese, all 98 keys, which a build writes as `strings/pt.json`
  and the server and the browser reach by the walk they already did. `SdkStringsLocalizationTests`
  fails on a catalog that lacks a key, carries one the neutral catalog does not or differs in a
  placeholder ([#1221](https://github.com/eQuantic/equantic-ui/issues/1221)). Proposed and archived
  through OpenSpec (`openspec/specs/sdk-strings`, a new spec).
- **2026-10-29 · The runtime's test tooling moves past eleven advisories**: a task under #306
  ([#1177](https://github.com/eQuantic/equantic-ui/issues/1177)). Dependabot reported eleven open advisories
  against the runtime's lockfile, all in the tooling that proves it: `happy-dom` (to 21.0.4, a major whose one break
  disables CSS and iframe loading by default), `vite` (6.4.5), `vitest` and `@vitest/mocker` (4.1.12),
  `source-map-js` (1.2.2) and `brace-expansion` (1.1.21 and 5.0.12). None reaches what ships: the served
  `runtime.js` imports no npm package, and it came out byte-identical. `bun.lock`, which `TestRuntime` installs
  from, moved by `--lockfile-only` and in place, because a fresh resolution moved some sixty packages and gave
  vitest a vite 8 of its own. `package-lock.json`, which Dependabot reads, records the same 233 versions; that
  two lockfiles exist at all is #1180. happy-dom 21 brought `Element.animate`, and with it a `cancel()` that
  leaves its rejected finished promise unhandled where Web Animations marks it handled: the table glides failed
  the run with rejections no browser raises, and the test environment restores the standard (`setupFiles`).
- **2026-10-30 · A host with no project's compilation reads one rule, and fails the build where the browser
  failed**: a member an app's exception class declares has no module in a snippet compiled on its own, and now
  fails its build with EQ2010, where `Failure.Count++` named a class nothing wrote
  ([#754](https://github.com/eQuantic/equantic-ui/issues/754)). The parser and the dependency scan read one rule
  for what a component is, `ComponentRule`, and a plain class imports a `[RuntimeProvided]` helper through the scan
  as a component does ([#1170](https://github.com/eQuantic/equantic-ui/issues/1170)). Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-exceptions`, `openspec/specs/module-imports`).
- **2026-11-06 · 0.2.0-preview.67 released** from `004630d3`: an embedded document handed what its page
  may use, so a payment provider's checkout offers the device's wallet (#1228), an app in European
  Portuguese reading the SDK's components in Portuguese (#1221), a wiki snippet held to the SDK
  interface it implements (#1226), and releases through trusted publishing (#1224), with the release's
  own issue (#1231). Nothing breaks: seven members were appended to `WebSandbox`. The tag's first run
  had its `build-packages` cancelled before anything was pushed, and the run of its failed jobs again
  pushed all 52 packages through trusted publishing and wrote the release page. The site restored the
  published packages and compiled a component in its playground on them
  *([v0.2.0-preview.67](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.67))*.
- **2026-11-09 · The dashboard's pages are read as they are served, and its rail scrolls**: nothing
  read the document a page serves, which is where a subtree placed in two adaptive arms shows,
  since each copy lowers perfectly. `DashboardDocumentTests` now hosts the dashboard from its own
  `Program` and reads every route it declares: one fails on an id drawn twice, naming the route
  and the id, and its sibling on an in-page link whose fragment names nothing. With the page put
  back in both arms of the shell the first named /charts, /form, /sheet and /table, and green on
  main. /charts got a "Jump to" row, the first fragment any sample links to, and driving it found
  the console's rail did not scroll: the document grew to 1034px in a 900px window, so a link
  scrolled the window and took the toolbar with it. The destinations scroll in the rail's share
  now, inset so the focus ring is not clipped, and the README's web pictures, which showed the rail
  cut off, were taken again ([#1252](https://github.com/eQuantic/equantic-ui/issues/1252)).
  Proposed and archived through OpenSpec, with no spec moved: the change is in the test suites and
  a sample alone.
- **2026-11-09 · A Photon field keeps what was typed until the page builds it**: a Photon field drew
  the value the app handed it, so a key showed only once something built the component that held the
  value, and the host, unable to see which one, rebuilt every component after a field's handler that
  called no `SetState`. A field's position now keeps what was typed, and the field shows it until the
  page builds it again, when it shows what the page holds whether or not that value changed: the rule
  the web settled in #1026, not the issue's "take the app's value only when it differs", which against
  the tests left `ab!` after a rejected key and `123` over a field reset in the same frame as the
  typing. The measure, the paint, the semantics, the caret and the phone keyboard's editing value read
  the one text, and the position decides whether the page built the field, so a reader holding an
  older frame's node cannot wipe what was typed. Review found that `TextInput`, rebuilding on its own
  when the focus left, built the field from the value its parent had handed it before the typing, and
  a form keeping the value without `SetState` lost it; `TextInput` now keeps what its field reported
  until its parent configures it again, on both targets. A frame after a key typed into a field whose
  form keeps the value without `SetState` went from 96,992 to 30,864 bytes and builds nothing
  ([#996](https://github.com/eQuantic/equantic-ui/issues/996)). Proposed and archived through
  OpenSpec (`openspec/specs/text-entry`, `openspec/specs/element-tree`).
- **2026-11-09 · A Server Action is authorized by its page's rules**: a security fix in Server Actions,
  tracked in a private advisory ([#1320](https://github.com/eQuantic/equantic-ui/issues/1320)), with
  [#1290](https://github.com/eQuantic/equantic-ui/issues/1290) and
  [#1291](https://github.com/eQuantic/equantic-ui/issues/1291) from the security review (#1265). A page and
  a Server Action are decided by one rule (`RequestAuthorization`): the SDK's and ASP.NET Core's attributes,
  their schemes, the app's fallback policy and the request as the resource. An action's id is its
  component's CLR full name on both sides, and two methods under one id stop the app at start. The endpoint
  takes JSON only, caps every body (`EQuantic:ServerActions:MaxRequestBodySize`), keeps its reasons in the
  log, answers malformed arguments with 400, refuses an `UploadedFile` inside a value, and writes the
  declared result. Proposed and archived through OpenSpec (`server-actions`).
- **2026-11-09 · A string search says its comparison, and text is written as .NET writes it**: bugs under #849
  ([#532](https://github.com/eQuantic/equantic-ui/issues/532),
  [#533](https://github.com/eQuantic/equantic-ui/issues/533),
  [#965](https://github.com/eQuantic/equantic-ui/issues/965),
  [#729](https://github.com/eQuantic/equantic-ui/issues/729)). A break, Edgar's decision: `StartsWith`, `EndsWith`,
  `IndexOf` and `LastIndexOf` of a string with no `StringComparison` search by the culture in .NET, which the browser
  cannot, and fail the build now (EQ1004). A culture comparison that ignores case keeps widths and kana apart, each
  form a primary difference after its other form, measured over the whole BMP: a small katakana sorts after the forms
  of its large one. A number or a date held as an interface or a type parameter is written in the culture, as one
  held as `object` is. And `px` writes what `TokenCss.Px` writes, which is a float's seven significant digits rounded,
  not its shortest text as the issue supposed: `16777216f` writes `16777220`. Proved by the conformance suite on both
  sides, 22 of the 33 cases of width, kana and text failing on main, and by a cross-pin of `px` on both sides.
  Proposed and archived through OpenSpec (`transpiler-bcl`, `typography`).
- **2026-11-09 · A test measures a component as Photon lays it out**: a new package,
  `eQuantic.UI.Native.Testing`, the native half of `eQuantic.UI.Testing`. Its `PhotonTester` drives
  a `PhotonHost` with no window and no GPU, as every shell drives one, frames recycled as a shell's
  are, and answers each node's box and its text's lines (`Root`, `Layers`), copied from the frame
  that measured them so a measurement a test holds stays true. `Find` reads Photon's own semantics
  tree by the name a screen reader announces, the name T1 finds a control by on the web. Text is
  measured by the engine's deterministic measurer and drawn as its placeholder bars, Flutter's test
  font in another form, so a box a test pins on a Mac is the one CI measures on Linux; and
  `ReadPixelsSrgb` paints a frame through the reference backend, which is how the package is held to
  the goldens: the wave-2 gallery pumped through it matches `wave2-gallery-light.png`. Testers are
  held to Photon's one UI thread a process: a tester pumped from a second thread while another is
  mounted fails, as Flutter's tests share one binding. The package is on the native track by its
  name, so it carries EQX0001 as the track does, and the layering pin now holds the web half to the
  web realizer alone, so a web-only app's tests never meet the native track
  ([#1246](https://github.com/eQuantic/equantic-ui/issues/1246)).
- **2026-11-09 · An app tests a component without a browser**: a new package, `eQuantic.UI.Testing`,
  which an ordinary xUnit, NUnit or MSTest project references. Its `ComponentTester` draws frames
  through the vocabulary's own `BuildOwner`, a live one like Photon's, and lowers each through the
  web realizer the server uses, so a stateful instance keeps its state across frames, `OnMount` runs
  once, and the markup is the server's. A test acts on a control by the name a screen reader
  announces (`Tap`, `EnterText`) and reads what is announced as `Announcement`s that speak
  `SemanticRole`, never an ARIA string; `PumpPageAsync` loads a page's server data first, marking
  only the position that loaded. Underneath, the web realizer gained `LowerFrame`, which lowers a
  frame of a live tree from its positions (the first step of E4, its first frame the server's markup
  byte for byte save hydration's unmeasured mark, its public form E4's to decide), the style sink
  `HidesAt`, the element `VisitChildren`, and `ComponentElement.MarkNeedsBuild` made public, as
  Flutter's is. Neither engine addition is a break: `Element`'s constructor is `private protected`,
  so nothing outside the engine derives from it. The web suite's semantics tests read through the
  package, and two of them got stronger in the move
  ([#1245](https://github.com/eQuantic/equantic-ui/issues/1245)).
- **2026-11-09 · An enum is held and combined at its underlying type's width**: two Bugs under #164
  ([#551](https://github.com/eQuantic/equantic-ui/issues/551),
  [#555](https://github.com/eQuantic/equantic-ui/issues/555)). A `long`- or `ulong`-backed enum was held
  in the browser as a JavaScript number, the one 64-bit value the SDK held otherwise, so a member past
  2^53 was a number that is not its value, in its casts, its text, its statics and on the wire; and an
  enum's operators were JavaScript's own, in signed 32 bits, so a `uint` flag's high bit read negative
  and a long's flags past bit 31 vanished. A 64-bit enum is a BigInt now, every writer of an enum's value
  goes through its width (`EnumShape`), every conversion into or out of an enum is the numeric
  conversion between the underlying types (`EnumConversion`), and every operator C# defines on an enum
  computes on its values at that width (`EnumOperators`), `HasFlag`, `CompareTo` and a relational pattern
  included. The server writes a 64-bit flags enum as its digits and a page's top-level enum field
  through EqJson, where a flags field crossed by its members' names, and a relational pattern no longer
  matches a null. Measured on main, 37 of the 54 conformance cases first fail there. Proposed and archived through OpenSpec (`transpiler-bcl`).
- **2026-11-09 · An optimized image is cached once by its file**: a Bug from the security review (#1265),
  [#1289](https://github.com/eQuantic/equantic-ui/issues/1289). The image optimizer's cache was keyed by the
  url's spelling and any quality from 1 to 100, and bounded by age alone. It is keyed by the file the url
  resolves to, a request's quality is rounded to one of `Qualities`, and the cache keeps at most
  `MaxCacheSize` on disk, the oldest copies going first. Measured on main, the four new middleware tests
  fail there. Proposed and archived through OpenSpec (`image-optimization`).
- **2026-11-09 · eqc answers a comparison of runtime types and the argument guards as .NET does**: a task under
  #1127 ([#1202](https://github.com/eQuantic/equantic-ui/issues/1202)), found measuring the element engine for the
  runtime. `a.GetType() == b.GetType()`, Flutter's `canUpdate`, and every `ThrowIf` guard of the three argument
  exceptions failed the build with EQ2004. A comparison of runtime types now answers through `$eq.types` wherever
  the receiver's static type says the browser tells its runtime type apart (an exception, by the .NET type it
  carries, and a class or a struct whose twin is a class of its own, by its prototype and the type arguments it
  was built with, which a generic class is now marked with as a generic record is), and is refused where it
  cannot (a number, a string, an array, `object`, an interface). The twelve guards go through `$eq.guard`, with
  the parameter's name `CallerArgumentExpression` gives, read from the bound tree, the type's own equality or
  order, and .NET's words with the values in the current culture, measured on .NET 10: a NaN is negative, a
  negative zero is zero and negative, a null is `null` in an equality guard and nothing in an ordering one, and
  an ordering guard calls `CompareTo` through a null value. Held by two conformance classes executed on both
  sides, in the invariant culture and in pt-BR. Proposed and archived through OpenSpec (`transpiler-exceptions`,
  `transpiler-classes`).
- **2026-11-09 · An app declares its icon once and the SDK writes every favicon**: the site and
  myartwork3d wrote their favicon links by hand, because the icon the SDK already rasterized could not
  draw the app's own artwork (eqicon compiled `AppIcon.cs` alone, so `Box(...)` was the vocabulary's
  type and `Vectors` did not exist), drew every vector as a placeholder box where no platform
  rasterizer exists, Linux included, had one artwork where a brand has two, and answered `/favicon.ico`
  with a 404. `IAppIcon.Build` takes the `AppIconUse` it is drawn for, the icon compiles with
  the app's usings and its vector catalog, a rasterizer in plain C# draws its vectors on every machine,
  and the web set writes `favicon.ico` from the small cut with its transparency. The server answers
  `/favicon.ico` from the app's own file first, a referenced project's static web asset included, then
  from the built one, and every page links it, so an app that wrote that link by hand drops its
  `AddHeadTag`. A C# icon also builds on Windows now: eqicon referenced every `.dll` of the runtime's
  folder, its native libraries included, and each was CS0009 there. The dashboard sample draws its icon from two
  SVGs ([#1240](https://github.com/eQuantic/equantic-ui/issues/1240)). Proposed and archived through
  OpenSpec (`openspec/specs/app-icon`, a new spec).
- **2026-11-09 · The extension's tooling moves past the MSAL Node advisory**: Dependabot alert #87
  (GHSA-xcx6-jx8p-x3h5, high) reached `@azure/msal-node` 5.5.0 in the VS Code extension's lockfile,
  through `@vscode/vsce` and `@azure/identity` 4.13.1, and when the issue was filed no released
  `@azure/identity` accepted the patched 7.1.0, so it waited rather than take an `overrides` entry over
  a dependency's declared range. `@azure/identity` 4.14.1 (2026-10-29) asks for `^7.1.0`, and the
  lockfile resolves it and `@azure/msal-node` 7.2.1 with nothing outside that package's tree moving.
  `npm audit` went from two high advisories to none, and the extension still packages with its host
  answering ([#1179](https://github.com/eQuantic/equantic-ui/issues/1179)). Proposed and archived
  through OpenSpec, with no spec moved: the change is in the extension's lockfile alone.
- **2026-11-09 · The extension's tooling moves past the qs advisory**: Dependabot alert #90
  (GHSA-6pq8-jhm2-2vcw, medium) reached `qs` 6.15.3 in the VS Code extension's lockfile, through
  `@vscode/vsce` and `typed-rest-client`, whose range already held the patched release. The lockfile
  now resolves `qs` 6.17.1, with nothing else moving, and `npm audit` lists `qs` no more. The other
  alert of the issue, `minimatch` below 11.0.1, waits for a release of vsce that accepts 11: 3.9.2
  and 4.1.0 both ask for 10, and no 10.x release is patched
  ([#1259](https://github.com/eQuantic/equantic-ui/issues/1259)). Proposed and archived through
  OpenSpec, with no spec moved: the change is in the extension's lockfile alone.
- **2026-11-09 · The served document writes each value once, and is never stored**: a security fix tracked
  in [#1319](https://github.com/eQuantic/equantic-ui/issues/1319) and a Bug under #1174
  ([#1288](https://github.com/eQuantic/equantic-ui/issues/1288)), both from the security review of #1265.
  The shell's template engine filled its placeholders one variable after another over the whole document,
  so text one variable wrote could be read again as template by the next. Every placeholder of the template
  is now filled in one pass over the template alone, and what a variable writes is never read again. And the
  document went with no `Cache-Control` while it carries the visitor's cookie choices and the page's state:
  every answer of a page's route is now `no-store`, said once. Held by two Server test classes, each failing
  before its fix. Proposed and archived through OpenSpec (`served-document`).
- **2026-11-09 · The version-mark guard reads each release once, for every mark**: the guard asked
  git once per mark, a pickaxe search over every ref, and CI's checkout fetches each ref at depth
  one, so every search read about three hundred whole trees. 159 marks took 34 to 39 minutes on
  CI's runners and then more than the hour CI gives a case, which failed both `test` jobs of every
  pull request, and of main, after `0.2.0-preview.67`. It now compares each release with the one
  before it and counts every mark's symbol in the same pass, 67 diffs in all, answering the first
  release whose files hold it: six seconds on a laptop, the answer the old searches gave on CI's
  checkout for all 154 searches, and the one they gave a full clone for all but a name that never
  reached a release. CI fetches the release tags alone, and its hang timeout is fifteen minutes
  again, where the slowest other case took 55 seconds
  ([#999](https://github.com/eQuantic/equantic-ui/issues/999)). Proposed and archived through
  OpenSpec, with no spec moved: the change is in the test suites and CI alone.
- **2026-11-09 · A pressed fill is its surface's Pressed diff**: since #508 a pressed fill could be
  said two ways, `Pressable.PressedBackground` and the surface's `Pressed` diff, and the first had
  machinery of its own on each target: a custom property, a marker and two `!important` rules on the
  web, and on Photon a fill the first box drawn under the control took, wherever that box was. The
  components now say it the second way, on the box the handoff names, and the first way is gone
  with its machinery. The order the `!important` held comes from the selector alone, the pressed
  family's (0,4,0) over the focus's (0,3,0), the hover's (0,2,0) and the box's own (0,1,0), and a
  test reads that specificity and fails when the family weakens. The two targets also disagreed on
  WHERE three components filled: a pressed tab painted the 3dp strip under its label on Photon, and
  the navigation bar and the rail filled the whole item on the web, where the handoff draws the
  tab's cell and the pill; both targets now fill those, pinned by one test per target over the
  same eight components. The selected destination's pill takes no pressed fill, where Photon
  traded it for another colour while the finger stayed down, and neither does a selected list row.
  A control's press and focus now stop at a control nested in it, on both targets and in a
  `Simulated` picture: once the fill was a member of the diff, pressing a row filled every button
  in it, and on the web a pressed button had always pressed its row too. A break:
  `Pressable(box, …, pressedBackground: theme.Surface)` becomes `Pressable(box, …)` over a box
  whose style says `Pressed = new StyleDiff { Background = theme.Surface }`, and
  `PressedBackground = x` moves the same way
  ([#616](https://github.com/eQuantic/equantic-ui/issues/616)). Proposed and archived through
  OpenSpec, in `interaction-states`.
- **2026-11-09 · The lockfiles Dependabot watches are the trees that run**: GitHub's dependency
  graph reads `package-lock.json` and no `bun.lock`, so the runtime's tests installed from a
  `bun.lock` that Dependabot never read, beside a `package-lock.json` mirror kept in step by hand
  (#107 found it three majors behind), and the extension's Marketplace publish resolved its own
  unpinned vsce tree, in the one job that holds the credential. `RuntimeLockfilesTests` now
  compares the runtime's two lockfiles by resolved `name@version`, and both against the
  manifest's ranges, and fails naming what differs: today they agree on 233 pairs over 228 names,
  and a version moved in one alone, or a range moved in the manifest alone, fails. The publish
  installs the extension's lockfile with `npm ci` and runs the vsce it pinned, and the stray root
  `bun.lock`, which nothing read, is gone
  ([#1180](https://github.com/eQuantic/equantic-ui/issues/1180)). Proposed and archived through
  OpenSpec, with the requirement written into the working agreement's spec.
- **2026-10-30 · A container sees through a component to what only it can place**: four Bugs under #166
  ([#701](https://github.com/eQuantic/equantic-ui/issues/701), [#736](https://github.com/eQuantic/equantic-ui/issues/736),
  [#738](https://github.com/eQuantic/equantic-ui/issues/738), [#1186](https://github.com/eQuantic/equantic-ui/issues/1186)). A component is what it builds, and a line or a grid
  asked the component itself whether it was a Spacer, a Flexible or an AdaptiveNode, so the same tree laid out
  differently with a component around a node: on Photon a built Spacer took no space, and on both targets an arm's
  alignment and span were dropped. Photon now reads what a component built from the element its position already
  holds, and on the web a container's rule waits for what the component builds, so nothing builds twice. A
  bridge's theme and type scale are also the ambient ones for the length of its render, so a stateless component
  under it hydrates in the colours the server drew. And a scroller fixed on a line's axis is no longer squeezed on
  the web, its width a ceiling at the line on both targets. Proposed and archived through OpenSpec (`adaptive-layout`,
  `flex-layout`, `hydration-contract`).
- **2026-10-30 · A twin says the type C# declared**: a local function carries its declared return type (an async one, the promise of it), where
  TypeScript inferred the derived type its body returned and a variable it initialized refused a sibling
  ([#793](https://github.com/eQuantic/equantic-ui/issues/793)), and an object initializer's temporary is declared as the
  type it holds, where `any` left a lambda subscribed to the local's event with nothing to infer from
  ([#1106](https://github.com/eQuantic/equantic-ui/issues/1106)). Only the TypeScript changes, 24 transpiled components
  of it, and the runtime's `tsc` reads them clean.
- **2026-11-09 · An upload is bounded, and described by the server**: Bugs from the security review
  (#1265), [#1287](https://github.com/eQuantic/equantic-ui/issues/1287) and
  [#1293](https://github.com/eQuantic/equantic-ui/issues/1293). The uploads a server keeps are bounded per
  owner and for the whole store, a finished one counted until it expires (`EQuantic:Uploads`), and the store
  keeps tallies instead of counting every record on each creation. An upload's type is the one its
  extension names, its name is one a file system takes as it is, a folder under the web root stops the app,
  and the owner's cookie is `Secure` behind a proxy that ends TLS. Measured on main, the 18 new tests all
  fail there. Proposed and archived through OpenSpec (`file-uploads`).
- **2026-11-10 · A member named Component is that member**: a Bug on 1.0's critical path (#1127),
  [#1299](https://github.com/eQuantic/equantic-ui/issues/1299). eqc read every bare `Component` its scope did
  not bind as `this._component`, a field of the State classes the runtime no longer has, so the element
  engine's property stayed null in the browser with no error, and an app's member of that name held two
  values. The name is read by its symbol now, as every other name is. Measured on main, the new
  conformance case fails there. Proposed and archived through OpenSpec (`transpiler-names`).
- **2026-11-09 · An edit is timed from the save to the screen, on the web and on the desktop**: the
  roadmap's bar says an edit reaches the screen in under a second, and nothing had ever measured it.
  `scripts/measure-edit-to-view.cs` runs a sample under `dotnet watch`, changes a text literal of a
  component on disk, and stops the clock when a browser or the window draws the new text, each part of
  the path timed on its own clock: eqc reports its phases, and the Photon host reports the frame that
  draws an edit. CI's samples job runs it last. Its first clean run measured a warm median of 329ms on
  the desktop, held to the bar of a second, and 22.9s on the web, held to a ceiling of 45s that only
  comes down as the slices of #900 make each part faster (#1274 to #1281). Measuring it found the
  desktop sample restarted on every edit, since publishing trimmed turned .NET's startup hook off for
  every build: the native SDK now keeps it on for the Debug build of a desktop head that is not a
  publish ([#900](https://github.com/eQuantic/equantic-ui/issues/900),
  [#1258](https://github.com/eQuantic/equantic-ui/issues/1258)). Proposed through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-09 · A new push to a pull request cancels the CI run it replaces**: `ci.yml` had no
  `concurrency` block, so every push left the previous head's run going to the end, each holding three
  macOS runners; that afternoon #1251 started six runs, and three other pull requests four each, while
  every other pull request waited three to seven minutes for a macOS runner. A pull request's runs now
  share a group keyed on its number and cancel the one in progress; a run on `main`, on a tag or by
  hand gets a group of its own and is never cancelled
  ([#1309](https://github.com/eQuantic/equantic-ui/issues/1309)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-09 · The run's longest path only packs, and macOS runs what only a Mac answers**:
  `build-packages` set a pull request's wall time (18.2 of 24.0 minutes on run 42675312854) because it
  ran the whole suite a third time on macOS, 13 minutes 38 seconds, the same projects Ubuntu and Windows
  had run, for the facts only a Mac answers. It now builds, packs and checks, and a job of its own,
  `test (macos-latest)`, runs beside it, whole and with the Apple workloads, the projects that reference
  the Apple track or hold a test asking for macOS, derived by `scripts/macos-tests.sh` from the tests;
  a project that runs no test fails. Ubuntu and Windows still run every project, and the ruleset
  requires the new leg ([#1311](https://github.com/eQuantic/equantic-ui/issues/1311)). Proposed and
  archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-09 · Every script and style the shell writes carries the request's nonce**: a strict
  Content-Security-Policy admits an inline element only by a nonce or a hash, and the shell gave its
  own neither: the template's seven elements, the app's CSS, GTM's four scripts, a chart library's
  CDN script and initializer, and every page's assets, the atomic sheet among them. Each request now
  has one nonce of 128 random bits, stamped on every script and style the shell writes, chosen over
  hashes by measure: a hash cannot admit a CDN script the SDK does not serve, and three of the
  elements change with every response anyway. `HtmlShellOptions.HeadTags` holds `HtmlTag`s rendered
  per request, and `AddHeadTag(string)` is gone, since text the shell did not build is text it
  cannot stamp. Where an app wrote `AddHeadTag("<meta name=\"theme-color\" content=\"#3b82f6\">")` it
  writes `AddHeadTag(HtmlTag.Meta("theme-color", "#3b82f6"))`, and a favicon needs no head tag at
  all: the icon declared once as an `IAppIcon` writes every favicon link (#1240)
  ([#1266](https://github.com/eQuantic/equantic-ui/issues/1266)). Proposed and archived through
  OpenSpec, as the first requirement of `content-security`.
- **2026-11-09 · The element engine is written in what eqc translates**: the first part of E3a.
  `ChildSlots` reads a node's children by `NodeKind` in one switch, and a test that mounts one
  instance of every concrete `VisualNode` through an owner keeps the guarantee the visitor gave; the
  owner is handed how a component builds, so the engine no longer names the host-only
  `ComponentBoundary`, whose `Owner()` and `StructuralOwner()` now make every owner (an app's test
  that wrote `new BuildOwner()`, as the wiki's Capabilities page showed, writes `Owner()`); and the engine
  goes through eqc with no diagnostic, which `ElementEngineTranspilesTests` holds while it stays
  `[ServerOnly]`. Generated as the other engines are, its modules failed the runtime's `tsc`: six
  emission defects of eqc's, one of them silent and reaching app code (a member named `Component`),
  filed under the bug sweep (#1299, #1303 to #1307), and a browser component model that differs from
  the one the engine drives, which is E3a-3 (#1301). Photon's frame is unchanged, allocation identical
  to the byte in every scene ([#1127](https://github.com/eQuantic/equantic-ui/issues/1127)). Proposed
  and archived through OpenSpec, adding three requirements to `element-tree`.
- **2026-11-10 · A class's twin passes the runtime's type check as its C# compiles**: six shapes of ordinary C# wrote
  TypeScript the runtime's strict `tsc` refused, and each is now typed, with the JavaScript unchanged. An abstract
  method is declared in its class's twin ([#1304](https://github.com/eQuantic/equantic-ui/issues/1304)), a downcast
  keeps its target's type and a class module imports the app types it names when its compile has no scan of the app
  ([#1303](https://github.com/eQuantic/equantic-ui/issues/1303)), a constructor overload's parameters hold their
  declared type ([#1305](https://github.com/eQuantic/equantic-ui/issues/1305)), a lambda stored in a static takes its
  parameters' types from the delegate ([#1306](https://github.com/eQuantic/equantic-ui/issues/1306)), a value a
  derived class evaluates before its base's constructor is declared as its member
  ([#1307](https://github.com/eQuantic/equantic-ui/issues/1307)), and a primary constructor's null default is said
  to be one ([#1347](https://github.com/eQuantic/equantic-ui/issues/1347)). Fixtures of each shape are checked by the
  runtime's `tsc`. Proposed and archived through OpenSpec (`openspec/specs/transpiler-classes`).
- **2026-11-09 · A web save goes straight to an eqc the server keeps running**: every save started a
  new MSBuild, which evaluated the project and resolved its references before it started a new eqc,
  measured at 6.8s of MSBuild on CI's runner before a module was written. The server now asks the
  project's MSBuild once for a run, while the app starts, how to start eqc, and keeps it running:
  `eqc --serve` reads `compile` on its standard input for each save and answers in one line, loading
  the project's compilation again. The server owns the process: eqc ends with its input, a stop or a
  compile past its limit kills it, and the next save starts it again. `--watch`, which compiled with
  the semantic model it loaded at its start, gave way to it. Measured on the dashboard sample at a load
  average of 80 to 100, the MSBuild part of a warm save went from seconds to 5 to 12ms, with one
  document per save, hydrated ([#1276](https://github.com/eQuantic/equantic-ui/issues/1276)). Proposed
  through OpenSpec (`openspec/specs/hot-reload`).
- **2026-11-09 · A web save is rebuilt after the editor's burst, and none is dropped**: the server
  waited a fixed 400ms after a save before it rebuilt, measured as 44% of the second an edit has to
  reach the screen in, and dropped a save that came while a rebuild ran, so the browser stayed on the
  edit before it. The wait is a 50ms quiet window that each change of a save restarts, on one timer
  for the service's life, and a save during a rebuild runs one more rebuild when it ends, however many
  came. Measured on the dashboard sample, the wait part went from 436 to 475ms to 91 to 97ms, and a test
  counts two rebuilds for three saves where the old service ran one. The first of the web's
  edit-to-view slices ([#1274](https://github.com/eQuantic/equantic-ui/issues/1274),
  [#1262](https://github.com/eQuantic/equantic-ui/issues/1262)). Proposed through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-09 · A web save reloads the page once, into markup that holds the edit**: each save
  reloaded the page twice. dotnet watch applied the edit to the server and refreshed the browser
  itself, with the modules from before the edit, and the rebuild reloaded it again seconds later into
  markup the boot could not trust, so it drew over it. The rebuild stream is now the page's one source
  of reloads: the shell keeps dotnet watch's refresh script out of the page by the guard the script
  keeps against connecting twice, and the stream names the server's run (a page that reconnects to
  another run reloads), says when the modules are new and whether the server holds the edit, counted
  through .NET's `MetadataUpdateHandler`, and carries a failed rebuild's errors to the development
  overlay. The boot hydrates the markup and replays the page's fields after it. Measured on the
  dashboard sample, one document per save where there were two, hydrated with no warning, and the
  replay went from 98 to 229ms on CI to 37 to 42ms on a loaded machine. A test reads the guard out of
  the SDK global.json selects, and the measurement fails a run that reloads twice
  ([#1275](https://github.com/eQuantic/equantic-ui/issues/1275)). Proposed through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-09 · CI is ready for main to merge through GitHub's merge queue**: with two fronts merging
  at once, every merge left every other green pull request behind, to merge `main` again and wait
  about thirty minutes of CI before its turn, about two merges an hour. `ci.yml` now runs on
  `merge_group`, every required job runs there and no publishing job does. The commit guard reads its
  range from the event (`--event`), so a group's squash commits are read before they reach `main`,
  where the workflow's old expression gave a group the last commit alone; and a group's docs guards
  read master with the wiki branch of each pull request in the group merged onto it. Both self-tests
  hold the merge group's shapes and fail on the old behaviour. The queue itself is turned on in ruleset
  21198869 ([#1308](https://github.com/eQuantic/equantic-ui/issues/1308)). Proposed and archived
  through OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-09 · CI restores NuGet packages from a cache keyed on their versions**: no job cached
  `~/.nuget/packages`, so every job of every run downloaded its packages again. The test jobs,
  `test (macos-latest)`, `build-packages` and `samples` now restore through one composite action from
  a cache keyed on the system, the job and a hash of the lines that declare a package or a version, so
  an edit to a project that declares none keeps the cache; there is no fallback key, so a miss restores
  from nuget.org as before, and this repository's own `equantic.*` packages are never saved
  ([#1312](https://github.com/eQuantic/equantic-ui/issues/1312)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-09 · Each system's tests run as three parallel jobs**: a `test` leg ran the eleven test
  projects one after another, 13.4 minutes on Ubuntu and 15.1 on Windows on run 42675312854, and
  Conformance.Tests alone took 5 minutes 32 seconds of Ubuntu's. Each system now runs `conformance`,
  `web` and `rest` side by side, the projects found by `scripts/test-groups.sh`, so a new project lands
  in `rest` without an edit, a group that finds none fails, and every red project is still named at
  the end of its job. The ruleset requires the six jobs in place of the two legs
  ([#1310](https://github.com/eQuantic/equantic-ui/issues/1310)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-09 · The Content-Security-Policy is a builder setting**: `ui.UseContentSecurityPolicy()`
  writes the strict policy on every page, `script-src` by the request's nonce and `'strict-dynamic'`,
  `object-src` and `base-uri` refused, framing and connections to the app's own origin, with
  `X-Content-Type-Options: nosniff` and `Referrer-Policy` on every response. The app states only the
  origins its own code connects to or is framed by, in C# (`AllowConnectionsTo`, `AllowFramingBy`)
  and per environment in `EQuantic:ContentSecurityPolicy`, where report-only and the report URI live
  too, and a source that is not one stops the app at start. The SDK adds what its features need:
  `UseGtm` declares Google's hosts and hands its container the nonce, and under `dotnet watch`, whose
  own script no nonce admits, the policy reports and refuses nothing. `style-src` waits for #1268
  ([#1267](https://github.com/eQuantic/equantic-ui/issues/1267)). Proposed and archived through
  OpenSpec, into `content-security`.
- **2026-11-09 · The SDK's styles stay inside a strict policy**: the policy writes `style-src` by the
  request's nonce and `style-src-attr 'unsafe-inline'`. The shell's stylesheet links carry the nonce
  as its style elements do, and the runtime stamps the style elements it creates (`eq-atomic`,
  `eq-faces`) before they enter the document. Measured in Chromium 152, an unstamped one is refused
  and gets no sheet. Style attributes are admitted by their own directive: the dashboard's pages
  carry 4 to 25 each (a pressable's pressed fill, a loop's endpoints, an editor's caret), per element
  and often per frame, and server-rendered markup is styled before any script could write them
  through the CSSOM. An injected style element is still refused, and the runtime's one
  `setAttribute('style')` writes through `style.cssText`. ApexCharts, which writes its CSS in a style
  element of its own, is handed the page's nonce
  ([#1268](https://github.com/eQuantic/equantic-ui/issues/1268)). Proposed and archived through
  OpenSpec, into `content-security`.
- **2026-11-09 · A link writes an href only for a scheme it may carry**: no URL scheme was checked
  anywhere, so a `Link`'s, a `TextRun`'s or a Markdown link's destination reached `href` with whatever
  scheme it carried, in SSR and on the client. The web realizer and its
  twin now write a destination only with no scheme or with `http`, `https`, `mailto` or `tel`, read as a
  browser's URL parser reads it, and write the anchor with no `href` for any other
  ([#1286](https://github.com/eQuantic/equantic-ui/issues/1286)). `RenderContext.ResolveDestination`
  answers `string?`. Proposed and archived through OpenSpec (`openspec/specs/links`).
- **2026-11-09 · A page offers a file it made for the person to save**: `IFileSaver` takes a name and
  the content, as UTF-8 text or as bytes, derives the media type from the name, and answers what the
  target honestly knows (`Offered`, `Saved`, `Cancelled`). The browser downloads it through a blob
  and an anchor clicked inside the press; the macOS and Windows shells register one realization over
  the save panel `IFileDialogs` already opens; the server render takes a page that needs one and
  throws with the reason when it is called. The dashboard's new recovery codes screen offers its
  codes as `recovery-codes.txt`, measured in Chromium. The phones save through their export picker,
  left to #782 ([#1022](https://github.com/eQuantic/equantic-ui/issues/1022)). Proposed and archived
  through OpenSpec, in `file-saving`.
- **2026-11-09 · Nothing a style element holds can end the element**: the server wrote the atomic sheet,
  the theme's sheet and an app's own styles into `<style>` as they came, so a value could end the element
  it was written in. `StyleElementText` is now the one
  writer of that text and writes every `</` as `\3c /`, which CSS reads as the same characters inside a
  string or a `url()` ([#1295](https://github.com/eQuantic/equantic-ui/issues/1295)). Proposed and
  archived through OpenSpec (`openspec/specs/document-theme`).
- **2026-11-10 · The Wallet draws alike on every target**: recorded on the web, iOS, Android and
  macOS, the same screens drew three ways. On the web a `SafeArea` hugged its content where Photon
  gives it its child's size, so the cards page stood at 481px of 1100 and the rail stopped at its
  last destination; it now takes the fill and the cap its child lowered to, through an adaptive
  node's arms, in the C# lowering and its TypeScript twin
  ([#1342](https://github.com/eQuantic/equantic-ui/issues/1342)). On Photon a `Stack` measured its
  positioned children before it had a size, so a `SwipeableRow`'s action was a 40dp strip on a
  78dp row; positioned children are now measured against the size the flow gave the stack
  ([#1343](https://github.com/eQuantic/equantic-ui/issues/1343)). The three readers that decide
  whether a node fills now read the vocabulary's layout transparency instead of lists kept by
  hand, and a test fails when the browser's list leaves a wrapper out. Proving it on Android found
  #1344: two layers sharing an edge on a fractional pixel bleed through each other there.
- **2026-11-10 · eqc refuses an inline handler under the app's policy**: the SDK's generator reads
  `UseContentSecurityPolicy` out of the app's source into `[assembly: ContentSecurityPolicy]`, and
  eqc then refuses with EQ2115 every `HtmlElement.OnClientClick` and `OnLoad` and every constant
  `DynamicElement.CustomAttributes` key that starts with `on`, which a strict policy refuses in the
  browser wherever the markup was written. It reads every source of the build, the projects the app
  references included, since a library never sees the app's `Program.cs`, and the message names the
  C# handler to write instead. The escape hatch keeps the properties, and an app without the policy
  builds as before ([#1269](https://github.com/eQuantic/equantic-ui/issues/1269)). Proposed and
  archived through OpenSpec, into `content-security`.
- **2026-10-29 · A pattern reads each member it tests once**: a bug under #849
  ([#1150](https://github.com/eQuantic/equantic-ui/issues/1150)). A property pattern's member was read again at
  every place the operation names it, each alternative, conjunct, binding, arm and section, so a getter that
  counts its reads answered 21 where .NET answers 11 for `c is { Value: 2 or 1 }` and for a switch's arms over
  `{ Value: … }`, and 41 for `c is { Corner: { X: 2 } or { Y: 2 } }`. `MatchParts`, which held what a
  `Deconstruct` the app wrote hands back once per operation, now holds a member whose read runs the app's code
  too, in a box the first test that reaches it fills, so a null is held as well; a field, an auto-property the
  twin keeps under its own name and a property of the platform's are written in place, as they were. Proposed
  and archived through OpenSpec (`transpiler-expressions`).
- **2026-10-29 · A twin holds each member once along its chain**: three bugs under #849 and #1174
  ([#1172](https://github.com/eQuantic/equantic-ui/issues/1172),
  [#1173](https://github.com/eQuantic/equantic-ui/issues/1173),
  [#1175](https://github.com/eQuantic/equantic-ui/issues/1175)). A partial property, indexer or event was written
  twice, its defining half as a member of its own: a class held `level` on each instance over the accessors, so
  `g.Level = 3` read back 3 where C# reads 6, a record's constructor ran the setter and its equality counted the
  state twice, a partial indexer was refused as an overload of itself, and a partial event was written as a field.
  Every emitter now writes the member from its implementing half. A static field beside a static member of its
  name, the backing-field idiom `private static int count;` beside `public static int Count`, was refused, where an
  instance field moves to a slot of its own: it moves to `count$` now, in every type eqc writes a twin of, past the
  statics of its chain, a constant included. Along a class chain only two methods were compared, so a derived
  `size()` beneath a base's `Size` passed the build and answered a function; every pair where one is not a method
  is refused now with EQ1007, naming the base's file and line. Proved against main both ways: the 34 compiler tests
  that ask for the change fail there, and so does the conformance test, by the refusal of the statics and, with
  those set aside, by a partial property's setter that never ran. Proposed and archived through OpenSpec
  (`transpiler-names`, `transpiler-classes`, `transpiler-interfaces`).
- **2026-10-30 · A field shows what the page holds**: a Bug ([#1026](https://github.com/eQuantic/equantic-ui/issues/1026)).
  The reconciler compared one tree with the last and never read the element, so a page that reset a field in the same
  render as the typing held `""` both times, wrote nothing, and left the typed text showing over an empty field,
  and a multiline field never showed a reset at all. eQuantic.Auth's sign-in met it on a refused code. A text control
  with an `input` handler is now compared by its live value, as React's controlled rule does. Proposed and archived
  through OpenSpec (`text-entry`).
- **2026-10-30 · A package's page opens with its title**: nuget.org shows a readme's HTML as text, so every package's first
  screen was tags. A package's readme now opens with `assets/package-head.md`, the same head in Markdown, and a test
  holds the two heads to the same links, pictures and words
  ([#882](https://github.com/eQuantic/equantic-ui/issues/882)). Proposed and archived through OpenSpec
  (`openspec/specs/release-publishing`).
- **2026-10-30 · What the server has reaches the browser, and no child holds it**: an app's runtime and modules are
  compressed with no line of the developer's, where `AddUI` registered the providers and nothing applied them, 939,966
  bytes of `runtime.js` on the blank template ([#1002](https://github.com/eQuantic/equantic-ui/issues/1002)). A theme's
  code palette crosses with the rest of `IAppTheme` ([#936](https://github.com/eQuantic/equantic-ui/issues/936)). The
  design host drains its renderer under one deadline, and the MSBuild hot reload asks how to start eqc no longer holds it
  ([#997](https://github.com/eQuantic/equantic-ui/issues/997)). Proposed and archived through OpenSpec
  (`openspec/specs/served-assets`, `openspec/specs/design-system`, `openspec/specs/hot-reload`).
- **2026-10-31 · A module imports what it writes, by the name it writes**: three bugs under #565, #849 and #845
  ([#824](https://github.com/eQuantic/equantic-ui/issues/824), [#890](https://github.com/eQuantic/equantic-ui/issues/890),
  [#934](https://github.com/eQuantic/equantic-ui/issues/934)). A type named by a word JavaScript reserves, or by a
  global the emitted code reads, is written under its name and a `$` (`function$`, `Math$`), its module too, as a
  local of that name already was: `class function` went out as `export class function`, which no module parses,
  and a file that called the solution's `Math` and `System.Math` wrote both as `Math`, under an import of the
  class. The rule is the shared `TwinName`, with the reserved words and the globals beside it in `JsNames`, and
  every site that introduces a twin writes the name it registers, a type read through its namespace and a local
  that starts null among them, which named `Item` for `Cart.Item` too. A component's action keeps the id #1290
  gave it, its CLR full name, whatever its twin is named. And a page that reads a string imports no `./Strings`:
  the scan asks the symbol whether a class is a resx Designer, as the parser does, and a name inside a string is
  no reference. Proposed and archived through OpenSpec (`module-imports`, `transpiler-names`).
- **2026-10-31 · A resize keeps the keyboard on the sheet on the web**: a Bug ([#1092](https://github.com/eQuantic/equantic-ui/issues/1092)).
  A spreadsheet's header grip is a `Draggable` the sheet steps aside for, and the browser moved the focus to the
  page's body on the press's `mousedown`, so ⌘Z no longer reached the sheet and the resize could not be taken back.
  The sheet's text door takes the keyboard on the grip's `pointerdown` and the `mousedown` is prevented, as on
  Photon, where a press inside a sheet makes it the editing surface first. Proposed and archived through OpenSpec
  (`spreadsheet`).
- **2026-11-02 · A call evaluates its arguments as written, and an out argument shifts none**: a bug under #849
  ([#1071](https://github.com/eQuantic/equantic-ui/issues/1071)). Three paths placed a call's arguments from its
  syntax, an invocation, a vocabulary type's constructor with a twin of its own and a twin's constructor where no
  bound tree answered, and passed named arguments in parameter order, so their effects ran in the signature's order
  in the browser; and an invocation, which converts no `out` argument, paired the argument after one with the
  value of the next. Each written argument is now placed by its index in the list written, and the arguments are
  evaluated in the order written through temporaries ahead of the first one passed. Proved both sides executed in
  `WrittenArgumentOrderConformanceTests`. Proposed and archived through OpenSpec (`transpiler-expressions`).
- **2026-11-02 · eqc compiles what the C# compiler compiled, for the app and each referenced project**: two bugs
  under #565 and #849 ([#828](https://github.com/eQuantic/equantic-ui/issues/828),
  [#1003](https://github.com/eQuantic/equantic-ui/issues/1003)). eqc walked each project's directory and parsed
  with no symbol, so `#if DEBUG` took the `#else` branch in the browser in both configurations, a file the project
  removed became a module, a file it linked from outside was never read, and a Release build after a Debug one
  read both configurations' generated usings. The web SDK now writes the app's `Compile` items and
  `DefineConstants` into a list eqc reads with `--sources`, and asks each project eqc compiles for its own through
  a target imported into that project for the question alone, with the global properties the ProjectReference
  protocol hands it. eqc compiles, transpiles and scans from the list, each project's files parsed with its own
  symbols. Measured on `samples/SharedLibrary` in Debug and Release. Proposed and archived through OpenSpec
  (`referenced-projects`).
- **2026-11-03 · A program a test just wrote starts once nothing holds it open for writing**: a bug under
  #1174 ([#1206](https://github.com/eQuantic/equantic-ui/issues/1206)). Linux refuses to start a program that
  is open for writing (ETXTBSY, "Text file busy"), and a process another test forks in that moment holds
  the program a test just wrote until it execs: `ProgramArchiveTests` failed on PR #1194's CI on that race.
  `ChildProcess`, the one way a test starts a process, tries the start again on that error alone, for ten
  seconds at most. Proved both ways on GitHub's Linux runner (run 41626049947), where macOS answers no
  such error: with the retry, `ChildProcessTests.AProgramHeldOpenForWriting_StartsOnceItIsLetGo` passed in
  314 ms, and without it the start failed with "Text file busy".
- **2026-11-09 · A component is a node in the browser too**: the runtime gains `UiComponent`, the C#
  one's twin, between the web `Component` and the two kinds, carrying the node's kind at run time and
  its members, held to the vocabulary's `VisualNode` by a type test `tsc` reads. A component without
  state, which carried no kind on purpose and rendered itself through the lowering's mixing seam, now
  takes the `component` arm one with state takes: the positional store, the server data its ordinal
  names, the error boundary. No ordinal moves (a mixed page and a client navigation pinned, both
  passing with the old routing put back), the boundary contains what it contained, and `HtmlElement`
  stays outside, as in C#. The first part of E3a-3, which lets the element engine hand a component to
  the position it builds ([#1301](https://github.com/eQuantic/equantic-ui/issues/1301)). Proposed and
  archived through OpenSpec, adding a requirement to `element-tree` and one to `hydration-contract`.
- **2026-11-09 · A finger's pan passes what a table cannot follow to the page around it**: the wheel
  passed what a table could not take at its end to the scroller around it, and a finger did not. On
  Photon the host armed nothing around a finger's candidate pan of a table, and on the web the viewport
  took every pointer (`touch-action: none`), so a table filling the width of a page at its last row left
  the page impossible to scroll with a finger, and a drag surface in a cell never got its drag. Both
  targets now move the nearest scroller around the table on each axis by the finger's travel along it
  less what the grid took, as a
  nested scroll does on iOS and Android, carry a flick of it on, read the finger against where the pan
  began so the page moving the table is no travel of the finger, and leave a press on a drag surface in a
  cell to that surface ([#1007](https://github.com/eQuantic/equantic-ui/issues/1007)). Proposed and
  archived through OpenSpec (`openspec/specs/table-viewport`).
- **2026-11-09 · A table below the top of its page ends where the page's visible part ends**: a table
  viewport asked to fill an axis with no bound took the whole visible extent of the scroller around it,
  so one that starts below the top of that scroller ended, its horizontal scrollbar with it, below the
  fold by however far down it starts, about 36 px on the dashboard's `/table` screen. It now takes what
  the scroller shows from where it starts in the scroller's content, and the whole extent when what is
  left is under half of it, on the web from the box the browser laid out and on Photon from where the
  scroller placed it, measured again once when that moved and kept for the next frame. The development
  log says which of the two it took ([#1006](https://github.com/eQuantic/equantic-ui/issues/1006)).
  Proposed and archived through OpenSpec (`openspec/specs/table-viewport`).
- **2026-11-09 · A served eqc keeps the project's compilation between saves**: the eqc the server
  keeps running loaded the project's compilation from nothing on every compile, every reference read
  and bound again. A build now starts from the compilation the one before it loaded and replaces in
  place the trees whose text changed, so the trees keep a cold load's order, and anything a cold load
  would read differently loads cold. A test holds a warm build to what a cold one writes after the same
  edit. Measured on the dashboard sample with the same instrument, which now records the load average
  of each run: eqc's part went from 4.2 to 7.9s (median 5.5s, load 35 to 38) to 3.1 to 5.3s (median
  3.6s, load 27 to 31), and the total from a median of 5.7s to 3.8s
  ([#1278](https://github.com/eQuantic/equantic-ui/issues/1278)). Proposed through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-09 · GTM consent follows every answer, and is kept where only the page's host can write it**:
  a plain `UseGtm` now waits for the visitor's consent (`WithoutConsent()` says otherwise); a grant turns
  on `analytics_storage` alone unless the app names more (`WithConsentGrants`); a denial after a grant
  turns every Consent Mode signal back to `denied` on the page; over HTTPS the
  answer is kept in `__Host-eq-consent`, which the browser, the server and the installer read alone there;
  and the installer's scripts write configured names as JSON string literals
  ([#1294](https://github.com/eQuantic/equantic-ui/issues/1294)). Proposed and archived through OpenSpec (`openspec/specs/consent`).
- **2026-11-09 · One component announces alike on every target, and the tests say where it does not**:
  `SemanticsParityTests` reads every public component beside the native suite (built with plausible
  arguments), every `PressableRole`, and curated cases with real content and opened disclosures, on the
  web through the component tester and on Photon through the host's semantics tree, and compares role,
  name, value, the five states and order. Its first run found 165 differences: 95 were the tester's own
  reading of the web, which now follows `aria-owns`, names a field by its title and placeholder, and reads
  a live region as the vocabulary's group; the rest are six families of real differences, filed as #1328
  to #1333 and written into a baseline that may only shrink, each entry citing its bug. It replaces
  `AnnouncementParityTests`, whose cases it carries
  ([#339](https://github.com/eQuantic/equantic-ui/issues/339)).
- **2026-11-09 · Production streams rebuilds only when the app asks**: under `dotnet watch`, hot reload is
  on in any environment but Production, which serves the relay only with `HotReload = true`
  ([#1297](https://github.com/eQuantic/equantic-ui/issues/1297)). Proposed and archived through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-09 · Server events take requests from the app's origins, and bound their streams**: the
  stream, a bind and a release now ask the origin rule the Server Actions and the uploads apply; a stream
  lives at most `MaxConnectionLifetime` and binds its topics again, each authorized again, on the next one;
  an instance holds at most `MaxConnections` streams; `ConfigureEndpoints` lets the app attach rate
  limiting or CORS to the three endpoints; and what a backplane delivers is written only when a frame can
  carry it ([#1292](https://github.com/eQuantic/equantic-ui/issues/1292)). Proposed and archived through
  OpenSpec (`openspec/specs/server-events`).
- **2026-11-09 · The security hardening review is written down**: `docs/SECURITY-REVIEW.md` reviews
  the shell and what it writes, Server Actions, uploads, server events, the hot-reload relay, the
  file-serving routes, the GTM installer, the image optimizer and the response headers on `main` at
  `2d97110f1`, says what holds in each with the line that shows it, and files every finding as an
  issue. Twelve are Bugs under #1174, #1286 to #1297. The two rated high, one in the shell and one in
  Server Actions, were tracked in private security advisories until 0.2.0-preview.68 fixed them,
  and are named by GHSA-222h-8rr5-gfrx and GHSA-f5p8-xvhw-4j43 (#1319, #1320)
  ([#1265](https://github.com/eQuantic/equantic-ui/issues/1265)).
- **2026-11-09 · The module route and the culture redirect answer right at their edges**: a module found in
  the local directory is served with 200, a missing one is answered in plain text that names nothing
  outside Development, and the redirect to a prefixed language writes its path encoded, where a path with
  an accent answered 500 ([#1296](https://github.com/eQuantic/equantic-ui/issues/1296)). Proposed and
  archived through OpenSpec (`openspec/specs/page-routes`).
- **2026-11-10 · A primitive's Equals answers by its type, a pair writes its own text, and a task can be made already ended**:
  bugs under #849 ([#904](https://github.com/eQuantic/equantic-ui/issues/904),
  [#905](https://github.com/eQuantic/equantic-ui/issues/905), [#910](https://github.com/eQuantic/equantic-ui/issues/910),
  [#956](https://github.com/eQuantic/equantic-ui/issues/956), [#957](https://github.com/eQuantic/equantic-ui/issues/957)).
  `1.Equals((object)1.0)` answered True and a byte's or a decimal's `Equals` failed the build: a new strategy answers
  every primitive's `Equals`, reading the other value's type before C# boxed it, and a value already held as `object`
  stays the limit #552 names. A `KeyValuePair` wrote `1,a` where .NET writes `[1, a]`, through every route into text,
  and `Task.FromException` and `Task.FromCanceled` failed the build. A reference tuple was already refused, and a test
  says so now.
- **2026-11-10 · A conflict a merge left in a page fails the docs guards**: a Bug under #1174
  ([#1351](https://github.com/eQuantic/equantic-ui/issues/1351)). A merge of the wiki committed git's conflict
  markers into `Upgrading.md` on master and every docs guard passed, since each reads what it is about and none
  whether the page is whole. `ConflictMarkerTests` now reads every page of the wiki in its five languages and every
  Markdown file git tracks here, and fails naming each marker's file and line; seven `=` count only where a title's
  Setext underline cannot stand. Proved on the wiki's commit before its fix, which fails at `Upgrading.md`, and on a
  conflict planted in `docs/README.md`. Proposed and archived through OpenSpec (`working-agreement`).
- **2026-11-10 · A date reads and builds as .NET does**: bugs under #849
  ([#807](https://github.com/eQuantic/equantic-ui/issues/807),
  [#952](https://github.com/eQuantic/equantic-ui/issues/952)). The reader took the numeric forms a culture writes;
  it reads a month's and a day's name now, in the culture's language and in English, two numbers, a clock alone as
  today's, `GMT`, and numbers white space sets apart, in the order the culture's patterns give, so `Jan 5` is 2005 in
  de-DE as in .NET; a word is read only where a word ends, as .NET's lexer reads it, and a time pattern's quoted word
  after the clock, bg-BG's `ч.` in Windows' data. `new TimeOnly` keeps its microsecond and checks every part. Proved by the conformance suite on
  both sides, 187 of 232 cases failing on main. A date in another calendar is read as a Gregorian one, which moved to
  #1191. Proposed and archived through OpenSpec (`runtime-dates`).
- **2026-11-10 · A descendant reacts to its control's state**: a hover inside an enabled `Pressable`
  is now the control's, as its focus and its press already were, up to a control nested in it, so
  the arrow of a button nudges with the pointer on its label; a box outside every control, or
  inside a disabled one, still hovers itself. Measured first: every hover a component here states
  inside a control sits on the control's own surface, so none changed where it applies, and the
  parity fixture swapped one class per such box. `BoxStyle.Foreground` and `StyleDiff.Foreground`,
  Flutter's `DefaultTextStyle` and `IconTheme`, hand a colour down to the text, icons, vectors and
  spinners that name none, resolved for the box's state; a text with no colour writes none on the web and
  inherits it, and the control's button inherits too. `Transform2D.FractionalTranslate`, Flutter's
  `FractionalTranslation`, moves a box by fractions of its own size. In Chromium the equantic.tech
  primary button built from the three draws its label in the surface's foreground in both themes
  (contrast 7.91 and 7.55 at rest), its arrow 2px over and its band from -130% to its far side on
  hover. A behaviour change: a `Hover` on a box inside a `Pressable` applies while the control is
  hovered; a box that should react to its own pointer there is its own control
  ([#614](https://github.com/eQuantic/equantic-ui/issues/614)). Proposed and archived through
  OpenSpec, in `interaction-states`.
- **2026-11-10 · Hot reload ends with its host, stopped or not**: a Bug under #1174
  ([#1375](https://github.com/eQuantic/equantic-ui/issues/1375)). Hot reload was disposed only when the app stopped,
  and disposing a host does not stop it, so a host disposed without being stopped kept watching its content root and
  kept its compiler, whose working directory is that root: a save there still started a rebuild, and Windows refused
  to remove the folder (#1366). A singleton the container disposes with the host's services now ends it too, and its
  `Dispose` runs once.
- **2026-11-10 · A face outside the theme is served at its identity, and a single-file app serves one it
  names only as text**: a page wrote each face outside the theme's stylesheet at its content-addressed URL,
  so every instance had to know which faces the deployment carries, and read it from the host's list of
  assemblies and a walk through references. A single-file app's host lists none of the assemblies its
  bundle carries, and a family that names its library only as text leaves no reference: measured with a
  web app published as a single file, the page declared nothing and the identity answered 404. Such a face
  is now named by its identity with the hash of its bytes (`/_equantic/fonts/<assembly>/<resource>?v=<hash>`),
  which any instance answers by loading the library by its name, as Photon reads it, and the scan is gone
  ([#1080](https://github.com/eQuantic/equantic-ui/issues/1080)). Proposed and archived through OpenSpec
  (`openspec/specs/font-faces`).
- **2026-11-10 · A hot-reload test stops its app before it removes the app's folder**: a Bug under #1174
  ([#1366](https://github.com/eQuantic/equantic-ui/issues/1366)). `HotReloadDecisionTests` disposed its app
  without stopping it, so hot reload, which is disposed when the app stops, kept its watchers on the content
  root and the MSBuild the running compiler asks, whose working directory is that root, and Windows refused
  to remove the folder: `test (windows-latest, rest)` went red now and then on pull requests that touch no
  hot-reload code. The cases now stop their app before disposing it.
- **2026-11-10 · A kept bun bundles every save, and writes what changed**: `ModuleBundler` keeps one
  bun process between bundles, started by the first and handed every later one through a worker eqc
  carries (`bun -e`), and a served eqc keeps one for the life of the server. Every entry point is still
  bundled every time, with splitting, so the chunks the pages share stay valid; what changed is what is
  written, a module, a chunk or a map only when its text changed (a map also when a map it composes with
  did), and only the maps written are composed. Measured on the dashboard sample at one load, bun's own
  work was the smallest part of the bundle: 30 to 44 ms inside a kept process, against 117 to 215 ms
  started anew from eqc, and 74 to 159 ms more composing every map. A bundle with no maps is byte for
  byte what bun's command line wrote, so a publish copies what it did
  ([#1280](https://github.com/eQuantic/equantic-ui/issues/1280)).
- **2026-11-10 · A production page loads no byte of the dev loop**: a Bug under #1174
  ([#1359](https://github.com/eQuantic/equantic-ui/issues/1359)). The boot imported the error overlay and the
  hot-reload state statically, about 30 KB of `src/dev/` in the runtime every page loads first, and only decided at
  run time to use them. The runtime is now two bundles: `runtime.js`, with no module of `src/dev/`, and
  `runtime.dev.js`, the same boot with the dev loop installed through one seam, and the server names the one a page
  imports in its import map, the dev one in Development and under hot reload. A production page downloads 30,491
  bytes less, 8,828 of gzip, and the served runtime's budget records it.
- **2026-11-10 · A pull request's push holds no macOS runner**: GitHub Free runs five macOS jobs at
  once, every push to a pull request held four of them, and on 2026-11-10 41 runs queued behind them
  while nothing merged and the `v0.2.0-preview.68` tag run waited. The four macOS jobs now run in the
  merge queue, on main, on tags and by hand, and a pull request's run reports them as skipped under
  their check names. The macOS runtimes left the `build-platform-runtimes` matrix to be skipped
  alone, with the legs' steps in a composite action
  ([#1385](https://github.com/eQuantic/equantic-ui/issues/1385)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-10 · A web save is announced once, and says why it hydrates or draws over**: a Bug under #1174
  ([#1373](https://github.com/eQuantic/equantic-ui/issues/1373)). The events of one save could straddle the start
  of its rebuild, and the debounce asked for a second rebuild after the first had taken the save; with no save to
  read a time from, it waited for an edit after it was asked, found none, and told the page to mount, so the page
  the first rebuild had reloaded into hydrating markup reloaded again and drew over it, about once in four saves of
  the `samples` job. A rebuild now answers only the saves made since the last one, an event for a path already gone no longer dates a save after its edit, and the server writes why each
  rebuild hydrates or mounts; the edit-to-view measurement records the frames each document heard, what the reload
  carried and whether the server rendered it, and names them when a save draws over. What it named last was itself:
  the server's markup already holds the edit, so the text is on screen at parse, and the boot says whether it
  hydrates only once the page's module arrives, which on CI's runners came after the measurement had read the
  document. It now reads the boot's verdict once the boot gives one: with 400 ms of latency in the browser, the
  old reading failed 4 saves of 4 that the boot hydrated, and the new one none.
- **2026-11-10 · A served eqc compiles again only the files a save can have changed**: with the
  compilation kept and a module written only when its text changed, a save still transpiled every file
  of the app, 132 on the dashboard sample. After a save that changed bodies alone, the build now
  compiles the files it changed, the files whose last compile read one of them, and the files whose
  last compile failed, and takes every other file as the build before compiled it, its strings handed
  to the catalogs again. A save that changes a declaration compiles every file. What a compile read is
  recorded as it reads it: every path from a symbol to syntax in the compiler goes through one
  accessor that notes the file, the two caches that keep an answer read from another file hand the
  read on, and a guard fails on a read that does not pass there. Measured on the dashboard sample with
  the same instrument: a save compiles 1 file of 132, eqc's part went from a median of 5.6s (load 56 to
  64) to 0.34s, and the total from the save to the frame from 5.8s to 0.6s, every warm run under a
  second, at a load average of 126 to 140
  ([#1281](https://github.com/eQuantic/equantic-ui/issues/1281)). Proposed through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-10 · A sorted set walks its tree as .NET does**: a Bug under #1174
  ([#766](https://github.com/eQuantic/equantic-ui/issues/766)). `SortedSet<T>.RemoveWhere` asked its
  predicate in the set's order, where .NET asks it breadth first through its red-black tree, so a
  predicate that keeps a record saw another order. The runtime's set held a sorted array; it holds .NET's
  tree now (`utils/sorted-tree.ts`), built by the same insertion, removal, copy and construction from a
  sorted array, and `new SortedSet<T>(collection)` takes .NET's path, sorting before it builds. Measured
  on main, 13 of the 14 conformance cases first fail there. Proposed and archived through OpenSpec
  (`runtime-collections`).
- **2026-11-10 · A component's guarded store starts as C# starts it, and a ref argument's element is taken once**:
  bugs under #1174. A component's property that keeps its store with `field` read undefined until something wrote
  it, and now starts at its initializer or its type's zero
  ([#1183](https://github.com/eQuantic/equantic-ui/issues/1183)). A `ref` argument counted from the end, and an
  array's element counted from the start whose receiver or position runs code, is read and written back through one
  receiver and position taken before the call, held in a temporary so an `await` among the arguments stays the
  function's own: `Twice(ref Get()[^1])` ran `Get` twice, and `Twice(ref a[i++])` stepped twice
  ([#1190](https://github.com/eQuantic/equantic-ui/issues/1190)). Proposed and archived through OpenSpec
  (`transpiler-classes`, `transpiler-expressions`).
- **2026-11-10 · A theme slot reaches a component in order**: what made a control look like itself
  was written in the component or in `Sizing`, which no theme reached. `IAppTheme` gains its first
  two component slots, `Controls` (the ladder) and `Button`, resolved in the plan's order (the
  family's slot, the theme's `Controls`, then the default, at the context's density), and
  `theme.With(…)` builds a theme from another with a slot laid over its own, member by member, and
  every other member forwarded.
  Every member of the theme now crosses to the browser, which found the code palette that never did
  (#936). `PhotonTheme` fills its slots from the ladder itself, so every page renders as before
  ([#1241](https://github.com/eQuantic/equantic-ui/issues/1241)). Proposed and archived through
  OpenSpec (`openspec/specs/theme-slots`).
- **2026-11-10 · A collection's negative count is refused with its value, and a value no enum member names
  crosses as the browser holds it**: bugs under #1174. `Queue<T>`'s and `Stack<T>`'s capacity and the
  `CopyTo` of a `LinkedList<T>` and a `HashSet<T>` throw through the guards' one writer, so `ActualValue` reaches
  C# where it was null, measured first on .NET 10 to keep `List<T>`'s and `HashSet<T>`'s own capacity checks,
  which carry none, as they are ([#1273](https://github.com/eQuantic/equantic-ui/issues/1273)). A non-flags
  enum's value that no member names crossed from the server as its digits in a string, where the browser holds a
  number or a BigInt, and the hydration spec now revives it, as a field, an element and a key
  ([#1238](https://github.com/eQuantic/equantic-ui/issues/1238)). Proposed and archived through OpenSpec
  (`runtime-collections`, `hydration-contract`).
- **2026-11-10 · An array is the array it is**: bugs under #849 ([#711](https://github.com/eQuantic/equantic-ui/issues/711),
  [#1159](https://github.com/eQuantic/equantic-ui/issues/1159)). A `T[]` behind `ICollection<T>` or `IList<T>` is marked at its conversion and
  refuses a change of its size as .NET's does. A method's `params` parameter on a twin the build writes is one array, so an array handed whole
  meets no argument cap and the callee holds the caller's array. A constructor's stays a rest parameter, which its overloads dispatch on (#1192).
- **2026-11-10 · Contrast levels resolve beside the theme mode**: a person who turns their system's
  contrast up gets PhotonTheme's More palette, one APCA level up and never below the WCAG 2 targets,
  with nothing written by the app. `ColorToken.Resolve` takes a `ContrastLevel` beside the mode, the
  web declares the theme's colour variables again under `prefers-contrast: more`, and Photon reads
  Increase Contrast on macOS and iOS and the contrast level on Android 14. The handoff's eighteen
  More values moved into `tokens.json`, pinned both ways, and the token and APCA gates run once per
  level ([#340](https://github.com/eQuantic/equantic-ui/issues/340)). Proposed and archived through
  OpenSpec (`openspec/specs/design-system`).
- **2026-11-10 · eqc writes a module only when its text changed, and removes what it stopped
  writing itself**: a compile rewrote every module, map and catalogue on every save, so every file's
  time moved with nothing in it changed. Each is now written only when its text differs from the
  file's. The SDK's prune of eqc's folder read a file older than the compile's start as one the
  compile did not write, which no longer held, and never ran for the eqc a running app keeps. eqc
  removes what it stopped producing itself, after it wrote the rest: the catalogues by the names it
  wrote, the bundle's modules, chunks and maps by what bun wrote. A save that changes one constant
  writes the one module that inlines it
  ([#1279](https://github.com/eQuantic/equantic-ui/issues/1279)). Proposed through OpenSpec
  (`openspec/specs/generated-files`).
- **2026-11-10 · The strict policy is proven in a real browser**: the five slices of #306 before it
  were each held by a unit test reading what the server wrote, and none asked a browser enforcing
  the policy. The dashboard sample turns `UseContentSecurityPolicy()` on, and a Playwright fixture
  loads every page it links to, by address and by navigation, failing on any
  `securitypolicyviolation` with its directive and source. Its A/B, an inline script without the
  nonce in the shell, failed it on every route
  ([#1270](https://github.com/eQuantic/equantic-ui/issues/1270)). Proposed and archived through
  OpenSpec (`openspec/specs/content-security`).
- **2026-11-10 · The extension publishes with vsce 4, through trusted publishing**: `@vscode/vsce`
  3.9.2 held `glob` 13.0.6, which GHSA-3g3m-2fjr-6pw4 reaches, and vsce 4.1.0 drops it. The tree went
  from 324 packages to 171. The same release ships `vsce publish --oidc`, so `publish-extension` now
  exchanges the job's token for a credential that lives fifteen minutes, and reads none of the four
  secrets it took, one of them a token the Marketplace retires on 2026-12-01.
  `check-publish-packages.sh` fails a workflow that brings one back
  ([#1271](https://github.com/eQuantic/equantic-ui/issues/1271)). Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-10 · The served runtime's growth since #1219 is measured, pull request by pull request**: the runtime
  went over its budget on `main` with no merge stopped by it
  ([#1357](https://github.com/eQuantic/equantic-ui/issues/1357)), so each of the 45 first-parent commits from
  #1219 to 0.2.0-preview.68 was bundled as `BundleRuntime` bundles it and measured as `ServedRuntimeBudgetTests`
  measures it, the method checked against the test's own 324,551 bytes. Seventeen merges touched the runtime and
  added 3,726 bytes of gzip in all, sixteen of them in proportion with what they delivered; #1338 crossed the
  ceiling. The one out of proportion is #1283's 370 bytes of dev-only code, which every production page loads,
  filed as [#1359](https://github.com/eQuantic/equantic-ui/issues/1359). The budget was recorded again by #1365.
  The table is `docs/SERVED-RUNTIME-GROWTH.md`.
- **2026-11-10 · The Wallet video lives in `promotion/`, with what makes it again**: the launch video
  of the Wallet sample (iOS, Android, the web and macOS in one continuous camera move, 4:5 and 9:16,
  with its own score) was made in EffectCraft and SoundCraft from recordings of the sample's tour
  mode, and its projects and scripts lived in a git-ignored folder and in drafts outside the
  repository. They move to `promotion/wallet-video/`: the motion project with every path relative to
  itself, the four recordings at 30 fps, the device bodies and the generator that reproduces them
  byte for byte, the score's session and the script that reproduces its notes, and the tools that
  record, trim and measure. Its README is the recipe. Renders and raw recordings stay out of git
  ([#1354](https://github.com/eQuantic/equantic-ui/issues/1354)).
- **2026-11-11 · 0.2.0-preview.68 released** from `0efe00df`: two security fixes, published as
  GHSA-222h-8rr5-gfrx and GHSA-f5p8-xvhw-4j43 (#1319, #1320), links and style elements that carry only
  what they may (#1286, #1295), an app that declares its icon once (#1240), component tests without a
  browser through `eQuantic.UI.Testing` (#1245, #1246), the Content-Security-Policy set in C# (#1266
  to #1269), a page that offers a file to save (#1022), and a web save rebuilt by a running eqc (#1274
  to #1276). Each break is on the Upgrading page. The tag's run was held by `test (windows-latest,
  rest)`, which failed four attempts in a row on #1366, a test that deleted its folder while the
  watcher still held it (fixed by #1374), and its macOS jobs waited hours behind 41 queued runs. The
  packages the tag's own run built were pushed by `publish-release.yml` (run 43001436651), which wrote
  the release page at 10:25Z, and the two advisories were published at 10:35Z with 0.2.0-preview.68 as
  the patched version
  *([v0.2.0-preview.68](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.68))*.
- **2026-11-11 · A component rebuilds when a value it depends on changes, and nothing else does**:
  E5's core on the element engine Photon runs. `InheritedComponent` hands its subtree a value, a
  component reads the nearest one through `context.DependOn<T>()` (or `Find<T>()` once), and when a
  parent's build places a value whose `UpdateShouldNotify` answers true, the components that read it
  build again in the same frame, a stateful one hearing it first in `OnDependenciesChanged()`. Each
  component position has a context of its own, which reads the frame's theme, density and type scale
  from its owner and registers its readers, so a density switch on Photon builds what reads the
  density instead of every component, and `InFlow` is read from the tree. `Navigator.Of(context)`
  sends a destination to the host of the component's tree, and the static navigator goes. The web and
  the server answer null until their element trees (#1395)
  ([#1095](https://github.com/eQuantic/equantic-ui/issues/1095)). Proposed through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-11-11 · A constructor's params parameter is the array it is**: a bug under #1174
  ([#1192](https://github.com/eQuantic/equantic-ui/issues/1192)). A constructor's `params` stayed a rest parameter
  after #1159 made a method's an array, so `new Bag(items)` spread the array past an engine's argument cap and the
  constructor got a copy. The site packs what a call lists and passes an array whole as it is, from the bound tree,
  and the twin counts the parameter as the one argument it is, which also lets a `params` constructor stand beside
  another of the same count, refused with EQ1009 before. A type of the SDK's own keeps its rest parameter. Proposed
  and archived through OpenSpec (`transpiler-bcl`, `transpiler-expressions`).
- **2026-11-11 · A contributor takes an issue by assigning it, and the sessions leave it alone**: a
  friend of the owner joins with write access, and the repository had been run by its owner and the
  owner's agent sessions alone. Every issue starts assigned to the owner's account, which the
  sessions work as, so the Workflow section of `CLAUDE.md` and `AGENTS.md` now says an issue assigned
  to anyone else is that person's, and so is one labelled `good first issue`: no session starts it or
  pushes to its branch. `CONTRIBUTING.md` says the same, installs the iOS and Android workloads the
  whole solution needs (the guide had said the SDK alone was enough), says what to build on Linux and
  Windows, where the iOS shell does not build, and states the `samples` job and the merge queue as
  they are ([#1415](https://github.com/eQuantic/equantic-ui/issues/1415)).
- **2026-11-11 · A merge group the queue discarded has its run cancelled**: the queue discards a group
  when an entry ahead of it fails or leaves, and its run stayed queued. Its ref was unique, so the
  CI's concurrency never cancelled it. At 18:58Z, 11 such runs waited beside the 5 live groups' runs
  for the plan's 5 macOS runners, and #1378 timed out of the queue twice. Every merge group's run,
  every push to main and a run by hand now cancel the merge-group runs whose ref the queue deleted and
  whose commit is not on main, the sweeping run's own last
  (`scripts/cancel-discarded-merge-groups.sh`, in the new `discarded-merge-groups` job). A live group
  keeps its ref, a merged one is on main, and neither is touched; a lookup that fails any other way
  cancels nothing. The sweep is not a required check, and the ruleset does not change
  ([#1446](https://github.com/eQuantic/equantic-ui/issues/1446)). Proposed through OpenSpec, in
  `working-agreement`.
- **2026-11-11 · A downcast to a runtime node over a base the server keeps keeps its type**: a bug under #1174 on
  the 1.0 critical path ([#1396](https://github.com/eQuantic/equantic-ui/issues/1396)). #1350 dropped a downcast's
  type for a type kept on the server, and counted a class whose base is `[ServerOnly]` as one, which is right for an
  app's class and wrong for a type of the runtime, which carries a twin of its own: `((Pressable)node).Child` was
  written `node.child`, which `tsc` refused 24 times in the element engine's `ChildSlots`. A type of the runtime now
  drops the cast only where it is itself `[ServerOnly]`. Proposed and archived through OpenSpec
  (`transpiler-classes`).
- **2026-11-11 · An array of an enum is typed as the enum crosses**: bugs under #849
  ([#1064](https://github.com/eQuantic/equantic-ui/issues/1064), [#1065](https://github.com/eQuantic/equantic-ui/issues/1065)).
  A field typed as an array of an enum named the enum's C# name, `static get notACellsCommand(): CodeCommand[]`,
  which no module exports, so the runtime's `tsc` refused the library's twin: the swap to what an enum crosses as
  looked inside a generic's arguments and never inside an array's element. It now does, at any depth, so
  `TypeRole[]` is `TypeRoleValue[]` and an app enum's array `string[]`. A component's `ColorToken` field, which
  #1142 already declares definitely assigned, is pinned as the issue asked. Proposed and archived through OpenSpec
  (`transpiler-classes`).
- **2026-11-11 · A generated shader names no machine**: `scripts/generate-shaders.sh` handed `slangc` the shader's
  absolute path, so every `#line` of the committed `Sdf.metal` that names its source named the generating machine's
  folder, a home folder included, and each regeneration elsewhere was a diff of path lines. The generator now runs
  from the shader's folder and hands the source by its name, the outputs were regenerated by the script (the
  SPIR-V byte for byte the same), and `GeneratedShaderPathTests` fails on a path only one machine has, in any
  generated output ([#1416](https://github.com/eQuantic/equantic-ui/issues/1416)).
- **2026-11-11 · A Paste an app binds to a key of its own pastes on the web**: a Bug under #601
  ([#1028](https://github.com/eQuantic/equantic-ui/issues/1028)). The web reads the clipboard only later,
  in the browser's paste event or through `navigator.clipboard.readText()`, so a Paste bound to any key the
  browser does not paste on found nothing to read. `ITextClipboard` reads asynchronously now, as Flutter's
  `Clipboard.getData` does (`ReadAsync` replaces `Read`), the code editor, the sheet and Photon's text field
  paste what arrives, and on the web a paste key waits for the paste event while any other key reads through
  the Clipboard API.
- **2026-11-11 · A pressed destination previews its pill**: the navigation bar and the rail pressed the pill
  into SurfaceSubtle, the colour B4 gives the hover ([#1254](https://github.com/eQuantic/equantic-ui/issues/1254)).
  The pill of every destination but the selected one is now pressed into the selection's own pill at 40%, on the
  web and on Photon, pinned by `PressedFillPlacementTests` and `PressedFillPlacementRealizerTests`. The hover the
  handoff asks for is not added: a box's hover is the box's own, so the pill would light only under the pointer
  and not across the destination ([#1456](https://github.com/eQuantic/equantic-ui/issues/1456)). The filter chip's
  half is [#1460](https://github.com/eQuantic/equantic-ui/issues/1460): the handoff's frames draw the unselected
  filter chip outlined, so its press is not fixed without its rest.
- **2026-11-11 · A render's channels are handed to it**: the web's style, gradient and face sinks, the
  expansion scope, the reported density and the link policy were six `AsyncLocal`s the server armed
  around a render, which any code in the request's flow could read or overwrite. They are one
  `RenderChannels` now, made for each prefetch round and each discovery and handed to
  `MarkupHost.Lower`. The escape hatch's bridge, inside an `HtmlElement`'s `Render()`, which takes no
  parameter, reads them where the server arms them around such a page, the one web channel left in the
  flow. Every `AsyncLocal` the source keeps is named with its reason in a list that may only shrink, and
  two requests drawn at once each write their own page. The SSR fixtures and the hydration payload are
  unchanged ([#1404](https://github.com/eQuantic/equantic-ui/issues/1404), under
  [#1094](https://github.com/eQuantic/equantic-ui/issues/1094)). Proposed and archived through
  OpenSpec (`openspec/specs/element-tree`).
- **2026-11-11 · An app's Equals is always asked, and two delegates compare by target and method**: bugs under #849
  ([#979](https://github.com/eQuantic/equantic-ui/issues/979),
  [#980](https://github.com/eQuantic/equantic-ui/issues/980),
  [#962](https://github.com/eQuantic/equantic-ui/issues/962),
  [#959](https://github.com/eQuantic/equantic-ui/issues/959)) and under #565
  ([#687](https://github.com/eQuantic/equantic-ui/issues/687)). A value compared with itself answered at a reference
  check almost everywhere, so an `Equals` the app wrote never ran there; it runs every time .NET runs it, and only a
  record's synthesized `Equals` keeps the check. Every route a comparison takes, a collection, a tuple, an anonymous
  object and a contract, meets the server-only fence (EQ2010). A call through `IEquatable<U>` in generic code reaches
  the method it binds. A generic record keeps its closed type where generic code builds it, at its zero and from the
  wire. Two delegates over one target and method are one function, so `==` and `-=` find a handler made again.
  Proved by the conformance suite on both sides. Proposed and archived through OpenSpec (`transpiler-expressions`,
  `transpiler-records`, `client-boundary`).
- **2026-11-11 · An app's own service reaches the browser from its registration in `Program.cs`**: a
  component that took an app service through its constructor rendered on the server and on Photon and
  threw at hydration, since the browser's container held only the SDK's capabilities and no API an app
  writes could register anything there. eqc now reads the app's `AddSingleton`, `AddScoped` and
  `AddTransient` registrations, its referenced projects' included, and every place browser code
  resolves such a service provides the registered class, built as the container builds it, so the
  first module to resolve it registers the one instance the others find. A registration crosses only
  where the browser resolves its service, and one the browser cannot build is EQ2116 at the build. The
  message a missing service throws names that API instead of a host that had none
  ([#1335](https://github.com/eQuantic/equantic-ui/issues/1335)).
- **2026-11-11 · An event declared with accessors lowers to them, and += composes a delegate**: a bug under #849
  ([#746](https://github.com/eQuantic/equantic-ui/issues/746)). The emitter knew only field-like events: an event
  declared with `add` and `remove` had no twin, and a subscription wrote a key of its name the accessors never read,
  so a handler subscribed through an interface's explicit event was never raised (.NET 105, the browser 5). Such an
  event is now two methods of its twin, `$add$` and `$remove$` with its name, a subscription calls what the event it
  binds has, and the runtime chooses for an interface's, an abstract or a virtual one. Beneath it, `+=` on a delegate
  field was emitted literally, so the field held the text of its handlers; it now composes the invocation list, as
  on an event. Proposed and archived through OpenSpec (`transpiler-classes`).
- **2026-11-11 · An initializer evaluates a call's arguments as written**: a bug under #849
  ([#1201](https://github.com/eQuantic/equantic-ui/issues/1201)), left by #1071. A field's or a property's
  initializer had nowhere to declare the temporaries that evaluate named arguments in the order written, so
  `public string Value = Calls.Pair(b: Seq.Int(2), a: Seq.Int(1));` ran `Seq.Int(1)` first in the browser. An
  initializer is now converted in a scope of its own, and the arrow that declared what it declares holds what it
  binds too; C# never lets an initializer await, so the arrow costs nothing the other lowerings avoided it for. An
  object initializer and a null-conditional in an initializer bind there as well, and seven twins of the runtime's
  transpiled libraries changed with them, running alike. Proposed and archived through OpenSpec
  (`transpiler-expressions`).
- **2026-11-11 · Every shipped control is pinned at every variant, size and density**: the variant
  matrix of #294's production-ready line. The components are derived from the build output, through a
  catalog the semantics parity fixture (#339) now reads too. Each is drawn at every `Variant` and
  `SizeVariant` it accepts (through its widest constructor, or a property an author sets) and at both
  densities: 63 controls, more than 400 cells. Every cell is pinned three ways: the markup and the
  atomic rules the web lowers, what a screen reader hears, and every box Photon lays out. The pins are
  rewritten by `EQ_UPDATE_VARIANT_MATRIX=1`. The 105 cells that cannot exist are a baseline that may
  only shrink, each with its reason: a control with no variant or no size, and `TextInput` at `Small`,
  which it refuses. A new control joins with no edit to the test. To read the rules, `ComponentTester`
  gained `Css`, the atomic stylesheet its frame is written against, which an app's tests can read too.
  ([#1247](https://github.com/eQuantic/equantic-ui/issues/1247)). Proposed through OpenSpec, in
  `component-testing`.
- **2026-11-11 · A code surface is read as a field holding its text**: on the web a code surface's door
  was an empty `textarea` and the text it drew was read as lines of their own, and on Photon the code
  field carried no value, so its text was not read at all. The vocabulary now says what a reader hears a
  code surface hold (`ICodeSurfaceModel.Reading`, a `TextReading`): the code engine answers the lines
  around the caret, ten on each side, with the selection in them, and the formula bar and the name box
  what they show. The web writes it as the door's content, keeps the door's value and selection in step
  after each render (never during a composition) and hides what the surface draws, and Photon gives the
  field the text as its value. The spreadsheet's door holds what the grid says now, as Photon's field
  does ([#1333](https://github.com/eQuantic/equantic-ui/issues/1333)). Proposed and archived through
  OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-11-11 · A code block's problem of no width draws nothing**: the server measures every
  column of a code block as 0 wide, so a problem's wave was a drawing of no width, which `Drawing`
  refuses, and the dashboard sample's `/code` lost its server markup on every request.
  `CodeBlock.Marks` now skips a mark of no width, the hint's dots aside, and the browser draws the
  block again with its waves ([#1367](https://github.com/eQuantic/equantic-ui/issues/1367)).
  Proposed and archived through OpenSpec (`openspec/specs/code-diagnostics`).
- **2026-11-11 · An adaptive node switches at its own thresholds on every target**: the web gated an
  `AdaptiveNode`'s arms with the node's own `MediumFrom` and `ExpandedFrom`, while Photon's layout and the
  element tree resolved them by the window's size class, at the spec's 600 and 840 dp, so the dashboard's
  payments page (`ExpandedFrom = 1024`) drew its grid on Photon between 840 and 1024 dp where the web
  stacked it, and an arm the web showed could be one no element held. The element tree's owner is now
  handed the window's width and Photon's layout reads it, both resolving the arm with `ResolveWidth`;
  `AdaptiveNode.Resolve(WindowSizeClass)` and `LayoutContext.SizeClass` are gone. A test holds the element
  tree, Photon and the web's gates to the same arm at 900 dp and at the six widths #735 measured, and five
  of the seven fail with the size-class rule put back
  ([#1465](https://github.com/eQuantic/equantic-ui/issues/1465),
  [#735](https://github.com/eQuantic/equantic-ui/issues/735)). Proposed and archived through OpenSpec
  (`openspec/specs/adaptive-layout`).
- **2026-11-11 · Hydration gives the server's elements the browser's attributes and text**: a page
  that decided an attribute from a capability's availability kept the server's answer for good. The
  server resolves every capability to its absent realization, so a button gated on
  `IFileSaver.IsAvailable` was served disabled, and hydration adopted the element as it was while
  keeping the client's tree as the one the DOM reflected, so no later render ever corrected it. The
  reconciler's `hydrate` now diffs each adopted element's attributes against the client's with the
  render's own `updateAttributes`, keeps the framework's `data-eq-*` markers the client does not
  name, and writes the client's text over a text node. Measured on the dashboard sample's
  `/recovery-codes` in a browser: served `disabled`, enabled after hydration, and still disabled with
  the old runtime ([#1302](https://github.com/eQuantic/equantic-ui/issues/1302)). Proposed and
  archived through OpenSpec (`openspec/specs/hydration-contract`).
- **2026-11-11 · The code engine asks again past a complete answer, and keeps a problem at a line's end**:
  a complete answer was filtered for a word it never covered, so ⌃Space at the end of `Col` and Backspace
  left out what the provider offers for `Co`. The completion now asks again, as the list opened, each
  provider whose complete answer the word no longer extends
  ([#1016](https://github.com/eQuantic/equantic-ui/issues/1016)). A problem of no width went with a line
  written right after it, at the document's end by a move and anywhere by Enter at a missing semicolon. A
  problem of no width now stays in front of an insertion that begins with a line break, while a snippet's stop,
  a caret and a place to go back to still follow what is typed at them
  ([#1059](https://github.com/eQuantic/equantic-ui/issues/1059)). A diagnostics test waited for its answer by
  waiting for its queue to hold anything, and the queue already held the folding's first answer: it now
  drains that first. A probe saw the answer's continuation come after the await in 1 of 300 runs, where
  the old wait ended without it, and the fixed test passed 100 of 100 runs under load ([#1298](https://github.com/eQuantic/equantic-ui/issues/1298)).
  Proposed and archived through OpenSpec (`openspec/specs/code-completion`, `openspec/specs/code-diagnostics`).
- **2026-11-11 · The web reads a tooltip, a group and a field's message as Photon does**: three
  differences the semantics parity fixture named. A closed tooltip, hidden with opacity alone, stayed
  in the web's reading order ([#1329](https://github.com/eQuantic/equantic-ui/issues/1329)): its panel
  now carries `visibility:hidden` at rest. A table view read as a group gave its cells band by band on
  the web ([#1331](https://github.com/eQuantic/equantic-ui/issues/1331)): one owner now orders them row
  by row, as Photon reads them. A field's message was written twice on the web and never announced on
  Photon ([#1332](https://github.com/eQuantic/equantic-ui/issues/1332)): `TextInput` draws it in a
  `LiveRegion`, and the web's description twin is hidden. The parity baseline is 23 entries shorter. Proposed
  and archived through OpenSpec (`openspec/specs/screen-reader-parity`, `openspec/specs/table-viewport`).
- **2026-11-11 · Navigation and collections read their theme slots, and the document's style is one**:
  six slots join `IAppTheme`: `Navigation` (Tabs, BottomNavigation, NavigationRail, AppBar, Breadcrumb,
  Pagination and PageIndicator), `List` (ListItem, List, Divider, Accordion and SwipeableRow), `Table`
  (Table and DataTable), `Badge` (Badge, Avatar and EmptyState), `Calendar` (Calendar and DatePicker)
  and `Markdown`. What each of the twenty components wrote that is look moved into its family's slot,
  and `MarkdownStyle` became `MarkdownTheme`, which a document's own `Style` still comes ahead of, member
  by member. `PhotonTheme` fills the six with what the components drew, so its pins are byte for byte.
  A colour that is one of its roles it leaves null, the Button's outline and quiet fill included, so the
  component reads the role itself and a theme that recolours the role recolours it. `MaterialTheme`
  fills the four Material 3 specifies, so a page under it now draws an 80dp
  navigation bar of 64 by 32 indicators, a 64dp top app bar, 56dp list items, a 6dp small badge and
  40dp days. With E6a to E6c, every family of the plan's table has its slot, which is #938's
  done-when ([#1244](https://github.com/eQuantic/equantic-ui/issues/1244)). Proposed and archived
  through OpenSpec, in `theme-slots`.
- **2026-11-11 · The surfaces, menus, notices, progress and cards read their theme slots**: E6c, the
  third slice of the theme slots. `IAppTheme` gains `Modal` (Dialog, BottomSheet, Drawer), `Menu`
  (Popover, Menu, Tooltip), `Notice` (Toast, Banner, CookieConsent), `Progress` (ProgressBar,
  PullToRefresh, Skeleton) and `Card`, each a record with every member optional that holds what its
  components wrote as constants. `PhotonTheme` fills them with the sizes its components always had and
  `MaterialTheme` with Material 3's specifications, and they cross to the browser with the theme. A
  colour one of the theme's roles already gives stays null in both themes, as E6b's rule has it: under
  `PhotonTheme` the tooltip, the toast, the progress track, the skeleton, the filled card and the
  sheet's handle read the role, so a theme that recolours `TextPrimary` or `SurfaceSubtle` recolours
  them too. The
  surfaces' slot is `Modal` rather than `Surface`, because the theme's JSON already writes the surface
  colours under `surfaces`, and the browser would have read one over the other
  ([#1243](https://github.com/eQuantic/equantic-ui/issues/1243)). Proposed through OpenSpec
  (`openspec/specs/theme-slots`).
- **2026-11-11 · The roadmap gives the pace by the priorities the board holds, and an issue is created
  whole**: every session had moved to 1.0 and the bug sweep, and the plan still gave each epic the
  share of the pace it delivered over the last four weeks, 18% for 1.0, which put 1.0 on 2026-12-03
  against 2026-11-15 with the pace on it. A lane now ranks by the milestone of the issue it works
  next, then by its epic's Priority, and the lanes that rank first take the whole pace; work under way
  sits in the current sprint. The board had the Priority field and none of its thirteen epics used
  it, so an issue is now created whole or not at all: `scripts/new-issue.py` refuses one with no type,
  no parent under an epic or no points, or an epic with no priority, and a session's hook refuses the
  other ways of creating one. The window of the pace was measured against 7 and 14 days and kept
  ([#1429](https://github.com/eQuantic/equantic-ui/issues/1429),
  [#1430](https://github.com/eQuantic/equantic-ui/issues/1430)).
- **2026-11-11 · The browser keeps a node's state on its position**: the seven attributes the browser found a
  node by after a render carried the node's lowering path, and what the after-passes remembered (a scroll
  view's applied offset and honoured request, an `InView`'s observer and last report, a canvas's observer,
  a table's last report, the code editor's last reveal) lived in module maps keyed by it or on the DOM
  element the reconciler reuses, so a node that took another's place inherited it. Now the attributes carry
  the integer id of the node's position, the state lives on the position and leaves with it, and the
  engine takes its ids from a count every owner of a document shares (`ElementIds`), so two roots never
  give one id twice ([#1454](https://github.com/eQuantic/equantic-ui/issues/1454), E3b-2 of
  [#1128](https://github.com/eQuantic/equantic-ui/issues/1128)). Found on the way: eqc tests an interface
  as a null check ([#1464](https://github.com/eQuantic/equantic-ui/issues/1464)). Proposed and archived
  through OpenSpec (`openspec/specs/element-tree`).
- **2026-11-11 · The e2e suite passes on main again**: five of its thirteen cases failed unnoticed, since CI does
  not run it (#286), and each was the stale side ([#1369](https://github.com/eQuantic/equantic-ui/issues/1369)).
  The two passkeys cases staged their outage with a glob of the actions endpoint's path, which the culture
  query the address has carried since #1194 never matched. The two identity cases compared the server markup with
  the page after the density switch #688 brought in, which re-renders a first visit at the pointer's density by
  design; they now let the density settle first. The Link case waited for hint copy #1072 rewrote, and now waits
  for the sheet's grid. Thirteen of thirteen, against the dashboard in Chromium.
- **2026-11-11 · The element engine runs in the browser**: the last slice of E3a. The engine written once
  in C# leaves `[ServerOnly]`, and its modules are committed in the runtime beside the code editor's and
  the spreadsheet's, pinned byte for byte and accepted by the runtime's `tsc`. Twelve cases the C#
  engine is held to run again on the transpiled engine with the same components and steps, and the two
  traces are equal: retention by type and key, keyed and unkeyed moves, a type change, the build order,
  two siblings with one key, one instance at two positions, InFlow, and a frame value only its readers
  rebuild for. The inherited value's position crosses too, and the runtime's context reads a position's
  frame from its owner, as C#'s does since [#1412](https://github.com/eQuantic/equantic-ui/pull/1412).
  They found two gaps, both
  closed: the browser's `UiComponent` had no `AdoptConfig` default, and a library class extending a
  sibling read its base off the runtime's aggregator before the barrel had loaded. The stateful
  component's `Place` and `Leave` became `EnterPosition` and `LeavePosition`, which eqc refuses as an
  app member's name. Nothing in the browser drives the engine yet; E3b does
  ([#1301](https://github.com/eQuantic/equantic-ui/issues/1301), closing
  [#1127](https://github.com/eQuantic/equantic-ui/issues/1127)). Proposed and archived through
  OpenSpec, adding a requirement to `element-tree`.
- **2026-11-11 · The form controls read their theme slots**: five slots join the control ladder and
  the Button on `IAppTheme`: `IconButton`, `Input` (TextInput, SearchField, Select and TimePicker),
  `SelectionControls` (Checkbox, RadioGroup, Switch and Slider), `Segmented` (SegmentedControl and
  Stepper) and `Chip`, with `DensityPair` for the sizes a selection control varies by density alone.
  What each control wrote that is look moved into its slot: sizes, paddings, gaps, border widths,
  radii, elevations, the label's type and the colours it chose itself. A colour straight from
  `Colors(variant)` stays there, and behaviour stays in the component. Each control reads its
  family's slot, then the theme's `Controls`, then its own default, at `context.Density`.
  `PhotonTheme` fills the slots with what the controls drew, so the pinned outputs under it are byte
  for byte. `MaterialTheme` fills them from Material 3's specifications, so a page under it now draws
  a 40dp icon button, a 56dp text field whose 1dp outline grows to 2dp, an 18dp checkbox, a 20dp
  radio, a 52 by 32 switch, a 40dp segmented button and a 32dp chip. The plan's `Selection` slot is
  `SelectionControls`, since `IAppTheme.Selection` is the colour of selected text, and the chip's
  label is four plain members rather than a `TypeStyle`, since the configuration binder walks the
  theme (#1398) ([#1242](https://github.com/eQuantic/equantic-ui/issues/1242)). Proposed and
  archived through OpenSpec, in `theme-slots`.
- **2026-11-11 · The pipeline runs what a change can affect, and a push to main cancels the run it
  replaces**: since the merge queue, every merge is a push to main whose run repeats the suite the
  queue had just run on the same tree, and on 2026-11-11 a merge group waited for macOS behind twelve
  of those runs, eleven already superseded. A push to main now cancels the run of the push before it.
  And a `changes` job classifies each pull request and merge group with `scripts/ci-changes.sh`: a
  change to documents runs only the test groups that read documents (`web` and `rest`) and the
  guards, a change to the VS Code extension only builds the extension, and anything else, or anything
  the classifier cannot read, runs everything. The 18 required checks report under their names
  whatever runs ([#1421](https://github.com/eQuantic/equantic-ui/issues/1421)).
- **2026-11-11 · The principles that decide designs, and how a change is proved, are written in the
  repository, and Copilot reviews with them**: a contributor besides the owner joined, and the rules
  that decide designs here had been learned over months and kept in the owner's head and in the
  private memory of the owner's agent sessions: some in `CLAUDE.md`, others in passing in audits and
  plans, a few nowhere. `docs/PRINCIPLES.md` now states fourteen, each with the case it came from and
  the test that holds it where one does, and `docs/PROVING.md` thirteen lessons on proof, from the A/B
  both ways to .NET as the oracle. GitHub Copilot, whose review the ruleset requires on every pull
  request, had no instructions; `.github/copilot-instructions.md` and four path-specific files (the
  compiler, the web, the vocabulary and the native track) give it the same rules, each under the
  4,000 characters its review reads, which `CopilotInstructionsTests` now holds along with each area
  file's `applyTo`. `CLAUDE.md`, `CONTRIBUTING.md`, `docs/README.md` and the
  OpenSpec proposal and task rules point to them
  ([#1418](https://github.com/eQuantic/equantic-ui/issues/1418)).
- **2026-11-11 · The server draws a write-once page through an owner for the request**: each
  prefetch round was a page built anew, with the loaded fields written onto the fresh instance by
  name. The request now keeps a structural `MarkupHost`, each round is a frame of one tree, and only
  the positions that loaded build again, with the instance that loaded; a client navigation's
  discovery runs the same rounds. The rounds are one
  implementation the component tester runs too (`ServerDataRounds`), and `MarkupHost` replaces the
  provisional `WebRealizer.LowerFrame`, writing hydration's unmeasured mark from a measurer that notes
  which build asked. The SSR fixtures and the hydration payload are unchanged
  ([#1403](https://github.com/eQuantic/equantic-ui/issues/1403), under
  [#1094](https://github.com/eQuantic/equantic-ui/issues/1094)). Proposed and archived through
  OpenSpec (`openspec/specs/element-tree`).
- **2026-11-11 · A Photon app's theme is chosen with UseTheme alone**: `PhotonOptions` held the theme,
  and the configuration binder's generator walked it through every record the theme's slots hold, so a
  slot with a `TypeStyle` member wrote code that did not compile in the Photon host. The theme leaves
  the bound options, `UseTheme` keeps it, `PhotonApplication.Theme` carries it to the shells, and the
  host no longer suppresses the binder's warnings
  ([#1398](https://github.com/eQuantic/equantic-ui/issues/1398)). Proposed through OpenSpec
  (`openspec/specs/design-system`).
- **2026-11-12 · A branch is named when it is created, and a contributor can create an issue**: a Task under #160
  ([#1498](https://github.com/eQuantic/equantic-ui/issues/1498)), split from #1493. A branch is `<type>/<slug>` and a
  squash merge keeps no head ref, so a session's hook now refuses the creation of a branch of this repository named
  otherwise, reading the line as the shell does and following `cd` and `-C` to the tree git runs in; a name that
  exists, another repository and what it cannot read pass. Its self-test runs the hook itself in a repository made
  for it, in CI. `scripts/new-issue.py` read the issue types from the organization, which answers null to an account
  outside it, so a contributor's run stopped at a TypeError: it reads them from the repository. Proposed and archived
  through OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-12 · A module that constructs the build context imports its class**: a Bug under #1174
  ([#1475](https://github.com/eQuantic/equantic-ui/issues/1475)). eqc imported the build context under its
  annotation's name, `BuildContext`, for every reference, so a module that constructed one wrote
  `new ComponentContext(…)` with nothing to name, which `tsc` refused and the first build threw on. The
  scanner asks the bound tree how each name is used: a construction or a static member imports the class,
  `ComponentContext`, and an annotation the interface, as before. The element engine builds a context per
  position since #1412, and crosses to the browser in #1405.
- **2026-11-12 · A dependent inside a layer builds in the frame the layer opens**: a component that reads an
  inherited value through DependOn built one frame late when the value sat inside an overlay's layer and changed in
  the frame the layer was shown, because the realizer builds a layer after the frame's build phase and a dependent
  marked then waited for the next frame ([#1413](https://github.com/eQuantic/equantic-ui/issues/1413)). It now builds
  in the layer's BuildDeferred, by depth, before the layer is laid out, and no frame is asked for after it. Pinned in
  InheritedComponentTests.
- **2026-11-12 · A dirty element in the browser lowers its own subtree**: a nested component's `setState`
  built only its own element, but the page then lowered all of itself and the reconciler read the whole
  page. Each component's position now keeps what it lowered to and what it lowered with, and a render the
  page's owners asked for lowers the components that built alone, does again what their parents did to
  their root (refusing what it cannot say exactly), and patches only the DOM they drew. A component a
  parent read or walked into is lowered with the nearest component above it, the page in the end. The DOM a
  patch leaves is the DOM a whole lowering leaves ([#1455](https://github.com/eQuantic/equantic-ui/issues/1455),
  E3b-3 of [#1128](https://github.com/eQuantic/equantic-ui/issues/1128)). Proposed and archived through
  OpenSpec (`openspec/specs/element-tree`).
- **2026-11-12 · A for head's variable keeps the type C# declared**: a Bug under #1174
  ([#1483](https://github.com/eQuantic/equantic-ui/issues/1483)). `for (Element? at = this; …; at = at.Parent)`
  was written `let at = this`, which TypeScript types as the polymorphic `this` and then refuses the walk up to
  the parent. The head's declarators are written as a local declaration writes them, and a declaration C# made
  nullable, or one initialized with `this`, says its type though the initializer has the same one.
- **2026-11-12 · A gesture on the web reads the space its surface's offset moves in**: three Bugs under #166
  ([#1195](https://github.com/eQuantic/equantic-ui/issues/1195), [#1204](https://github.com/eQuantic/equantic-ui/issues/1204),
  [#1492](https://github.com/eQuantic/equantic-ui/issues/1492)). The web read a drag and a dismiss on the screen, where
  Photon reads them in the surface's own space since #734. Measured in Chromium 145: a horizontal track in a box turned
  a quarter heard nothing along itself, a track turned by its own transform jumped to its end, a row under a parent at
  `scale(2)` was drawn 80px away for a 40px move, and a sheet under the same scale was dismissed by 120px on the screen.
  Both controllers now read every point through the inverse of the ancestors' transforms the press found, keep the
  slop on the screen, and a normalized drag divides by its untransformed box. Photon's own case of a surface turned by
  its own transform is pinned beside them. Proposed and archived through OpenSpec (`openspec/specs/gestures`,
  `openspec/specs/transformed-surfaces`).
- **2026-11-12 · A macOS window gives back what each frame was handed**: the macOS window runs its own
  event loop, and nothing drained an autorelease pool around its turns, so every frame left its
  drawable, its command buffer, its render pass descriptor and the GPU's render context behind for as
  long as the window ran. With `OBJC_DEBUG_MISSING_POOLS=YES` the Objective-C runtime counted them: 122
  of each after 122 frames, 482 after 482. Each turn now drains its own pool, and the camera's calls on a
  pool thread bring one, through one `AutoreleasePool` in the Apple shell. `scripts/check-frame-pools.sh`
  runs the desktop sample for 120 frames with the report on, in the macOS samples job, and fails when
  the loop's thread, told apart as the one that reports the window, left a frame's drawable or render
  pass descriptor behind: 244 over 122 frames on the loop without the pool, none with it. It also fails
  on a run that presented fewer frames, that the runtime reported nothing of, or whose window no thread
  reported. Found while measuring
  [#1473](https://github.com/eQuantic/equantic-ui/issues/1473), whose freeze it does not cure: the
  macOS runner stops answering during the first edits after the build with or without the pool, the
  host's caches, Spotlight's indexing or the build's load let fall first. What #1473 gets here is the measurement saying how far an edit
  it did not see drawn got, quoting dotnet watch and the app after the save
  ([#1506](https://github.com/eQuantic/equantic-ui/issues/1506)). Proposed and archived through
  OpenSpec, adding a requirement to `native-app-lifecycle` and one to `hot-reload`.
- **2026-11-12 · A new key is made without a pass over the old list**: the element engine looked each keyed member up
  in the old members' table and, when the table did not hold its key or held it for a member of another type, passed
  over every old member for one it could never match, so a list whose keys, or whose members' types, all changed cost
  a pass per member. Replacing 10,000 keys cost 2,457 ms on .NET against 2.4 ms to build them, and 2,726 ms against
  1.3 ms on the transpiled engine. It now costs a few times the build, held by a ruler of the ratio on both engines,
  and a new key inserted at the front, or every key replaced, is pinned on both sides to keep no other key's state,
  as it already did
  ([#1505](https://github.com/eQuantic/equantic-ui/issues/1505)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-11-12 · A save after eqc died never hangs**: a save that finds eqc dead releases it outside the compiler's
  gate, where releasing it under the gate waited on the process's exit event while that event waited on the gate, and
  the hot reload hung for good; CI met it as a Server suite that stopped for 15 minutes
  ([#1491](https://github.com/eQuantic/equantic-ui/issues/1491)). Proposed and archived through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-12 · A script that creates an issue inside itself is refused like the command it hides**:
  the session hook from #1430 read only the command line, so a local tool that called `gh issue create`
  from a Python `subprocess` list got past it, and #1475 and #1477 were born without points. The hook
  now reads the file of a script the command runs, and the scripts that file runs one level down, and
  refuses one that creates an issue, as a line, as an argument list or through the GraphQL
  `createIssue`. `scripts/new-issue.py` stays the one door, and a session that runs the old tool is
  now told to use it (#1478).
- **2026-11-12 · A table's cells are scoped by the table's place in the tree**: Bugs under #849
  ([#1115](https://github.com/eQuantic/equantic-ui/issues/1115)) and #1174
  ([#1426](https://github.com/eQuantic/equantic-ui/issues/1426)). On the web a table view's cells, and a
  `Navigable` grid's, took ids scoped by the grid's label, hashed, so two spreadsheets on one page, two
  unlabelled table views (a group's reading order owns its cells too since #1331) or two calendars of one
  month wrote the same ids, and a reader in the second grid heard the first grid's values. The server's
  lowering now follows the tree as the browser's does, by the segments of `LoweringPath`, and the scope is
  the grid's path below its root, read past the step into what a component builds, which the browser takes
  for a component inside a tree and not for a page it mounts as a root: the same on the server's first pass
  and after hydration, as the dashboard's `/sheet` measures.
- **2026-11-12 · A tree's error boundary is its own**: `ComponentBoundary`'s diagnostics, report and
  tally were three `AsyncLocal`s, so two windows in one process shared one tally and a window that drew
  a healthy screen was accused of what another one contained. The boundary is an instance now, one per
  tree, and the tree's owner is made from it. The server keeps one for a request and hands it to the
  request's host and each round's channels, a Photon host keeps its window's (`PhotonHost.Boundary`),
  and every shell arms it with the app's report (`PhotonApplication.ArmBoundary`) and reads its tally
  beside the frame summary. The SSR fixtures are unchanged
  ([#1452](https://github.com/eQuantic/equantic-ui/issues/1452), under
  [#1094](https://github.com/eQuantic/equantic-ui/issues/1094)). Proposed and archived through
  OpenSpec (`openspec/specs/element-tree`).
- **2026-11-12 · A type test against an interface asks what the value's class declares**: a Bug under #1174
  ([#1464](https://github.com/eQuantic/equantic-ui/issues/1464)). eqc wrote a test against an interface as
  `x != null`, true for any value, so the element engine's `(state as IDisposable)?.Dispose()` called a
  `dispose` no state had. The twin of every class, record, struct and component the compiler writes declares
  the interfaces a test can ask for in `static $interfaces`, and the test reads it, as .NET answers off the type.
  A test the browser cannot answer, an interface with type arguments, one a string, a number or an array
  implements, or one of the visual vocabulary, is refused with EQ2015.
- **2026-11-12 · A value crosses the wire whole**: bugs under #849 ([#590](https://github.com/eQuantic/equantic-ui/issues/590),
  [#706](https://github.com/eQuantic/equantic-ui/issues/706), [#745](https://github.com/eQuantic/equantic-ui/issues/745)). A hydrated
  record had no private state and equalled nothing built here: a record that declares a field is rebuilt through its primary constructor and
  a struct from its zero, and the wire stays what `EqJson` writes, so a private field the server changed does not cross. A dictionary's
  key hydrates as a value, a record's on its twin. A twin that holds more than the serializer writes hands `$eq.json` the list its static
  type says, so fields no longer reach a server action.
- **2026-11-12 · A value held as object keeps the type its answers depend on**: bugs under #849
  ([#552](https://github.com/eQuantic/equantic-ui/issues/552),
  [#742](https://github.com/eQuantic/equantic-ui/issues/742),
  [#768](https://github.com/eQuantic/equantic-ui/issues/768),
  [#954](https://github.com/eQuantic/equantic-ui/issues/954)). The browser holds an enum member as its key, a float
  as a number, a list, an array and a tuple as one array, and an anonymous object as plain data, so a value boxed
  into `object` was whatever it turned out to be: a member was a string of its name, a float printed a double's
  digits, two lists compared by their items, and an anonymous object with a color's members was that color. Edgar
  chose the box and the mark over documenting the four: an enum member and a float are boxed with their type
  (`utils/box.ts`) at every boxing conversion `ValueFlow` sees, every unboxing asks the box, a list and an array
  are marked as compared by reference where they go into `object`, and an anonymous object is marked where it is
  made (`utils/marks.ts`). JSON writes the boxed value as before. An int and a double, a char and a string, a long
  and a ulong held as `object` stay one kind each. Proved by the conformance suite on both sides. Proposed and
  archived through OpenSpec (`transpiler-expressions`).
- **2026-11-12 · An app's layout stays mounted across client navigations** (#1129, E3c of #1093):
  `UseLayout<TLayout>()` declares, once in `Program.cs`, a component every page is rendered inside,
  after Blazor's `DefaultLayout` and go_router's `ShellRoute`. The browser keeps one owner for the
  document above the page and builds the layout once around a slot the page stands in, so a navigation
  keeps the layout's instance and its state and replaces only the page, the old page unmounting before
  the new one mounts. The server renders the same tree measured from the layout, so every position key
  holds on both sides, and eqc reads the `UseLayout` call to bundle the layout as an entry module.
  `Navigator.Of(context).Location` answers the page's path as the app writes it, without the language
  segment, and the dashboard sample's frame moved out of its 22 screens into `ConsoleLayout`
  *([#1129](https://github.com/eQuantic/equantic-ui/issues/1129))*.
- **2026-11-12 · An unselected filter chip rests outlined**: B8's frames draw the unselected filter chip outlined,
  and the chip rested it on the Input chip's SurfaceSubtle, so its press showed nothing
  ([#1460](https://github.com/eQuantic/equantic-ui/issues/1460)). It now rests with a BorderStrong edge, no fill and
  TextPrimary text, and hovers and presses on SurfaceSubtle. The Input chip's label is TextPrimary and its close
  glyph TextMuted, as the frame draws them ([#1461](https://github.com/eQuantic/equantic-ui/issues/1461)). Pinned on
  the web and on Photon. The selected chip's hover is left to [#1462](https://github.com/eQuantic/equantic-ui/issues/1462).
- **2026-11-12 · Every twin writes an event's accessors, a record's, a struct's and a component's too**: a bug under #1174
  ([#1445](https://github.com/eQuantic/equantic-ui/issues/1445)). Only a class's twin wrote the `$add$` and `$remove$`
  methods of an event declared with `add` and `remove`; a record, a struct or a component that declared one lost
  its accessors, so a subscription to it threw in the browser. The writer moved to the lowering every emitter
  shares (`MethodLowering.EventAccessors`, beside `Indexer`), and the class, record, struct and component emitters
  all call it, a component's on every path, an abstract base's and a primitive's included; the class path's output
  did not change. An accessor marked `[ServerOnly]`, or `[ServerAction]` on a component's, is written into no twin,
  and a client `+=` or `-=` that calls one is refused with EQ2010. `EventAccessorConformanceTests` runs each case and
  the browser answers what .NET does. An interface's default event accessors (#1511) and an accessor registered as a
  server action (#1512) stay open. Proposed and archived through OpenSpec (`transpiler-classes`).
- **2026-11-12 · An undo and a redo of a step over several ranges bring every range back**: with B2 and
  D4:D5 selected, Delete emptied the three cells as one step, and undo gave the values back but left D4:D5
  alone selected ([#1100](https://github.com/eQuantic/equantic-ui/issues/1100)). An edit recorded the active
  range alone, and undo and redo put the active cell at its anchor. It now records a `SheetSelection`, every
  range with the active one last and the active cell, so Delete and Ctrl+Enter over several ranges undo
  and redo with their ranges, and an active cell Tab walked inside its range comes back where it was, on
  both targets and in the twin. A paste puts the active cell where it landed, as Excel does. Proposed and
  archived through OpenSpec (`openspec/specs/spreadsheet`).
- **2026-11-12 · A session can deliver through a registered pipeline of agents, as a pilot**: a Task under #160
  ([#1493](https://github.com/eQuantic/equantic-ui/issues/1493)). The repository said what a delivery must satisfy and
  nothing about how a session orchestrates one. A `pipeline` skill selects a pipeline by the kind of the change, runs
  its stages with seven agents that each declare a model and an effort, holds a gate whose prover is never the
  author, and ships as the Workflow says. Two adversarial agents reviewed the plan before it was written and changed
  it: an area is a duty and not a pipeline, one writer in the tree, the prover alone. The owner's review made it a
  pilot: it runs only when a person invokes it, one agent builds at a time, and each delivery records its time, its
  tokens and the defects found after its pull request opened, so that adopting it is decided on three real issues
  (#1504).
  Proposed through OpenSpec, as the capability `session-pipelines`.
- **2026-11-12 · A test of the code editor waits for an answer's effect, not for a queue that holds something**:
  `CodeDiagnosticsTests.AnAnswerFromAnotherThread_IsCountedAndAppliedOnTheUiThread` failed a merge group again with
  #1471's fix in place ([#1298](https://github.com/eQuantic/equantic-ui/issues/1298)). The UI dispatcher is static,
  so a post another test leaves behind reaches this test's queue, ended its wait before the answer's own post, and
  the drain ran without the answer. The test now drains until the editor stops checking, and a second test puts a
  stray post in front of a late answer: with the old wait it failed 20 of 20 runs, with the new one it passes 20 of
  20, and the original race passes 300 of 300 with and without a stray post, at a load of 105.
- **2026-11-12 · The browser builds through the element engine**: the first slice of E3b. The browser's
  components build through the engine's owners, one per root a render lowers, in place of the instance
  store: the lowering lowers what each position built and keeps the instance each position keeps, a
  nested component's `SetState` builds its own element and no other before the page lowers again, and
  hydration builds the element tree before it walks the server's DOM. In the same pull request every arm
  of an adaptive node became a position on the web, which draws them all behind its media gates, and a
  composed component's server data is keyed by where it stands (`r{tree}/{type}@{slots}`) instead of
  `Type#ordinal`, whose count the server and the browser made in two different orders once the browser
  built through the engine; the engine records each position's slot for it
  ([#1453](https://github.com/eQuantic/equantic-ui/issues/1453),
  [#1477](https://github.com/eQuantic/equantic-ui/issues/1477)). The e2e suite in a real browser passed
  15 of 15 before and after. Proposed and archived through OpenSpec, adding three requirements to
  `element-tree` and modifying the server's.
- **2026-11-12 · The web and the server read the theme, the route and InFlow from the tree**: a
  component's `DependOn<T>()` and `Find<T>()` cross to the browser with the type they name, so an app's
  inherited value is read there as on Photon and the server. The route is the frame's: a component reads
  it from its context, its owner keeps the route's readers apart, and a navigation that keeps the page
  type builds what read the route and nothing else, in the browser and on .NET. `RouteValues.Current`
  goes, and a prefetch resolves the request's route from the services it is handed. `InFlow.Current`
  goes, since a position answers from the tree. `new Theme(value, child)` hands a subtree another theme,
  read by the components below it from `context.Theme`, and a message draws that subtree in it too.
  Two ambient channels leave the list that may only shrink, and the SSR fixtures are unchanged
  ([#1395](https://github.com/eQuantic/equantic-ui/issues/1395), under
  [#937](https://github.com/eQuantic/equantic-ui/issues/937)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-11-13 · A local board shows every pipeline delivery in flight**: a Task under #1504
  ([#1524](https://github.com/eQuantic/equantic-ui/issues/1524)), part of #1493. `board.py`, beside the `pipeline`
  skill, serves on 127.0.0.1 a read-only page of every delivery's state in every worktree of the repository: its
  stages, the agents working now, their tokens and time, and its reports. It reads Claude Code's session and
  transcript files to tell who is working, and no value a request or a state carries is used as a path. The state
  now records `session` and `measures.merged`. Its self-test runs in CI's `roadmap` job. Proposed and archived
  through OpenSpec (`openspec/specs/session-pipelines`).
- **2026-11-13 · A Select groups its options**: a `Select` took one flat list, so an app whose design
  draws the choices under headings built the panel by hand. It now takes `groups`, each an
  `OptionGroup(label, options)` drawn under its heading and announced as a labelled group on the web and on
  Photon (email walks into a group and announces nothing), with one index across the groups in reading order; a new `Group` node carries the
  label, and a `Select` wraps no group whose label is blank. A `Text` gains `ExcludeFromSemantics`, so the heading is read once. The constructor and the `UI.Select` factory widen (two `*REMOVED*` lines, no source change for a
  call that passed options, index and `onChanged`). A choice that answers the app's own value rather than
  its index is left out ([#1516](https://github.com/eQuantic/equantic-ui/issues/1516))
  ([#677](https://github.com/eQuantic/equantic-ui/issues/677)). Proposed and archived through OpenSpec
  (`openspec/specs/anchored-panels`, `openspec/specs/screen-reader-parity`).
- **2026-11-13 · The pipeline runs deliveries side by side, and holds a gate's fix to its finding**: a Task under #160
  ([#1526](https://github.com/eQuantic/equantic-ui/issues/1526)). The pilot (#1504) delivered a bug fix, a feature and
  a documentation change through the skill and measured them. Each delivery now has a worktree of its own from
  `origin/main`, where its agents work and its state lives, and every build of every delivery queues on one host lock
  (`scripts/one-build-at-a-time.py`), so several run at once on one machine. In every delivery a fix of one round made
  the next round's defect, so a fix now changes only what its finding names and later rounds review only their delta.
  The architect's and the engineer's caps rise, a small fix goes to a fresh engineer when its author's context is
  large, and shipping confirms that CI started and sorts every queue exit by its cause. Proposed and archived through
  OpenSpec (`session-pipelines`).
- **2026-11-13 · The roadmap's current state is written from what the tree measures**: `ROADMAP.md`'s
  "Current State (honest)" section drops what the tree no longer holds (a measured edit-to-view
  figure that moves with every pull request, and a test harness and a Content-Security-Policy
  proof listed as missing), keeps the Element tree and the theme slots as open work under #898,
  and names the security review and `eQuantic.UI.Testing` as what exists, each claim pointing at
  the file or the issue that shows it
  ([#1522](https://github.com/eQuantic/equantic-ui/issues/1522), the first item of
  [#325](https://github.com/eQuantic/equantic-ui/issues/325)).
- **2026-11-15 · A node asks for its menu**: `ContextTarget` wraps any node and hears a person ask for its menu,
  by a secondary click (a Control-click on a Mac), a finger held still for 500 ms, or the menu key or Shift+F10
  with the focus inside, the innermost target answering with the point in its own box. `Anchored.At` opens a
  panel at that point, and `ContextMenu` is the composition over the `Menu`'s own panel, which both now draw from
  one place. The browser's menu stays out only where a target answers; Photon's host counts the hold and takes the
  keys, and the macOS, Windows, Android and iOS shells deliver the secondary click and the menu key
  ([#1531](https://github.com/eQuantic/equantic-ui/issues/1531)). Proposed and archived through OpenSpec
  (`openspec/specs/context-requests`).
- **2026-11-15 · A list a pointer sorts, inside and across the lists of its group**: `Sortable` and
  `SortableItem` put items in order by drag, a card inside its column and across the columns of a board, an
  empty one included, reporting a `SortDrop` the app applies, the place while an item is carried, and asking
  the app's guard first; a list that nests takes an item into another. On the web a mouse picks an item up
  past 5 px and a finger after holding it still, a copy follows the pointer, the scroller under it scrolls
  near its edge and Escape puts the item back; Photon draws the items and takes no drag yet (#1537). The web's
  drags, `Draggable`'s, `DragDismiss`'s and this one, now run on one gesture core
  ([#1535](https://github.com/eQuantic/equantic-ui/issues/1535)). Proposed and archived through OpenSpec
  (`openspec/specs/sortable-lists`).
- **2026-11-15 · Photon sorts a list as the web does**: the Photon host carries a `SortableItem` inside its
  list and across the lists of its group, by a pointer and by the keyboard, with the web's rules: picked up
  past 5 px or after a finger's hold, dimmed under a copy that follows the pointer and leans with its speed,
  placed and reported the same way, the scroll view scrolling near its edge, the items out of sight counted.
  Both targets run one arithmetic, `SortPlacement`, and the engine gained `Picture`, recorded commands with the
  textures they draw. The PhotonDesktop gallery has a Board section; the steps are not spoken on Photon yet
  ([#1537](https://github.com/eQuantic/equantic-ui/issues/1537)). Proposed and archived through OpenSpec
  (`openspec/specs/sortable-lists`).
- **2026-11-15 · A list the keyboard sorts, every step said**: an item of a `Sortable` is picked up by Space,
  moved by the arrows along its list and across the lists of its group, dropped by Space or Enter and put
  back by Escape, Tab or a press, through the same guard and reports a pointer's drag has; each step is said
  through one polite live region from the SDK's strings, in the reader's language, the list named by
  `Sortable.Label` ([#1536](https://github.com/eQuantic/equantic-ui/issues/1536)). Proposed and archived
  through OpenSpec (`openspec/specs/sortable-lists`).
- **2026-11-15 · A tree's test holds its load**: the TreeView browser test that expected a folder's loading item two
  frames after the click raced its own loader, which resolved at once, and lost on loaded CI runners. It now holds
  the load until it has seen the loading item, then lets it go and waits for the children
  ([#1553](https://github.com/eQuantic/equantic-ui/issues/1553)).
- **2026-11-15 · A tree the keyboard walks, and every target reads**: `TreeView` draws a hierarchy an app has
  or loads, a folder's children loaded through an async loader the first time it opens, with a loading
  item and one that loads again after a failure; it is walked by the WAI-ARIA tree pattern's keyboard,
  type-ahead included, and reveals the path to a node. The vocabulary can state a tree for it:
  `NavigableRole.Tree`, `PressableRole.TreeItem`, an item's `TreePlace` (.NET's own `Level`,
  `PositionInSet` and `SizeOfSet`), `Navigable.OnTextSearch`, and `SemanticRole.Tree` and `TreeItem` on
  every bridge ([#1529](https://github.com/eQuantic/equantic-ui/issues/1529),
  [#1530](https://github.com/eQuantic/equantic-ui/issues/1530)). eqc writes a delegate of two or more
  arguments as that many parameters. Proposed and archived through OpenSpec (`openspec/specs/tree-view`,
  `openspec/specs/screen-reader-parity`).
- **2026-11-16 · A component's constructor is plain JavaScript**: the twin of a component that takes its parameters
  through its constructor writes them with no annotation when annotations are off, where it wrote `tag?: any` and
  `size: any = 2` into the plain module and bun refused it
  ([#1574](https://github.com/eQuantic/equantic-ui/issues/1574)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
- **2026-11-16 · A patch render keeps the layers it does not draw**: a render the browser answered by lowering
  again only the components that built ended the owner's frame as if it had drawn the whole page, so an open
  overlay or anchored panel elsewhere had its components unmounted while its DOM stayed, dead, and a press inside
  an open layer killed it the same way. A realizer now says which parts of the tree a frame drew
  (`BuildOwner.DrewOnly`) and the frame judges only the layers among them; a press inside a layer lowers the page
  whole, which shows the layer ([#1575](https://github.com/eQuantic/equantic-ui/issues/1575)). Proposed and
  archived through OpenSpec (`openspec/specs/element-tree`).
- **2026-11-16 · A query and a list walk as .NET's iterators walk**: two Bugs, under #565 and #845
  ([#685](https://github.com/eQuantic/equantic-ui/issues/685), [#863](https://github.com/eQuantic/equantic-ui/issues/863)).
  Every LINQ operator was an array method over a copy of its source, read whole when it was called, so a chain ran
  each stage's callbacks before the next began, `Any` and `Take` ran every selector, and a query never saw an `Add`
  made before its walk. A deferred operator now checks its arguments when called and answers a query the runtime
  walks one element at a time, and an answering operator stops where it answers. A `List<T>` carries a version every
  change .NET counts moves, so a `foreach`, a query and `List.ForEach` refuse a list changed under them with .NET's
  `InvalidOperationException`, a list held as an interface it answers to included. The browser keeps that refusal
  under every walk, as .NET in WebAssembly does; .NET on a server reads a list under a `Where` or a `Select` by a
  span for `ToList`, `Count`, `First` and the other terminals it overrides, and those cases are listed with that
  reason in `ListSpanDivergenceConformanceTests`. Measured on both sides by `LazyQueryConformanceTests` and
  `ListVersionConformanceTests`. Proposed and archived through OpenSpec (`openspec/specs/transpiler-sequences`,
  `openspec/specs/runtime-collections`).
- **2026-11-16 · A save that is the first to see eqc dead never hangs**: a save asks the running eqc whether it
  exited, and releases it, with the compiler's gate free. Asking it under the gate raised the process's exit event when
  nothing had seen the exit yet, and that event waited on the gate while the save waited on the event, so the hang
  #1496 meant to cure kept stopping the Server suite for 15 minutes on CI, and ejected a pull request from a merge group
  ([#1491](https://github.com/eQuantic/equantic-ui/issues/1491)). Proposed and archived through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-16 · A subtree is heard as one, or not at all**: `MergeSemantics` makes its subtree one stop for a
  reader, the first control in it named by everything the subtree says, or a group named the same way when it
  holds no control, and a later control stays a stop of its own. `ExcludeSemantics` leaves its subtree out of
  what a reader hears on every bridge, with `Excluding` to turn it off without changing the tree. The web hides
  the merge's parts and names the stop by them with `aria-labelledby`, so the browser computes the name and it
  follows the content, and Photon joins the stops into one node with the merge's bounds. The Flutter parity row
  reads SAME ([#1567](https://github.com/eQuantic/equantic-ui/issues/1567)). Proposed and archived through
  OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-11-16 · A tree edits in place, and its row is the developer's**: F2, or the app's `TreeEditRequest`, puts a
  field over a node's label with the label selected, and a request that creates puts a new item's field first under
  a node. Enter or leaving the field hands the name to the app's task, during which the node is busy, and the tree
  reads the changed folder again when it ends; Escape, an empty name or the same name cancel, and the keys give the
  keyboard back to the tree. `MenuBuilder` opens a menu per node, `BusyKeys` dims what the app works on, and
  `TreeReloadRequest` reads a folder again after a change of the app's own. `RowBuilder` builds a row's content and
  `Style` lays the list family's `ListTheme`, which gains the tree's measures, over the theme's (#1545). Under it,
  for any composite: the keyboard's menu request reaches the active item, a field's keys stay the field's,
  `Navigable.FocusVersion` takes the keyboard back, and `TextEntry.SelectOnFocus` selects as it arrives
  ([#1532](https://github.com/eQuantic/equantic-ui/issues/1532)). Proposed and archived through OpenSpec
  (`openspec/specs/tree-view`, `openspec/specs/navigable-composites`).
- **2026-11-16 · Any subtree hears the raw pointer**: `Listener` wraps any node and hears the pointer over it in
  its own coordinates, Flutter's six callbacks (down, move, up, cancel, hover, scroll) with a `PointerEvent` that
  carries the kind, the buttons (`PointerButtons`, Flutter's constants) and the keys held, a press followed to its
  up or its cancel wherever it goes. `HitTestBehavior` says where it hears, Flutter's rule: `DeferToChild` where
  its child draws or answers, `Opaque` anywhere in its box hiding the listeners behind it, `Translucent` anywhere
  letting them hear too. The rule is written for the web, over the browser's own hit test, and for Photon, over
  the frame's paint, and one fixture holds the cases both run. A listener only listens: what it holds still
  presses and scrolls. The dashboard's `/files` screen resizes its tree by the gap beside it
  ([#1562](https://github.com/eQuantic/equantic-ui/issues/1562)). Proposed and archived through OpenSpec
  (`openspec/specs/raw-pointer`).
- **2026-11-16 · Each change keeps its own API file, budget delta and citations**: three shared
  places stopped making any two pull requests conflict (#1489). A change declares its public API in
  `PublicAPI.Unshipped.<branch>.txt` beside each project, which the analyzer reads beside the
  project's own file and `public-api.sh ship` folds, and the stable-version guard reads every one.
  The served runtime's budget is the base a release folds plus a delta per change, saying what its
  bytes bought, folded by `fold-runtime-budget.sh`. The audit's and the security review's 468 anchored
  citations dropped their line number: a fenced one is found by its quote, exactly once, and a prose
  one by its member. `check-release-folds.sh` runs both folds against stubs in CI. The unanchored
  citation counter also stopped hiding the citation after another: the audit holds 345 such, not 292.
- **2026-11-16 · Every component takes the developer's content, builders and style, and a guard holds it**: the
  rule is written beside the product principle and as principle 15, and its design answers what #1545 left open:
  content is a node with Flutter's slot names and a `string` converts to one, a repeated part has a builder while
  a named part keeps its name as its accessible name, and the instance's style is its family's slot record, the
  whole of it ([#1546](https://github.com/eQuantic/equantic-ui/issues/1546)). `CatalogCustomizationTests` names
  every member of the catalog that carries text and every component without a style of its own, 173 entries on the
  day it was written, in one file per family so the five family slices never share one, and the list only shrinks.
  The content defaults every family's content needs are cut as
  [#1577](https://github.com/eQuantic/equantic-ui/issues/1577). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
- **2026-11-16 · Listing a device starts no tool of the SDK's**: the native SDK writes the Android icon just before
  Android collects its resources, and only when it is out of date, and the queries fragment runs only when the assembly
  changed. An InitialTarget wrote the icon in every invocation and the fragment ran on every deploy, so the workload's
  device listing and deploy built and started eqicon, and on a source tree
  `dotnet run --list-devices` and `--device` failed for want of `DOTNET_HOST_PATH`
  ([#1135](https://github.com/eQuantic/equantic-ui/issues/1135)). Proposed and archived through OpenSpec
  (`openspec/specs/app-icon`).
- **2026-11-16 · The samples job stops on its own**: the `samples` job stops at 60 minutes, and its edit-to-view step
  at 15, where three merge groups held a macOS runner an hour each, the step sitting until the runner died with no log
  ([#1473](https://github.com/eQuantic/equantic-ui/issues/1473), which stays open for why the desktop edit is not drawn).
  Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-17 · A sortable list says its steps in the words on its node, on the web and on Photon**: a `Sortable`
  carries `SortAnnouncements`, the instructions and the seven steps of the keyboard's sort, each with numbered holes
  that `SortWords.Fill` fills in one pass on both targets. `UI.Sortable` gives the SDK's words in the reader's culture
  unless the app passes its own (`announcements:`), and a list built with none says nothing. The web reads them from
  the list's element instead of the culture catalog, and Photon now speaks every step through the live region of the
  list the item was picked up from: macOS and iOS post it, and Android reads it from the list's node, marked live
  ([#1564](https://github.com/eQuantic/equantic-ui/issues/1564)). On Photon a focused item does not describe the keys
  yet ([#1596](https://github.com/eQuantic/equantic-ui/issues/1596)). Proposed and archived through OpenSpec
  (`openspec/specs/sortable-lists`).
- **2026-11-17 · A tree moves its nodes by drag and by keyboard**: with `OnMoved`, a `TreeView` is a nesting
  `Sortable` and each node row a `SortableItem`, so a pointer carries a node before, after or inside another, with a
  line or a ring in `ListTheme.TreeDropColor` saying where, and a closed folder held under it opens after a pause. The
  drop reaches the app as a `TreeMove` (the node, its new parent and the sibling it lands after); the tree refuses a
  place inside a file or inside the node itself, and `CanMove` refuses more. While the app's task runs the node is
  busy, and both parents are read again after. The keyboard moves the active node through the sortable's path, which
  now starts from a composite's active item, steps through the places inside a nesting list's items
  (`SortPlacement.KeyStep`, both targets), passes over refused places, and holds the app's chords while an item is
  carried ([#1533](https://github.com/eQuantic/equantic-ui/issues/1533)). Proposed and archived through OpenSpec
  (`openspec/specs/tree-view`, `openspec/specs/sortable-lists`).
- **2026-11-18 · A table reorders its columns by dragging a heading and resizes one by its edge**: `DataTable` takes
  `ColumnOrder`, the positions of its columns in the order they are drawn, and reports a new one to
  `OnColumnsReordered` after a person drags a heading or moves it with the keyboard, the header row being a horizontal
  `Sortable` that says each step in the SDK's words and draws a line where the column lands. It reports a column's new
  width to `OnColumnResized` while a person drags its heading's edge or steps it with the arrows, for every column
  whose track is a width, between its `MinWidth` and `MaxWidth`. The cells follow their column, the app keeps both,
  and `DataTable` became a `StatefulComponent` to draw the landing. The handle is a separator a reader hears: a new
  `AdjustableRole.Separator`, an `Adjustable.Axis` the web says as the orientation, and `SemanticRole.Splitter` on
  Photon (AppKit's `AXSplitter`); and a `SortableItem` carries the `Name` the keyboard's steps say, so a heading is
  said by its column rather than its press. The dashboard's payments table keeps its order and widths
  ([#1538](https://github.com/eQuantic/equantic-ui/issues/1538)). Proposed and archived through OpenSpec
  (`openspec/specs/data-table`).
- **2026-11-18 · A tree's create-in-place test waits for the load it asserts**: the case that creates under a node waits
  for the children's load to be asked for, then for the field, where it read the load as soon as it saw the field,
  while the load starts on the scheduler's next turn and the field shows in the build that opened the node. On a
  loaded machine the field came a frame first and the case failed
  ([#1600](https://github.com/eQuantic/equantic-ui/issues/1600)).
- **2026-11-18 · Edit-to-view is held to the bar on the desktop, and to the runner's spread over it
  on the web**: with eqc compiling only what a save can have changed (#1364, #1380), the web's warm
  median from a save to the frame ran 479 to 1053ms over six of main's samples jobs, under the bar of
  a second on five; the desktop holds it near 200ms. The web's ceiling comes down from 35.5s to 1.5s,
  the runner's spread over the bar, and within that spread the run says whether the median met the
  bar instead of asking for the ceiling to come down
  ([#900](https://github.com/eQuantic/equantic-ui/issues/900)).
- **2026-11-16 · A type named like an enum's union is its own**: a module eqc writes names a vocabulary enum's union
  `$DensityValue`, a `$` C# cannot spell, where it named it `DensityValue` and an app's `record DensityValue` was taken
  for the union, imported from the runtime, and the page did not load
  ([#1427](https://github.com/eQuantic/equantic-ui/issues/1427)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-18 · A drag on the web leaves no text selected**: every gesture on the web's gesture core, a sortable list,
  a draggable and a sheet dismissed by dragging, clears the selection its press started once it arms and lets none
  start until it ends, where a drag of a table's heading made of text left its words selected from the press to the
  drop ([#1598](https://github.com/eQuantic/equantic-ui/issues/1598)). Proposed and archived through OpenSpec
  (`openspec/specs/gestures`).
- **2026-11-18 · The look of a carried item is the theme's and the list's**: `SortableTheme` is a new slot of the
  theme (`IAppTheme.Sortable`, `With(sortable:)`), and `Sortable` takes `style`, laid over it member by member: the
  opacity of the item in its place, the copy's opacity, the copy's shadow as a level of the theme's elevation scale and
  the most the copy leans. Where neither says, the defaults are `SortPlacement`'s, written once with the arithmetic
  both targets run (`SortPlacement.Look`), and the copy's shadow becomes the theme's level 4, the offset and blur it
  had in the theme's own colour. The web's controller lays a list's own look, written on its element, over the
  browser's theme when it lifts an item, and Photon resolves the same look when it lifts one
  ([#1602](https://github.com/eQuantic/equantic-ui/issues/1602)). Proposed and archived through OpenSpec
  (`openspec/specs/sortable-lists`).
- **2026-11-19 · 0.2.0-preview.69 released** from `f357bbd7`: a web edit on screen at a warm median of
  about half a second (#900), LINQ and `List<T>` answering as .NET's do (#685, #863), the browser and the
  server on the element engine (#1093, #1094), a theme slot for every component family and a theme over a
  subtree (#938, #1395), the raw pointer over any subtree and a subtree heard as one or not at all (#1562,
  #1567), the tree, sortable lists, a table that reorders and resizes its columns and a context menu that
  eQuantic Space asked for (#1510), and the per-change files the release folds (#1489), the first release
  to fold them: 15 API files, 125 ledger entries and three runtime deltas, for a base of 371,091 bytes.
  Each break is on the Upgrading page, four of them written by the release from the Shipped diff. The
  tag's run published on its third attempt: `samples` hung 49 minutes in its edit-to-view step on the
  first, and on the second the web's warm median measured 1,676 ms over the 1.5 s ceiling at a load
  average of 46 to 78, where the same commit had passed on main. The run pushed 54 packages and wrote the
  release page at 11:09Z, and an app restores at 0.2.0-preview.69 from nuget.org
  ([#1622](https://github.com/eQuantic/equantic-ui/issues/1622),
  *[v0.2.0-preview.69](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.69)*).
- **2026-11-19 · A role-bearing wrapper's host is written by one helper on each producer**: `Progress`, `Adjustable`,
  `LiveRegion` and `Group` each wrote their host's width contract by hand, `LowerGroup` a near-copy of
  `LowerLiveRegion` and `lowerGroup` of `lowerLiveRegion`, and that contract had already diverged between the two
  producers once. Each producer now writes the host of all six semantics wrappers (`Progress`, `Adjustable`, `LiveRegion`,
  `Group`, `MergeSemantics`, `ExcludeSemantics`) through one helper, `SemanticsHost` and `semanticsHost`, which takes the
  child, the role's attributes, the accessible name and whether the host takes the pointer, and hands the host back;
  the wrappers call it, and `RoleBearingHostBoundsTests` and `role-host-bounds.spec.ts` hold every row with no pin
  moving ([#1517](https://github.com/eQuantic/equantic-ui/issues/1517)). Proposed through OpenSpec
  as the change `a-role-host-is-written-by-one-helper`.
- **2026-11-19 · The Wallet video has a 16:9 cut**: `Wallet Agency 16x9` joins the 4:5 and 9:16 cuts in
  `promotion/wallet-video/`, the same scene, timing and score framed for 1920x1080, for YouTube and an article's
  embed. The 4:5 comps were duplicated at the new size, their layers moved by half the change, the camera's zoom
  brought from 1500 to 1200 so the phones keep their height, and each precomp's anchor set to the new centre. It
  was published as the first video of the eQuantic Labs channel
  ([#1754](https://github.com/eQuantic/equantic-ui/issues/1754)).
- **2026-11-20 · A box follows its header's scroll**: `BoxStyle.Scrolled` is what a box inside a `Pinned`
  header looks like while that header is scrolled, so a header swaps what it shows as the page scrolls (a large
  badge giving way to a small mark with the brand's name) with its boxes' own transitions and nothing rebuilt.
  The nearest header decides, and a control's hover, focus and press are laid over the diff. On the web a rule
  selects on the header's `data-eq-scrolled`, weighing between a box's resting class and its hover; on Photon the
  header carries its state to its subtree. The dashboard's `/header` page is where a browser reads it
  ([#1769](https://github.com/eQuantic/equantic-ui/issues/1769)).
- **2026-11-20 · Typed values take typed inputs**: a `TextEntry` says what kind of value it takes (`Email`,
  `Phone`, `Url`, `Number`, `Decimal`) and each target opens that keyboard and offers its autofill: `inputmode`
  and `autocomplete` on the web, the keyboard and content type on iOS, the input type on Android. `TextInput`
  and `FormInput` take the kind and a prefix and a suffix beside the text. `MoneyInput` takes an amount in a
  currency's minor units and writes and reads it in the culture, the symbol where the culture puts its own and
  the other decimal separator a phone's keypad may show read too; `NumberInput` takes a whole number with its
  unit. A culture's `NumberFormatInfo` crosses to the browser, and `decimal.Truncate`, `Floor` and `Ceiling` with
  it ([#1761](https://github.com/eQuantic/equantic-ui/issues/1761),
  [#1764](https://github.com/eQuantic/equantic-ui/issues/1764),
  [#1765](https://github.com/eQuantic/equantic-ui/issues/1765)).
- **2026-11-21 · A tree drops a node at the depth the pointer picks**: a `Sortable` whose `Indent` is above 0 has
  items with depths (`SortableItem.Depth`), an item carries the deeper items right after it, and a place between two
  items reports in `SortDrop.Depth` the depth the carried item takes there, from the depth of the item after the place
  to one deeper than the item before it. A pointer asks for one depth per `Indent` it travelled across, the keyboard's
  cross arrows step it before moving to the neighbouring list, a refused depth gives way to the nearest one, shallower
  first, and a reader hears the position among the items at that depth under their holder. `SortPlacement` holds the
  arithmetic, which the browser's controller and the Photon host both run. `TreeView` gives its rows their depths, so a
  node lands as the last child of an open folder or among the shallower rows after it, and the line follows the depth
  ([#1594](https://github.com/eQuantic/equantic-ui/issues/1594)). Proposed and archived through OpenSpec
  (`openspec/specs/sortable-lists`, `openspec/specs/tree-view`).
- **2026-11-18 · A date is written and read in the calendar of its culture**: a Bug under #1174
  ([#1191](https://github.com/eQuantic/equantic-ui/issues/1191)). th-TH counts the Thai Buddhist years, fa-IR the
  Persian calendar's and ar-SA Um Al Qura's, and the browser wrote and read the Gregorian numbers under those
  calendars' names: `15/1/2567` read as the year 2567. The culture's format data now carries its calendar, measured by
  the server from .NET's own: a count of years ahead of the Gregorian one, or each month's shorter length and a bit a
  year for each month whose length varies, so the Persian leap years .NET computes from the equinox arrive as .NET has
  them. The writer writes a date's year, month, day and era in it and refuses a day it does not write in its own
  words; the reader reads a date's numbers, this year and a year of two digits in it, and the ISO form in the
  Gregorian calendar, as .NET does, and the era's name or abbreviation beside a date, as .NET reads it in every
  culture, an era spelled as a designator being the designator; a designator beside a date with no clock is that
  date's noon or midnight (`1/15/2024 PM`), where the browser refused it. A calendar of eras or of a thirteenth month is refused by the server rather than
  written in Gregorian numbers. Measured on both sides by `CultureCalendarConformanceTests` in four cultures, and over
  each calendar's whole range by `CalendarBridgeTests`. Proposed and archived through OpenSpec
  (`openspec/specs/runtime-dates`).
- **2026-11-19 · An issue the board adds at the same moment still gets its points**: `scripts/new-issue.py`
  makes its add to Project 11 again when GitHub refuses it because the board's own workflow added the
  issue at the same moment, and sets the status and the points on the item it answers, where it left the
  issue without its points and said it was not whole (#1645, one of the 127 issues of the 3D epic). Adding
  an issue the board holds answers its item, measured, so a second add is safe. A test runs the script
  whole against a board in memory, in CI's `roadmap` job
  ([#1752](https://github.com/eQuantic/equantic-ui/issues/1752)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-11-21 · 0.2.0-preview.70 released** from `45f25c9d6`: a field that says what it takes, with the
  keyboard and the autofill made for it on every target, and `MoneyInput` and `NumberInput` reading an
  amount or a count in the culture (#1761, #1764, #1765), a carried item that looks as the theme's
  `SortableTheme` says (#1602), a tree that drops a node at the depth the pointer or the keyboard picks
  (#1594), and a box inside a pinned header that follows its scrolled state (#1769). The release folded
  nine API files, nine ledger entries and one runtime delta, for a base of 376,365 bytes, and each break is
  on the Upgrading page. The tag's run published on its third attempt, `samples` failing both times in its
  edit-to-view step where the same commit had passed on main: on the first it hung 45 minutes, and on the
  second the native window did not draw an edit in 300 s, so one edit of six was measured, and the web's
  warm median measured 1,518 ms over the 1.5 s ceiling (#1473). The run pushed 54 packages and wrote the
  release page at 13:28Z, and an app restores at 0.2.0-preview.70 from nuget.org
  ([#1772](https://github.com/eQuantic/equantic-ui/issues/1772),
  *[v0.2.0-preview.70](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.70)*).
- **2026-11-21 · A page carries only what it shows**: a real site's pages carried the whole app. Every
  string: eqc now writes which strings each page reads through the modules it reaches, a catalog holds
  only what browser code reads, and the server inlines a page's and its layout's strings, a navigation
  bringing the next page's. Every arm of every adaptive node: a served page still carries them behind
  their media gates and hydrates so, then the browser holds the one arm the window resolves, as Photon
  does, at the same slot on every target, and renders again when the window crosses a threshold. And
  the one thing a page should keep across a resize, it lost: `GlobalKey` carries a position, and every
  stateful component below it, to another parent in the same build, Flutter's way, so the native
  template's screen keeps its count when a phone turns to landscape and back
  ([#1782](https://github.com/eQuantic/equantic-ui/issues/1782),
  [#1783](https://github.com/eQuantic/equantic-ui/issues/1783),
  [#797](https://github.com/eQuantic/equantic-ui/issues/797)). Proposed and archived through OpenSpec
  (`openspec/specs/page-culture`, `element-tree`, `adaptive-layout`).
- **2026-11-21 · A page hydrates in its tests**: a real site's pages passed every test of the server's HTML
  and broke only once they hydrated, and the last of them said nothing even in development.
  `HydrationAssert.PageAsync(factory, "/catalogue")`, in `eQuantic.UI.Testing`, serves the app on a port,
  runs the page's scripts against the server's markup in happy-dom under the embedded bun the app was built
  with, and fails naming an error the page reported, a text, an attribute or an element the browser drew
  otherwise, or a page the router chose that the server did not draw; hydration now records what it wrote
  over, and the browser says in development when its router and the server chose different pages, at load
  and after a navigation. A site of pages alone, with no component of its own, failed its build on the
  generated-sources prune, and builds
  ([#1775](https://github.com/eQuantic/equantic-ui/issues/1775),
  [#1778](https://github.com/eQuantic/equantic-ui/issues/1778)). Proposed and archived through OpenSpec
  (`openspec/specs/component-testing`, `hydration-contract`, `page-routes`).
- **2026-11-21 · Server code is known without a mark, and a component's helpers reach out**: a middleware,
  an endpoint or a configuration reader no component names failed the build until it was marked
  `[ServerOnly]`, and a `[GeneratedRegex]` failed it from inside the regex generator's file. A class, a
  record, a static class or a generated type of the app's is now a module only when a component reaches
  it through what it imports, the rule a referenced project's type already followed; the dashboard's
  served JavaScript is byte for byte what it was. And a component's static helper read from another
  namespace was CS0119, the factory's `global using static` winning over a file's `using`: the generator
  aliases a component that declares statics, except where a file imports another type of its name
  ([#1779](https://github.com/eQuantic/equantic-ui/issues/1779),
  [#1781](https://github.com/eQuantic/equantic-ui/issues/1781)). Proposed and archived through OpenSpec
  (`openspec/specs/client-boundary`, `component-factories`).
- **2026-11-21 · The build refuses what an app met only in the browser**: a real site listed its
  browser-only pitfalls and scanned its own sources for one of them. Measured on `main`, `string.Format`,
  overloads and a `long` quotient were already refused or right; an `Icon` of 22 dp, a resx accessor read
  into a static and a type named like the SDK's passed the build. EQ3106 now reads a constant against its
  parameter's `[AllowedValues]` (the icon's four sizes), EQ3107 warns of a static read from a catalog,
  both analyzers ship in the web and the native SDK, and EQ1005 refuses a module that names a type of
  the app's and one of the SDK's under one name. And a stateful section a page hands what its prefetch
  loads was drawn with the page's defaults, since the server kept the instance its first frame built:
  while the data rounds run, only what loads keeps its instance now (`BuildOwner.KeepsInstance`)
  ([#1776](https://github.com/eQuantic/equantic-ui/issues/1776),
  [#1777](https://github.com/eQuantic/equantic-ui/issues/1777)). Proposed and archived through OpenSpec
  (`openspec/specs/build-analyzers`, `transpiler-names`, `element-tree`).
- **2026-11-21 · The components a real site worked around**: five gaps, each met in a browser. A picker
  drawn again without the value it reported says so in development now (`DevelopmentNotices`, written to
  the console by the development runtime and to the logger by a Photon app in Development), and
  `LabelHidden` leaves a field's label out of the drawing for a form that lays its own.
  `Image.FocalPoint` and `Image.Zoom` frame a photograph the way the site's `FramedImage` did, as
  `object-position` and a scale around it on the web and the same arithmetic on Photon. A canvas whose
  handlers follow a drag writes `touch-action: none`, so a finger's drag moves what they move instead of
  scrolling the page, while a chart's hover leaves the scroll to the page. `Navigator.OpenAsync` and
  `DownloadAsync` open what an action answered with from the handler that awaited it, and
  `Link.OpensBeside` opens a destination in a new tab cut from the page
  ([#1780](https://github.com/eQuantic/equantic-ui/issues/1780),
  [#1785](https://github.com/eQuantic/equantic-ui/issues/1785),
  [#1786](https://github.com/eQuantic/equantic-ui/issues/1786),
  [#1787](https://github.com/eQuantic/equantic-ui/issues/1787),
  [#941](https://github.com/eQuantic/equantic-ui/issues/941)). Proposed and archived through OpenSpec
  (`openspec/specs/development-notices`, `image-framing`, `opening-addresses`, `links`, `raw-pointer`,
  `text-entry`).
- **2026-11-21 · The SDK writes what an app kept by hand**: a real site kept three things the SDK
  already knew. Its catalogs' accessors: a neutral `.resx` with no Designer now gets its class from
  MSBuild's own `GenerateResource`, beside a mirror of the `.resx` where eqc reads a catalog, and the
  templates and samples drop their Designers with the same bytes in the browser. Its version, in two
  places: the SDK compares its own version with `EQuanticUIVersion`, and a different one fails with
  EQ4010 before the packages are restored. And `new` for a library's components: the components of a
  referenced project get factories like the app's own, and a package's get none
  ([#1784](https://github.com/eQuantic/equantic-ui/issues/1784),
  [#1788](https://github.com/eQuantic/equantic-ui/issues/1788),
  [#818](https://github.com/eQuantic/equantic-ui/issues/818)). Proposed and archived through OpenSpec
  (`openspec/specs/resource-accessors`, `sdk-version`, `component-factories`).
- **2026-11-09 · A dialog's Escape waits for the code editor or the spreadsheet in it**: a bug under #419
  ([#1181](https://github.com/eQuantic/equantic-ui/issues/1181)). Inside a dismissible Dialog, BottomSheet or
  Drawer, Escape on an open completion list closed the whole layer, and what was typed went with it; measured in
  Chromium on the dashboard sample, where the same editor on the page closed only the list. Both targets asked
  the page's bindings first, the web on the window in the capture phase and Photon's host before its code target,
  so the editor and the sheet never heard an Escape a layer around them binds, though their keymaps claim it
  while something is open. `ICodeSurfaceModel` and `ISheetSurfaceModel` now say whether Escape is theirs
  (`ClaimsEscape`, answered without doing anything), the web's shortcut controller asks the focus before a
  binding fires (`eq:takes-key-first`, which a text door answers from its model), and Photon's `KeyDown` asks its
  code and sheet targets. An app's own chords still answer before a focused editor, and Android's back still
  closes the layer over an edit. Proved with tests that failed first on both targets. Proposed
  and archived through OpenSpec (`keyboard-shortcuts`).
- **2026-11-09 · A modal layer holds the Tab walk on Photon**: a bug under #849
  ([#1066](https://github.com/eQuantic/equantic-ui/issues/1066)). On Photon a dialog, a sheet or a drawer did not
  hold the keyboard: Tab walked every focus stop of the frame in paint order, so from a dialog's last control it
  landed on the page's button behind the scrim, where the web's focus trap cycles to the dialog's first. The
  realizer's result now names the root of the topmost modal and open layer, and the host's focus walk visits only
  the stops built under it and wraps among them: a menu opened in the dialog is part of the walk, a toast is not,
  and a dialog with no control holds the keyboard with nothing behind it focused. The control that has the focus
  still answers Tab first, and the `modal-focus` scenarios now run on Photon too. Proved with tests that failed
  first. Proposed and archived through OpenSpec (`modal-focus`).
- **2026-11-21 · An app with no Designer keeps its hot reload**: since the SDK writes a catalog's accessors
  (#1784), every save under `dotnet watch` in an app whose `.resx` has no `Designer.cs` failed with CS0234
  on the catalog's namespace, so no edit reached the server and the page drew over its markup:
  `samples`' web "Edit to view" measured a warm median of about 5,050 ms against its 1,500 ms ceiling.
  MSBuild writes the class inside `PrepareResources`, which `Compile` alone does not run, and dotnet
  watch loads its compilation from a design-time build of `Compile`, as an editor does. Both SDKs now
  run `PrepareResources` before `CoreCompile`; a design-time build of a plain project carries the class
  in both, which it did in neither without the target, and the dashboard's warm median is 253 ms
  ([#1801](https://github.com/eQuantic/equantic-ui/issues/1801)). Proposed and archived through
  OpenSpec (`openspec/specs/resource-accessors`).
- **2026-11-21 · A frame in the runtime's tests comes after the timers already due**: `test-runtime` failed
  three of six runs that day in a TreeView reload test, waiting thirty frames for a load that had not
  started. happy-dom runs a frame as an immediate, ahead of every timer, and a component's `Task.Yield`
  is a 0 ms timer: measured, a 0 ms timer fired after about 3,700 immediates under the embedded bun and
  about 76 under Node, so thirty frames bounded nothing whenever they held little work. The test
  environment now draws a frame after a 0 ms timer, as a browser runs the timers due before it updates
  the rendering, and its own spec fails when a frame outruns one. The wait that failed sees the load
  within one frame of the reload, 20 runs of 20, where it missed 5 of 20 before
  ([#1800](https://github.com/eQuantic/equantic-ui/issues/1800)).
- **2026-11-21 · The shared-library sample's check follows the factory**: `samples` was red on main from
  #1793 on, and on the tag `v0.2.0-preview.71`, whose run published nothing. The sample composes the
  Common project's `Wordmark` with its factory since #818, so the page calls `AppUI.wordmark()` and the
  app's factory module imports the component, and `check-shared-library-sample.sh` still asked the page
  to import it. The check now asserts each link of that path, and a copy of the build's output with any
  one of them removed fails, naming it. A pull request's run skips the macOS jobs, `samples` among them,
  which is how the stale check reached main
  ([#1798](https://github.com/eQuantic/equantic-ui/issues/1798)).
- **2026-11-22 · 0.2.0-preview.71 released** from `d58f88d3f`: the SDK writing what an app kept by hand (a
  catalog's accessors, its version stated once in `global.json`, and factories for a referenced project's
  components, #1784, #1788, #818), a page carrying only what it shows (#1782, #1783, #797), a page's
  hydration tested with `HydrationAssert` (#1775, #1778), and the build refusing what broke only in the
  browser (#1776, #1777). The release folded seven API files, nine ledger entries and two runtime deltas,
  for a base of 381,658 bytes, and each break is on the Upgrading page. The tag was first pushed on
  `74d5dc6f8`, whose run published nothing: `samples` failed on a check #1793 had left stale (#1798), and
  behind that check an app with no Designer had lost its hot reload (#1801), which the templates would
  have shipped, while `test-runtime` failed half its runs on frames that outran the timers (#1800). #1799
  fixed the three and the tag moved to its merge, whose run published 54 packages at 00:08Z on its first
  attempt, and an app restores at 0.2.0-preview.71 from nuget.org
  ([#1796](https://github.com/eQuantic/equantic-ui/issues/1796),
  *[v0.2.0-preview.71](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.71)*).
- **2026-11-22 · A closed dialog gives the focus back, and to the control in its opener's place when
  the opener is gone**: the web's trap gave the focus back to the control that opened a dialog, and
  gave up when that control had left the page, such as a row the dialog deleted. The focus then fell to
  the body. Photon recorded no opener at all, and a modal layer neither took the focus when it opened
  nor gave it back when it closed. On both targets now, a closed modal layer gives the focus to its
  opener, or, when the opener is gone, to the control now at its place among those Tab reaches beneath
  the layer. That is the next row's same control, or the last one, and inside a dialog that stays open,
  never the page. Photon's layer also takes the focus when it opens, on `InitialFocus` or its first
  stop, and keeps the ring as it was. A row that leaves only after the dialog closed, when a server
  action answers, hands the focus to its place then, unless the user moved it, and of two dialogs
  closing together the outermost's opener takes it, where the web took the top one's. A reader on r/csharp asked for this as a side-by-side demo.
  `ModalFocusReturnTests` and `focus-trap.spec.ts` run the same rows: every case fails without the
  change, and the deleted-row cases fail with a give-back that has no fallback. This pull request
  carries the Tab walk of #1066 and the Escape of #1181, which waited on a branch since 10/11
  ([#1811](https://github.com/eQuantic/equantic-ui/issues/1811)). Proposed and archived through
  OpenSpec (`openspec/specs/modal-focus`).
- **2026-11-22 · A page that imports a chunk for its side effects hydrates in its tests**: `HydrationAssert`
  failed on 15 of a real site's 18 pages with `Cannot find module`, because its harness rewrote a side-effect
  import into the path its plugin fetches only when a space followed `import`, and a minified bundle writes
  `import"./chunk.js"`. The space is optional now. `tests/HydrationSite` gains the graph that makes the bundler
  write one (a component two pages reach only through another), and its test asserts the import is in the
  page's module ([#1804](https://github.com/eQuantic/equantic-ui/issues/1804)). Proposed and archived through
  OpenSpec (`openspec/specs/component-testing`).
- **2026-11-22 · A sum, an absolute value and a copied sign throw where .NET throws**: `Enumerable.Sum` over an
  `int` or a `long` adds in a checked context whatever the context of the call, and `Abs` and `CopySign` of a
  signed integer's `MinValue` throw, since its magnitude is no value of its type. The browser kept counting: a
  sum answered 2147483648 for an int and a BigInt past 64 bits for a long, and an absolute value answered the
  magnitude. An int's and a long's sum now add through the runtime's checked addition (`$eq.num.addInt`,
  `$eq.num.addLong`), in the type the bound overload adds, and a signed integer's `Abs` and `CopySign` go through
  the runtime, which throws with .NET's message. The cases also found a `long?` and a `decimal?` sum with a null
  in it throwing a TypeError, now passed over, and `int.CopySign(0, -1)` answering `-0`. A real's sum stays an
  inline reduce: a runtime loop measured five times slower on a million doubles, and the runtime's `checked`
  two and a half times on ints and seven on longs, where the additions of their own cost nothing measurable
  ([#1808](https://github.com/eQuantic/equantic-ui/issues/1808)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-sequences`, `openspec/specs/transpiler-bcl`).
- **2026-11-22 · An int and a long wrap in the browser where .NET wraps them**: in C#'s default
  context, which is unchecked, the transpiler wrapped an `int` or a `long` only inside an explicit
  `unchecked`. `int.MaxValue + 1` on a variable answered 2147483648 in the browser, and a hash written
  without `unchecked` answered another number than on the server. This was a documented divergence,
  and a reader on r/csharp named it as the reason they kept integer-heavy C# on WASM. Every width now
  wraps where C# wraps it: an int sum is `| 0`, a product is `Math.imul`, and a long goes through
  `BigInt.asIntN`. A `checked` context still throws, and a constant the C# compiler folded is left as
  written. A postfix step in a void lambda is written as the assignment. Proved by 26 conformance cases
  on both sides (23 fail without the change; the other three are controls) and by the generated differential fold, which now
  overflows an int and a long on purpose (8 of 8 batches fail without it). The served runtime grows
  0.35% in gzip ([#1807](https://github.com/eQuantic/equantic-ui/issues/1807)). Proposed and archived
  through OpenSpec (`openspec/specs/transpiler-expressions`).
- **2026-11-22 · Every referenced project gets its components' factories**: only the first project of an
  app's references got them since #818, and a page composing a component of any other failed with CS0103.
  The SDK joined the names with `;` in a compiler-visible property, and an analyzer config ends a value
  at `;` or `#`, so the generator read the first name alone; joined with `,`, a name holding `#` still
  lost its factories. The names now go one a line in a file the compiler is handed with the additional
  files, which a design-time build hands it too. A real build of the SDK's shipped target, with the
  project holding the components second in the list, failed before the fix with the issue's CS0103 and
  builds after it ([#1803](https://github.com/eQuantic/equantic-ui/issues/1803)). Proposed and archived
  through OpenSpec (`openspec/specs/component-factories`).
- **2026-11-22 · Uri's escaping is .NET's in the browser**: `Uri.EscapeDataString` was lowered to
  `encodeURIComponent`, which keeps `! ' ( ) *`, so a WhatsApp link a real site built in a component changed once
  its page hydrated. Measured on .NET 10, `EscapeUriString` keeps the `[` and `]` that `encodeURI` escapes, both
  write a lone surrogate as U+FFFD where the browser threw, and `UnescapeDataString` leaves a malformed escape as
  written where `decodeURIComponent` threw. The runtime escapes and unescapes as .NET does (`$eq.uri`), 33 cases
  run on both sides, and the fixture site's share page hydrates with no difference
  ([#1805](https://github.com/eQuantic/equantic-ui/issues/1805)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-11-22 · The Conformance host resolves each reference once, and fits a CI runner**: the
  ubuntu Conformance job died mid-suite with every test green, its log saying "The runner has received
  a shutdown signal", the way a GitHub runner goes when it runs out of memory, and on the release's
  pull request it hung for 40 minutes. Measured locally, the suite's host reached a 22 GB working set
  over a 1.2 GB managed heap, capping the heap changed nothing, and the memory fell only when a gen 2
  collection let finalizers run. Each case's .NET side is a script, and scripting's own resolver read
  the framework assemblies a compilation finds missing again for every script, into native buffers the
  GC never saw. The evaluator now resolves through `ReferencesResolvedOnce`, which answers each
  reference once per process: the whole suite (8,424 cases) runs in one host with a 2.8 GB peak, in 6
  minutes where its six shards took about 17. `ScriptReferencesTests` holds the resolver to one read per
  assembly, and fails with scripting's own, which read `System.Security.Claims` three times for three
  scripts ([#1816](https://github.com/eQuantic/equantic-ui/issues/1816)).
- **2026-11-16 · A component that builds itself is contained in a host too**: a component whose `Build` returns
  itself, or a box around itself, took the server's process down with a stack overflow when a `MarkupHost` drew it,
  and froze the browser's tab in a loop, where the lowering with no host contained it. The engine had contained the
  chain at the boundary's bound; the lowering found a component by its instance alone and met the outermost position
  of the chain at every step. Both lowerings now find a component inside the position whose build they lower, as
  Photon's layout already walks positions, so the chain draws the boundary's surface once and its siblings are drawn
  ([#1544](https://github.com/eQuantic/equantic-ui/issues/1544)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-11-17 · Content takes the look its component hands down, and a string is a node**: a box
  could hand its text and icons a colour (`Foreground`) and nothing else, so a component that took
  its content as a node could not say the label is a `Label`, one line, or the icon 16 dp, and a
  bare string was no node. `BoxStyle.Content`, a `ContentStyle` (role, type, line limit, alignment,
  icon size, merged member by member), is what a `Text` and an `Icon` take when they name none; their
  role, line limit, alignment and size are optional and fall back to `BodyL`, no limit, start and
  24, so existing trees draw as before. A `string` converts implicitly to a node, so
  `Column(children: ["Title"])` works. A reader reads `text.Under(content)` and
  `icon.SizeUnder(content)`, and Email refuses a line limit a box states
  ([#1577](https://github.com/eQuantic/equantic-ui/issues/1577)). Proposed and archived through
  OpenSpec (`openspec/specs/content-defaults`).
- **2026-11-22 · 0.2.0-preview.72 released** from `a27703d6a`. It ships arithmetic that answers as .NET
  does (an int and a long wrap in the default context, #1807, and a sum, `Abs` and `CopySign` throw
  where .NET throws, #1808), `Uri`'s escaping (#1805), factories for every referenced project (#1803),
  and a closed dialog that gives the focus back on the web and on Photon, or to the control in its
  opener's place (#1811), with Photon's modal Tab walk (#1066) and a dialog's Escape (#1181). The
  release folded five API files, thirteen ledger entries and one runtime delta, for a base of 385,917
  bytes, and its one contract break, `ClaimsEscape` on two interfaces, is on the Upgrading page. Before
  the tag, main's Conformance job died twice with every test green: its host reached 22 GB of native
  memory on a 16 GB runner, and #1816 brought it to 2.8 GB. The tag's first run failed a hot reload
  test that cancelled its page before the stream wrote its frame (#1818), and the rerun of its failed
  jobs published 54 packages at 17:21Z. An app restores at 0.2.0-preview.72 from nuget.org
  ([#1814](https://github.com/eQuantic/equantic-ui/issues/1814),
  *[v0.2.0-preview.72](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.72)*).
- **2026-11-22 · A hot reload test waits for the frame the stream writes**: the Windows runner of
  the `v0.2.0-preview.72` tag's run failed `ARebuild_ThatEndsBeforeTheEditLands_WaitsForIt`, the page
  having heard only the `server` frame, and the publish waited on a rerun of the failed jobs. The test
  cancelled its page as soon as `Rebuild` returned, while the `rebuilt` frame is written after it by
  the stream's own loop. It and `AnEventOfAPathAlreadyGone_DoesNotDateTheSaveAfterItsEdit`, which had
  the same race, now wait for the frame with `UntilAsync` before they cancel, as the class's other
  single-save tests do; the two that wait two seconds for a second announcement that must not come stay
  as they are ([#1818](https://github.com/eQuantic/equantic-ui/issues/1818)).
- **2026-11-22 · The mobile shells call the platform APIs current from their floor, and CA1422 fails their
  build again**: eleven calls to APIs that a newer iOS or Android deprecates had been printing CA1422 under
  an exemption both shells' csproj carried. iOS registers for the mode and contrast traits from 17; Android
  writes the fused, high-accuracy request the deprecated `Criteria` calls stood for from 12, builds its
  accessibility nodes and events with the API 30 constructors, and asks biometrics for the weak class it
  always meant. Measured against main on the Android 16 emulator (location registrations, TalkBack's words
  for every node, the biometric query and prompt) and the iOS 27 simulator (mode and contrast re-render),
  with the same answers on both sides. A mixed check stays uncheckable on Android, because TalkBack 16 reads
  a checkable partial node as "not checked"
  ([#1592](https://github.com/eQuantic/equantic-ui/issues/1592)). Proposed and archived through OpenSpec
  (`openspec/specs/native-platform-apis`, `device-location`, `device-biometrics`).
- **2026-11-23 · A camera preview gets its stream in the render that shows it**: the browser attached the camera
  streams at the end of a pass, before the render manager wrote the pass's tree, so a preview a render showed played
  nothing until a later pass came. What the end of a pass does against the written document now runs at one moment,
  the microtask after the write, the focus traps and the camera streams alike
  ([#1830](https://github.com/eQuantic/equantic-ui/issues/1830)). Proposed and archived through OpenSpec
  (`openspec/specs/device-camera`).
- **2026-11-23 · A hand-written twin's config takes every member its C# class lets an initializer set**: a
  transpiled initializer reaches a hand-written twin as its trailing config, and nothing compared that config with
  the C# class, so a member it lacked was a TS2353 the runtime's `tsc` raised only once a component first set it.
  `BoxStyleConfig` lacked `foreground` until a slice of #1606 met it. `VocabularyConfigShapeTests` now reads every
  config the mirror's twins take, named or written in place, against its C# class both ways, with a baseline that
  may only shrink; on main it found 183 members apart, 53 of them members a constructor also takes, which eqc
  writes into the config when an initializer sets them (`new Image(src, 1, 2) { Label = "x" }`). The configs gain
  `foreground`, a `VisualNodeConfig` and a `SingleChildNodeConfig` the node configs extend or intersect, and every
  member their constructors take, all type-only. What eqc writes for eight such initializers joins the runtime's
  fixtures, which its `tsc` checks
  ([#1823](https://github.com/eQuantic/equantic-ui/issues/1823)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-23 · A decimal keeps its digits on the way to an integer, and Math over it answers**: two Bugs under #1587
  ([#1766](https://github.com/eQuantic/equantic-ui/issues/1766), [#1767](https://github.com/eQuantic/equantic-ui/issues/1767)).
  A decimal cast to an integer went through its double before it was cut, so a long past 2^53 lost its last digits
  and `(int)0.99999999999999999m` was 1; it is now cut toward zero from the decimal's own digits and checked against
  the type's range in .NET's words, for every integer type and a char, and `decimal.ToInt32` and its siblings with it.
  `Math.Abs`, `Max`, `Min`, `Sign` and `Clamp` over a decimal went to JavaScript's `Math`, which read the runtime's
  Decimal as NaN; the numeric table's decimal row answers them with the scale .NET keeps, `decimal`'s statics reach
  it, `Clamp` refuses a minimum above its maximum, and a `Math` member over a decimal with no row fails the build.
  Measured on both sides by `DecimalMathConformanceTests`. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-11-23 · A component's dependency leaves no slot before its initializer**: a component whose
  constructor takes a dependency, built with an object initializer, lost the initializer in the browser, and an
  argument it omitted after the dependency arrived as `null`. `new Quark(_clock) { Size = 5 }` was
  `new Quark(null, 'calm', { size: 5 })`. The call drops the dependency's argument, as the twin's signature drops
  the parameter, but the defaults before the config were counted over the C# parameters, the dependency included.
  One rule, `LeavesOut`, now says which parameters the twin keeps, and both the drop and the defaults read it
  ([#1827](https://github.com/eQuantic/equantic-ui/issues/1827)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-23 · A dialog opened from a menu item gives the focus back to the menu's trigger**: a row's menu
  offering Delete closed and opened its confirm in one pass, and Cancel gave the focus back to nothing. Two causes.
  A menu's item took the focus on its press and left with its menu, so the confirm recorded no opener; the items now
  leave the keyboard on the trigger, as the menu pattern keeps it there. And the browser reconciled its focus traps
  before the render manager wrote the pass's tree, so a dialog a render opened took no focus and recorded no opener
  until a later pass came, which also hit #1811's case; the traps now read the DOM the pass wrote
  ([#1812](https://github.com/eQuantic/equantic-ui/issues/1812)). Proposed and archived through OpenSpec
  (`openspec/specs/modal-focus`).
- **2026-11-23 · A plain generic class, a record and a struct declare their type parameters**: only the component
  path wrote a class's type parameters, so `GestureRecognizerFactoryWithHandlers<T>` named `T` in its members and
  declared it nowhere, and the runtime's `tsc` refused it in the library (#1563). A generic record and struct had the
  same gap, and a record's members named its own type without its closure. One list, `TwinTypeParameters`, is now read
  by every kind of class, and a record names its own type by its closure. The class writer writes the list only in
  TypeScript, so a generic component compiled to plain JavaScript, which was `class Listing<TItem> {`, parses
  ([#1845](https://github.com/eQuantic/equantic-ui/issues/1845)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-23 · A host with no eqc says hot reload is off**: a server whose project is not built with eQuantic.UI.Sdk,
  as a host serving the pages of a library it references is, says once that hot reload is off for it and asks MSBuild
  no more, where its log opened with MSBuild's MSB4057 and "Build failed" and every save asked again and sent the page
  an error ([#1757](https://github.com/eQuantic/equantic-ui/issues/1757)). Proposed and archived through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-23 · A modal layer in a hidden adaptive arm lets go of the keyboard**: the web mounts every arm of an
  adaptive node and shows one, so a drawer left open in the compact arm kept its trap when the window widened, and
  held the keyboard in a layer nobody could see. The browser's focus trap controller now asks the gates around a
  layer when the Tab or the focus arrives, as the shortcut dispatcher asks them around a binding, and the topmost
  layer on screen owns the keyboard ([#1185](https://github.com/eQuantic/equantic-ui/issues/1185)). Proposed and
  archived through OpenSpec (`openspec/specs/modal-focus`).
- **2026-11-23 · A month grid counts in its culture's calendar**: a Bug under #1587
  ([#1617](https://github.com/eQuantic/equantic-ui/issues/1617)). `Calendar`, and the `DatePicker` that opens it,
  laid out a Gregorian month and titled it with the culture's own calendar's month names, so January 2024 was
  `دی 2024` in fa-IR, `محرم 2024` in ar-SA and `มกราคม 2024` in th-TH, whose calendar counts 2567. The vocabulary
  gains `CultureCalendar`, beside `CalendarNames`: a day's year, month and day in the format culture's calendar,
  its month's first day, and moves by months and years cut to the target month's last day, read from
  `DateTimeFormatInfo.Calendar` in .NET and from the calendar the culture's data carries in the browser (#1191).
  The grid counts its month, title, cells, announcements and moves through it, so in fa-IR January 17th 2024
  opens `دی 1402`, from December 22nd to January 20th. `CalendarNames`' `Intl` fallback names the Gregorian
  months, as a culture whose data did not travel counts them. Measured on both sides by
  `CultureCalendarTwinTests` in four cultures. Proposed and archived through OpenSpec (`openspec/specs/month-grid`).
- **2026-11-23 · A named argument beside an initializer keeps both**: a vocabulary record built with a named argument
  and an object initializer, `new TextRun(code, Mono: true) { StyleOverride = … }`, passes the initializer in the
  twin's config slot, where the defaults before it were counted from the arguments the syntax wrote, one went in
  twice, and the initializer landed in a slot nothing reads, so the run drew in the sentence's size once the page
  hydrated ([#1756](https://github.com/eQuantic/equantic-ui/issues/1756)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-23 · A text field a listbox hangs from is an editable combobox on Photon, and the option the
  keyboard is on is announced from it**: the code editor's go-to field read as a plain text field on Photon,
  where the web's text control is the combobox with the list's active option on it (#1083). It reaches the
  tree as the new `SemanticRole.EditableComboBox`, `AXComboBox` and `android.widget.EditText` (Core-AAM's
  pair), named by its label, valued by its text, saying whether its list is open. The row `ActiveIndex`
  counts to is announced politely from the field as it changes, and again when the list opens or the
  keyboard comes back to it; the anchored node keeps what it said, because the field's position keeps its
  text. The testing reader hears the web's input as the same role, so the semantics parity fixture compares
  the field open and closed. AppKit reads back "combo box". On Android the option is not heard yet: TalkBack
  reads a change only from a live region's node
  ([#1088](https://github.com/eQuantic/equantic-ui/issues/1088)). Proposed and archived through OpenSpec
  (`openspec/specs/native-accessibility`).
- **2026-11-23 · A type test against a type parameter is refused with EQ2016**: `x is T`, `x as T`, a type pattern
  `T t` and a `catch (T e)` were answered as `x != null`, true for any value, so a factory of one recognizer said it
  made every one. The browser carries no type arguments at run time: a closed construction is marked with them as
  text, and "is a `T`" takes a subclass, which no text answers. The test is now a build error that names the
  parameter and says what to write instead, documented here and on the wiki in every language
  ([#1846](https://github.com/eQuantic/equantic-ui/issues/1846)); whether generic code carries its type arguments is
  #755's question. Proposed and archived through OpenSpec (`openspec/specs/transpiler-expressions`).
- **2026-11-23 · An HtmlElement subclass runs its constructor as C# does**: a class over `HtmlElement` that took
  constructor parameters reached the browser without what its constructor does. `new Chip("a", 5).Says()` read
  `a|5` in .NET and `|` in the browser. The primitive path's parser kept a constructor reader of its own that stored
  no constructor's syntax, so no body ran, no parameter kept its default, every parameter landed on a member named
  after it, and a primary constructor was not read at all. It now reads constructors through the component path's
  `ParseConstructors`, and writes them through the writers the component branch uses. An expression-bodied
  `Render()` and a field's initializer, measured beside it, stay with their own issues, #1540 and #1541
  ([#1837](https://github.com/eQuantic/equantic-ui/issues/1837)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-23 · An ISO date that does not exist is refused in .NET's words**: a Bug under #1587
  ([#1616](https://github.com/eQuantic/equantic-ui/issues/1616)). .NET reads the ISO form through to the end and checks
  the date and the clock together, so `2024-02-30T10:00` is refused as a clock that does not exist is, naming the
  culture's calendar; the browser checked the date before it saw the `T` and said the text was not recognized. The
  reader now carries year-first numbers that name no date to the ISO clock and refuses them there, and keeps the plain
  refusal for a malformed clock and for a day that does not exist outside the ISO form. A `T` before a clock is the
  ISO form's only after three numbers with the year first, so `2024-02T10:00`, which the browser read as a date, is
  refused as .NET refuses it, and a `T` a letter follows names an unknown word. An offset past fourteen hours
  is checked last, after the date and the clock, as .NET checks it. Measured on both sides by
  `IsoRefusalConformanceTests` in four cultures. Proposed and archived through OpenSpec (`openspec/specs/runtime-dates`).
- **2026-11-23 · Photon names a combobox by its label**: Photon named a `Select`'s combobox by the option it showed,
  or by its placeholder, where the web names it by its label and reads the option as its value, so a reader heard
  the choice where the field's name belongs. Photon now reads it as the web does, and the eight entries of the
  semantics parity baseline that waited on this are gone ([#1328](https://github.com/eQuantic/equantic-ui/issues/1328)).
  Proposed and archived through OpenSpec (`openspec/specs/native-accessibility`).
- **2026-11-23 · Text runs right to left, and the web mirrors**: `TextDirection` and `Directionality` join the
  vocabulary, and a component reads its direction from the nearest `Directionality` or, with none, from the UI
  culture, on every target. The server writes the page's `dir` beside its `lang`, the culture data carries the
  direction, and a culture switch in the browser sets it again, with .NET as the one source. The web writes every
  start and end as logical CSS in both producers, so padding, positions, alignment and a shift toward the end mirror
  with that one attribute; tables, sheets, code and diagrams read left to right. The dashboard sample gains Arabic,
  and the Flutter parity row reads SAME for the web; Photon reads the direction and lays out left to right until
  after 1.0 ([#1568](https://github.com/eQuantic/equantic-ui/issues/1568)). Proposed and archived through OpenSpec
  (`openspec/specs/text-direction`).
- **2026-11-23 · The owner's pull requests are approved by a workflow, and a contributor's still wait for the
  owner**: since 2026-11-21 the `main` ruleset requires one approving review, so that a contributor's pull request
  waits for the owner, and every session works as the owner's account, which GitHub never lets approve its own pull
  request: the merge queue refused them all. `.github/workflows/approve-owner-pull-requests.yml` approves on
  `pull_request_target`, as `main` holds it and running nothing of the pull request, only when the author and the
  event's actor are the owner's account. The working agreement says who approves what
  ([#1847](https://github.com/eQuantic/equantic-ui/issues/1847)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-11-23 · VoiceOver walks into a Photon window on the Mac, and hears where the keyboard is**: VoiceOver
  stopped at the title bar, and the application's focused element was the window. Measured from outside with
  the AX API on the PhotonDesktop sample, every read of the tree built new elements and released the ones
  before (an element held across a second read answered `kAXErrorInvalidUIElement`), each element named a
  parent the window did not list, and nothing answered the focused element. The macOS bridge now keeps one
  element per node for as long as the node lives, told what the node says now; the content view is the
  `AXGroup` the window lists; and its focused element is the element of the node with the keyboard, with
  `NSAccessibilityFocusedUIElementChangedNotification` posted when the keyboard moves, which an observer
  hears ([#1111](https://github.com/eQuantic/equantic-ui/issues/1111)). Proposed and archived through
  OpenSpec (`openspec/specs/native-accessibility`).
- **2026-11-24 · A calendar's month is a grid with column headers on Photon, as on the web**: a `Calendar` and
  the `DatePicker` that opens one were a grid named by the month on the web, its weekday captions column headers,
  and a group of plain text on Photon, so a reader there lost the grid's rows and columns and the header that says
  which weekday a day falls on. Photon's semantics walk reads a `Navigable` as the tree or grid it says it is, and
  a grid's header row as column headers named by their words. The 32 semantics parity entries that waited on it
  are gone; four about the order Photon reads an anchored panel in moved to #1868
  ([#1330](https://github.com/eQuantic/equantic-ui/issues/1330)). Proposed and archived through OpenSpec
  (`openspec/specs/native-accessibility`).
- **2026-11-24 · A number's Clamp refuses a minimum above its maximum**: a Bug under #1587
  ([#1824](https://github.com/eQuantic/equantic-ui/issues/1824)). `Math.Clamp` over a number other than a decimal
  answered the maximum where .NET refuses a minimum above it (`Math.Clamp(2.0, 3.0, 1.0)` was 1), and the
  `Math.min(Math.max(…))` it was written as turned a NaN bound into NaN and dropped a negative zero's sign. Every
  number's `Clamp` and `ClampNative` now go to the runtime's `clamp` and `clampLong`, which refuse with .NET's
  `ArgumentException`, the values written in the culture as their type writes them, and compare in .NET's order.
  Measured on both sides by `NumberClampConformanceTests`. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
- **2026-11-24 · A runtime library's generic carries its type arguments**: a Bug under #1587
  ([#1863](https://github.com/eQuantic/equantic-ui/issues/1863)), found by #1563. eqc marked a closed
  construction with its type arguments only when the source declared its generic type, and an app reads the
  framework from metadata, so `new GestureRecognizerFactoryWithHandlers<HoldThenDrag>(…)` crossed unmarked and
  the browser took factories over different types for one runtime type. A generic the runtime library twins is
  marked as one the source declares is; the BCL's collections and constructions whose type arguments are known
  only at run time (#755) stay as they were. `RuntimeGenericClosureTests` reads a library from its image.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-classes`).
- **2026-11-24 · A conformance case's deadline counts its work, not the clock**: a Bug under #1587
  ([#1850](https://github.com/eQuantic/equantic-ui/issues/1850)). The Persian walk of
  `CultureCalendarConformanceTests` failed once in a whole Conformance run at a load over 100 and passed alone:
  `JsExecutor.Run` gave Bun 20 seconds on the clock, and at a load of 160 over 14 cores a process gets about a
  ninth of a core, so a walk of three seconds ran past it. `ChildProcess.Run` takes a deadline on work, the
  process's own processor time, beside the clock's, and the conformance runner hands its timeout as work: a
  translation that loops for ever is still killed, and a case a loaded machine slows is not. The walk, its
  Bun paused for 25 seconds, passes with it and fails at 20 seconds without it.
- **2026-11-24 · A date is read wherever .NET reads it**: three Bugs under #1587
  ([#1841](https://github.com/eQuantic/equantic-ui/issues/1841),
  [#1842](https://github.com/eQuantic/equantic-ui/issues/1842),
  [#1843](https://github.com/eQuantic/equantic-ui/issues/1843)), found reviewing #1616. The browser read the ISO
  form only where a text began, and now reads it after a designator, a clock or a zone, its clock in place of
  theirs, as .NET does (`PM 2024-01-15T10:00` is 10:00); a zone may lead the text. A day's name is read once
  anywhere between the parts and asked of the date last, after a clock that does not exist (`2024-01-15 10:00
  Monday` reads), where the browser read one only beside the date. A numeric date with two numbers of three
  digits or more, two years to .NET's lexer, is refused (`1/001/2024`). Measured on both sides by
  `DateOrderConformanceTests` in six cultures. Proposed and archived through OpenSpec (`openspec/specs/runtime-dates`).
- **2026-11-24 · A gesture of the app's own is recognized in C#, and competes for the pointer with the SDK's
  own in one arena**: an app subclasses `GestureRecognizer`, Flutter's protocol and names (it hears the
  pointers it allows, asks for one with `Resolve`, counts a deadline), and a `RawGestureDetector` hosts it
  through a `GestureRecognizerFactoryWithHandlers<T>`, keeping it across rebuilds and making a new one when the
  factory changes type. The arena and its router are written once in the vocabulary, run by Photon and run
  transpiled in the browser, and one fixture holds both to the same answers; the press, the drags, the sort,
  the context hold and the pans join it as members, keeping their own arming, so a screen with no detector
  behaves as before. On Photon the arena is Flutter's whole, a scroll view's pan included. In the browser the
  scroll is a member that wins by panning: measured in Chromium with real touch input, a hold of 600 ms kept
  every `touchmove` cancelable and the list still, and a swipe at once fired `pointercancel` at 16 px. Each
  pointer event now carries its time, `PointerEvent.TimeMs`. The dashboard's `/gestures` screen and its own
  `HoldThenDrag` show it on both targets ([#1563](https://github.com/eQuantic/equantic-ui/issues/1563)).
  Proposed and archived through OpenSpec (`openspec/specs/gesture-recognizers`).
- **2026-11-24 · A month grid stops at its calendar's range**: a Bug under #1587
  ([#1849](https://github.com/eQuantic/equantic-ui/issues/1849)). ar-SA's Um Al Qura calendar writes from April
  30th 1900 to November 16th 2077, and the grid's chevron past its last month, and its keyboard's page and
  section moves, asked a month the calendar refuses, so the press failed on both sides; at the Gregorian
  calendar's own edges, the years 1 and 9999, the grid failed to build. `CultureCalendar` gains `FirstDay` and
  `LastDay`, the grid stops there and counts its cells by day number, and the browser's calendars refuse a move
  past their range in .NET's words: Um Al Qura's and the Persian calendar's year range and the Persian
  calendar's last month, and a Gregorian or Thai date a `DateTime` cannot hold. Measured on both sides by
  `CultureCalendarTwinTests`; `CalendarTests` drives the grid at each edge. Proposed and archived through
  OpenSpec (`openspec/specs/month-grid`).
- **2026-11-24 · A Server Action states how long the browser waits for it**: the browser abandoned every
  action at 30 seconds, since eqc wrote each stub as `invoke('<id>', [args])` though the runtime has always
  taken a `timeoutMs`, and a real site's action that took 99.6 s left its page waiting for good while the
  server finished the work. `[ServerAction(TimeoutSeconds = 120)]` is read as a constant and handed to the
  stub as `{ timeoutMs: 120000 }`; none, or 0, keeps the 30 seconds and the stub's shape, and a value below 0
  or above 600 is refused at its line (EQ2017). Proved in `samples/DefaultUIDashboard`, where an action made
  to take 35 s and marked 60 answered in a browser
  ([#1881](https://github.com/eQuantic/equantic-ui/issues/1881)). Proposed and archived through OpenSpec
  (`openspec/specs/server-actions`).
- **2026-11-24 · A table pan's click guard leaves with its click or its table, and the runtime suite's teardown flake
  is gone**: a pan on a table viewport armed a capturing click guard on the window and removed it 400 ms later on a
  bare timer nothing cancelled. A spec torn down within those 400 ms had the timer fire against a window that had lost
  its methods (`target.removeEventListener is not a function`), failing runs in which every file had passed; in an app
  the guard outlived an unmounted table. The guard is the table's now: it goes, timer and listener, with the click it
  stops, and at once when the table stops being watched, which every table is now, observed or not, and the runtime's
  spec setup lets go of the tables each file leaves ([#1876](https://github.com/eQuantic/equantic-ui/issues/1876)).
  Proposed and archived through OpenSpec (`openspec/specs/table-viewport`).
- **2026-11-24 · A type parameter keeps its constraint and its casts in TypeScript**: since #1845 a generic class
  declared its type parameters by their names alone, so a member read on a `T` constrained to a class was refused by the
  runtime's `tsc`, and so was a call fed `(T)value`, written as the value alone. A type parameter constrained to a class
  that has a twin is now declared `T extends` that class, the class imported, and a cast to a type parameter is asserted
  `(value as T)`, in TypeScript only, wherever TypeScript has the parameter in scope (not in a generic local function's
  arrow, nor in a static member). A class the server keeps, an interface and the other constraints leave the
  parameter unconstrained, and no module's JavaScript changes
  ([#1854](https://github.com/eQuantic/equantic-ui/issues/1854), [#1860](https://github.com/eQuantic/equantic-ui/issues/1860)).
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-classes`).
- **2026-11-24 · A wiki branch merged and deleted while a merge group checks the wiki out is read from master**: a
  merge group's run reads the wiki's master with the wiki branch of every pull request already on main whose branch
  still waits, and the step after a pull request lands merges that branch into master and deletes it whenever the pull
  request lands. `queue_checkout` listed the wiki's heads once and fetched each branch afterwards, so a branch deleted in
  between failed its fetch, was reported as a branch that does not merge, and the queue dropped #1835. A branch whose
  fetch fails is now looked up again: when it is gone, master is fetched again and merged, since it holds that branch's
  pages, and only a branch the wiki still lists fails. The checkout's self-test stands a `git` in for the race
  ([#1862](https://github.com/eQuantic/equantic-ui/issues/1862)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-11-24 · An anchored panel is read right after its anchor on Photon, and a dialog panel's stop is the
  panel**: Photon's semantics walk read every overlay layer after the page, so an open menu, select, combobox list
  or calendar came after whatever followed its anchor, and a dialog panel's stop was the whole layer, with the
  scrim's dismiss button inside it. The walk now reads each anchored node's layer in place, after the anchor, as the
  web lowers the panel and as Flutter attaches an `OverlayPortal`'s child to the portal, and a dialog panel's stop
  is the panel, after the dismiss button. The four semantics parity entries of the open date picker are gone
  ([#1868](https://github.com/eQuantic/equantic-ui/issues/1868)). Proposed and archived through OpenSpec
  (`openspec/specs/native-accessibility`).
- **2026-11-24 · An out var keeps its type, and an internal enum gets its union**: two of the runtime `tsc` errors
  #1563 met. eqc declared an `out var` as `any`, so a list read through one walked `unknown` elements; it now declares
  an `out var` of a named type, or a list of one, by its type in TypeScript, and writes a miss's null as `null!`
  ([#1858](https://github.com/eQuantic/equantic-ui/issues/1858)). The generator of enum unions wrote them for public
  enums only, while a twin imports the union of whatever enum it names; it now writes every top-level one, internal
  ones included ([#1859](https://github.com/eQuantic/equantic-ui/issues/1859)). No module's JavaScript changed.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-expression-variables`, `transpiler-classes`).
- **2026-11-24 · A pager speaks the reader's language**: a Bug under #1587
  ([#1874](https://github.com/eQuantic/equantic-ui/issues/1874)). `Pagination` wrote "Previous", "Next" and each
  page's accessible name ("Page 3") in English in every culture. They come from `SdkStrings` now
  (`PreviousPage`, `NextPage`, `PageNumbered`), in every culture the SDK ships, as every other label of the SDK
  does. `PaginationTests` reads them in four cultures. Proposed and archived through OpenSpec
  (`openspec/specs/sdk-strings`).
- **2026-11-24 · The vertical arrows step a radio group and a tab strip forward on Photon, as on the web**: Photon's
  host mapped ArrowUp to +1 for every `Adjustable`, so a vertical `RadioGroup` or `Tabs` strip stepped backwards,
  where the web steps a tab list's and a radio group's vertical arrows in reading order. Both targets read one table
  now, `AdjustableKeys`, beside `NavigableKeys`: left and right step back and forward, a slider's up raises its
  value, a tab list's and a radio group's down is the next item. Right to left keeps the web's rule, which is
  WAI-ARIA's ([#1873](https://github.com/eQuantic/equantic-ui/issues/1873)). Proposed and archived through OpenSpec
  (`openspec/specs/adjustable-keyboard`).
- **2026-11-25 · Uploads hold many files at once and several instances of an app**: a site's back office
  lost 15 of 17 photographs a person picked on a phone. Twelve died at their creation: `FileUpload` started
  every file at once, the server allows five unfinished uploads per person, and the browser read the 429
  as a refusal. Three more were finished on one instance and refused by the instance their Server Action
  reached, since the store kept the uploads in one instance's folder and memory. A page now sends three
  files at a time, its first creation alone so a visitor's browser is named once (three sent together each
  named a visitor of its own, and two were refused at their first part), and waits out a 429 that carries
  `Retry-After`, which the server sets on the unfinished limit alone
  ([#1885](https://github.com/eQuantic/equantic-ui/issues/1885)). Where the uploads are kept became the
  app's choice: `IUploadStorage`, with `StoredUpload` as its record and `UseStorage<T>()` on `UseUploads`,
  over which the tus engine, the binding of a Server Action, the limits and the expiry all read; the
  folder stays the default, for one instance, and the server hands a storage only the ids it gives
  ([#1886](https://github.com/eQuantic/equantic-ui/issues/1886)). Proposed and archived through OpenSpec
  (`openspec/specs/file-uploads`).
- **2026-11-26 · A box's inset highlight is drawn on Photon, the padding box's top row as on the web**:
  `BoxStyle.InsetHighlight` documented both targets, and only the web drew it (an `inset 0 1px 0` box-shadow entry).
  No native project read the member, so a box that set it had its highlight in the browser and none on Photon. Photon
  now fills one dp row along the top of the box's padding box, past the border, clipped to its rounded corners, over
  the background layers and under the border. A test pins the web's shadow entry and Photon's pixels on the same boxes
  ([#1036](https://github.com/eQuantic/equantic-ui/issues/1036)). Proposed and archived through OpenSpec
  (`openspec/specs/box-paint`).
- **2026-11-26 · A collection's field and local keep their types in TypeScript**: a field of a queue was declared by a
  `Queue<T>` its module never imported, and a local built with `new` lost its element type, so the runtime's `tsc`
  refused a twin holding either. A field of every runtime collection class is now declared `any`, as a dictionary's was,
  and the factories carry the type arguments of the type they build (`$eq.collections.queue<Shape>()`), for `new` and
  for a collection expression, in a module written with type annotations, a type kept on the server as `any`
  ([#1866](https://github.com/eQuantic/equantic-ui/issues/1866)). No module's JavaScript changed. Proposed and archived through OpenSpec (`openspec/specs/runtime-collections`).
- **2026-11-26 · A component builds its child against the box its parent gives it**: the vocabulary
  gains `BoxConstraints`, the room a box may take (Flutter's value by name and shape), and
  `LayoutBuilder`, a node whose child is what its builder answers for the constraints its own box has;
  `eQuantic.UI.Components` gains `ConstrainedBox`, which applies constraints an author holds. Until now
  the window's size class was all the vocabulary answered, so a card three columns wide in a wide window
  was as narrow as a phone and nothing could say so. On Photon the builder runs in the layout pass and
  again only when the room or the node changes; on the web the server writes the box empty and the
  browser builds the child after hydration, so nothing under a builder gets server data and a decision
  that must render on the server stays with `AdaptiveNode`. Email refuses a `LayoutBuilder`. Everything
  is added and nothing breaks, so there is no Upgrading entry
  ([#1555](https://github.com/eQuantic/equantic-ui/issues/1555)). Proposed and archived through
  OpenSpec (`openspec/specs/layout`).
- **2026-11-26 · One rule says whether a class is a component, asked of the model**: eqc answered it in three places,
  and only the parser's asked the semantic model (`IsUiComponent`). A construction site, deciding which arguments a
  component's constructor leaves out for its dependencies, and the field-naming rule each walked the bases for the
  names `StatelessComponent`, `StatefulComponent` and `UiComponent` in any namespace, where CLAUDE.md allows a name
  heuristic only where the model cannot be asked. Both ask `IsUiComponent` now and their walks are gone. No module
  moves: the pins, the constructor-injection tests and a regeneration that writes no file prove it
  ([#1839](https://github.com/eQuantic/equantic-ui/issues/1839)).
- **2026-11-26 · A static generic class keeps its statics per closed type**: the twin was one class for every type
  argument, so `Cache<int>` and `Cache<string>` shared their statics and the second's static constructor never ran, and
  TypeScript refused its static members for reading the class's type parameter. The runtime now keeps one object per
  closed type (`$eq.statics(Cache, 'int')`), the class's static members read their statics through it, other code reaches
  the closed type it names, and the twin declares no type parameters. A type argument known only at run time is refused
  (EQ2018) ([#1855](https://github.com/eQuantic/equantic-ui/issues/1855)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-26 · A hold's, a drag's, a lost press's and a pan's click guards are one owned guard, and leave with their
  click or their owner**: a finger's hold that opened a menu, an armed drag and a press that lost its gesture arena
  each stopped the click their release ended in with a capturing guard that a bare timer removed (600 ms, 50 ms, and
  50 ms from the arena's end, after the arena had left the map its reset walks), the shape #1876 found in the table
  viewport's pan. One owned click guard (`dom/click-guard.ts`) now serves all four. It goes, timer and listener, with
  the click it stops, at once when its owner lets go (the context controller, a gesture controller's delegate, the
  arena's controller, a table), and otherwise after its time, so no timer of it fires after a spec's page is torn down
  ([#1889](https://github.com/eQuantic/equantic-ui/issues/1889)). Proposed and archived through OpenSpec
  (`openspec/specs/gestures`, `openspec/specs/context-requests`, `openspec/specs/gesture-recognizers`).
- **2026-11-26 · A class module imports the runtime's helpers where it writes them**: since #1805 eqc wrote
  `Uri.EscapeDataString(x)` as `$eq.uri.escapeData(x)` without registering the `$eq` import, and a class module took that
  import only from the strategies that registered it. A static class whose one runtime call was the escape shipped a
  module with no import: a real site's order pages loaded, then threw "$eq is not defined" once they hydrated. A class
  module now imports `$eq` wherever its emitted text names it, as a record's and a component's already did
  ([#1882](https://github.com/eQuantic/equantic-ui/issues/1882)). Proposed and archived through OpenSpec
  (`openspec/specs/module-imports`).
- **2026-11-26 · A save's edit to view is held by the work it does, and a loaded runner no longer fails it**: the
  web's edit-to-view held the warm median of three saves to 1.5s, and on loaded macOS runners the median moved with
  the load, 1509 and 1898ms on runs whose fastest saves were 1471 and 1074ms, dropping pull requests that never
  touched hot reload from the merge queue. eqc now writes the work each compile did into `EQC_TIMINGS` (whether it
  kept the compilation, the files it walked and compiled, the modules it wrote, the files and bytes bun wrote), and
  the measurement holds a save to the most any warm save did, which no load moves: a save of one screen compiles 1
  of 159 files, and one that recompiled them all fails at 159. The time is read on the fastest warm save, and a
  `dotnet watch` that exits before the app answers is started once more, its exit named with its output, its code
  and the load ([#1909](https://github.com/eQuantic/equantic-ui/issues/1909)). Proposed and archived through OpenSpec
  (`openspec/specs/hot-reload`).
- **2026-11-26 · A spreadsheet's alarms are held by the work they time, and a busy runner no longer fails them**: the
  spreadsheet's three perf alarms read the mean of forty timed steps or keys, and a busy macOS runner measured a
  scroll step at 21.6 ms against the 12 ms alarm, taking a pull request that touched no sheet out of the queue. As
  the table's were (#1397), each is now held by the work counted (the cells a step builds, and the layout nodes its
  frame walks, the same ones as the frame before it for a scroll step, a screenful for a key), beside the same
  loose time alarm read on the fastest run. Under a CPU load on every core the scroll step's mean was 13.2 ms and its
  fastest 3.9 ms. A step that rebuilt the window every time cost 4.4 ms at its fastest and fails the cell check
  ([#1915](https://github.com/eQuantic/equantic-ui/issues/1915)).
- **2026-11-26 · A still host asks for no frame while late work is posted around it, and the hot reload test says so
  every time**: `HotReloadTests.AnAppliedEditWakesEveryLiveHost` failed once under a load near 300, reading a still
  host's `NeedsRender` true before any edit was applied. A probe over the whole engine suite (#1239) named what could
  set it: work an earlier test left running, posted to the thread that draws after its test ended, which marked every
  live host's tree, and #1892 made a post the process's. A test now posts from another thread between a still host's
  frame and the assertion, and fails as the run did when a post marks every host again
  ([#1200](https://github.com/eQuantic/equantic-ui/issues/1200)).
- **2026-11-26 · A table's scroll step is held by the work it does, and a busy runner no longer fails it**: the
  table's perf alarm read the mean of forty timed steps on a shared runner, and a busy macOS runner averaged 22.9 ms
  against the 12 ms alarm on a pull request that touched no table. The guard is now the work a step does, counted,
  which no runner's load can move: the cells it builds, and the layout nodes its frame walks, the same ones as the
  frame before it. A step that rebuilt the window every time cost 1.4 ms, far under the alarm, and fails the count. The
  time alarm stays, loose, read on the fastest step, for the work per node and outside the tree that the counts cannot
  see ([#1397](https://github.com/eQuantic/equantic-ui/issues/1397)).
- **2026-11-26 · A type parameter constrained to an interface reads its members in TypeScript**: since #1854 a constraint
  to a class with a twin was written `T extends` that class, but an interface has no twin, so a type parameter
  constrained to one, the most common constrained generic in C#, stayed unconstrained and the runtime's `tsc` refused a
  member read on it. Every in-source interface whose twin can be written now gets one, a module holding
  `export interface` with each member's twin name and type beside a value of its name, and a constraint to it is written
  `T extends` it, imported. A generic interface, one with a static, default, event or indexer member, one extending
  another and one the server keeps get none and leave the constraint unconstrained. A value typed as an interface stays
  `any`, and the runtime library gains the twins of seven of its own interfaces, which its barrel re-exports as types,
  so the served runtime carries none of them
  ([#1878](https://github.com/eQuantic/equantic-ui/issues/1878)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-26 · A fill's edges land on whole device pixels on Photon, so a layer behind no longer shows through a
  shared edge**: two layers sharing an edge on a fractional device pixel each covered the same fraction of it, and
  the one behind survived as a hairline, a red line under a closed swipeable row on an Android emulator at 2.625
  device pixels a dp. A browser snaps a background's edges, and the web drew no line. `FillRRect` now snaps an
  axis-aligned fill's edges to whole device pixels, half up, leaving turned fills, discs and corners as they were, and
  `PushClip` snaps a clip the same way: the row draws both layers under its box's clip, and on the emulator the fill
  snap alone left the line, which the clip snap took away. 76
  goldens moved by their edge pixels only, each audited before it was regenerated
  ([#1344](https://github.com/eQuantic/equantic-ui/issues/1344)). Proposed and archived through OpenSpec
  (`openspec/specs/box-paint`).
- **2026-11-26 · An `out var` keeps its type in every scope that declares one**: since #1858 an `out var` of a named
  type was declared by its type in TypeScript only by the statements that put it in the enclosing block, and a loop's
  condition, a `using`, a `catch` filter, a switch's sections and guards, a switch expression's arms, an initializer and
  a constructor's base call still declared it `any`, so a list walked through it was refused by the runtime's `tsc`.
  Each scope now types it from the expression that declares it, and a loop's head starts it as `undefined!`, since a
  definite assignment is no part of that grammar. A `using` with no declaration holds its resource under one fixed
  name, where a fresh `Guid` wrote another module on every compile
  ([#1865](https://github.com/eQuantic/equantic-ui/issues/1865)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expression-variables`).
- **2026-11-26 · Each upload type has a file of its own, and main passes the one-type-per-file guard again**:
  #1891 added `UploadPlace` at the end of `UploadStore.cs` and `UploadsStorageChoice` at the end of
  `UploadsBuilder.cs`, two second top-level types the one-type-per-file baseline does not list, so
  `OneTypePerFileTests` failed on main and every merge group built on it. Each type moved, unchanged, to a
  file named for it; the baseline is untouched, since a new file never earns an entry
  ([#1893](https://github.com/eQuantic/equantic-ui/issues/1893)). No behaviour changes.
- **2026-11-26 · Every change that grows the served runtime records its delta, however small**: growth under the
  budget's 1% margin passed unrecorded, so the first change past it was handed everyone's bytes, as #1913 was. A change
  is now measured against the commit it is measured from, whose runtime the budget test builds as the Server does, and
  a change that grows or shrinks it by any byte fails until it records what it moved. The record is that growth, the 1% stays as
  the margin for noise, and a release's fold writes every delta as a row of `docs/SERVED-RUNTIME-GROWTH.md` with the
  pull request that added it ([#1922](https://github.com/eQuantic/equantic-ui/issues/1922)). Proposed and archived
  through OpenSpec (`openspec/specs/working-agreement`).
- **2026-11-26 · Inputs and pickers take a style of their own, and builders for what they repeat**: the inputs
  and pickers of the catalog had no `style`, so an app that wanted a field's radius or a calendar's cell size
  rebuilt the component (#1608, the first half of #1548, under the catalog customization of #1580, after the
  buttons' #1606 and the lists). Twelve components now take `style:`, mirrored by the `UI` factory and laid over the
  theme's slot with the record's `Merge`, so a member the instance sets wins and a null one stays the theme's:
  `InputTheme` for `TextInput`, `FormInput`, `SearchField`, `Select`, `FileUpload`, `TimePicker`, `DatePicker` and
  `DateTimePicker`; `SegmentedTheme` for `SegmentedControl`, `Stepper` and `CultureSwitcher`; `CalendarTheme` for
  `Calendar`. `DatePicker` and `DateTimePicker` also take `calendarStyle:` for the panel they open.
  `FormInput` hands its style to the `TextInput` it draws, `DateTimePicker` hands `style` to its date and time
  fields and `calendarStyle` to the date field's calendar, and `CultureSwitcher` hands its style to its segments.
  `Select` takes `optionBuilder` and `SegmentedControl` takes `segmentBuilder`, each a `Func<int, VisualNode>`
  (a `Select`'s index is flat across its groups): what it answers is drawn inside the part's chrome and the
  option's or segment's text stays its accessible name. Nothing is removed in behaviour; the constructors and
  factories widened and the old shapes went, as the preview rule says
  ([#1608](https://github.com/eQuantic/equantic-ui/issues/1608)). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
- **2026-11-26 · main's unrecorded served-runtime growth is recorded by who grew it**: `main` had grown 3,907 bytes
  gzipped past the base and its deltas, from #1852's record to f79bec9da, without a change recording them, and
  #1913, whose own growth is 106 bytes, met the ceiling. Measured at every first-parent merge as
  `docs/SERVED-RUNTIME-GROWTH.md` builds its tables, the 3,907 are an entry of their own,
  `main-growth-to-f79bec9da.json`, each merge's bytes in its row, rather than inside the delta of the change that met
  the ceiling ([#1922](https://github.com/eQuantic/equantic-ui/issues/1922)).
- **2026-11-26 · Photon fills an even-odd shape by its rule, as the web does**: `VectorShape.EvenOdd` reached the
  web as `fill-rule="evenodd"` and no Photon rasterizer, so a ring or a lake inside a region was drawn full on Photon
  and open on the web, and an even-odd input shape was painted over a hole it could not be pressed in (#674).
  `IconGlyph` now carries the rule, and CoreGraphics, Direct2D, Android and the portable rasterizer fill by it, a
  stroke staying a union. A drawing's shape hands its rule to its glyph, and an icon's path carries `fill-rule` on the
  web from C# and from the runtime alike. `IconGlyph`'s constructor and `Deconstruct` take a sixth member, `EvenOdd`
  ([#1210](https://github.com/eQuantic/equantic-ui/issues/1210)). Proposed and archived through OpenSpec
  (`openspec/specs/vector-shapes`).
- **2026-11-26 · Work posted to the thread that draws is the process's, and marks no host's tree**: a live region's
  test read `NeedsRender` true where the region owed nothing, now and then. A probe on the host's outside wakes, over
  the whole engine suite, named why. Every post to Photon's UI dispatcher marked every live host as changed, and an
  editor's fold answer posted from its timer's thread (about 3,000 posts in a run) or a tree view's load (about 390)
  told whichever test was running that its own tree had changed. In an app, the same post told every other window so,
  and a host that read itself changed scheduled nothing for a live region it owed. A post now queues and marks no
  host. The shells ask `PhotonHost.WantsFrame`: the host's own state, its own schedule, or work waiting for the thread
  that draws. `PhotonDispatcher.WakeOnPost` is gone ([#1239](https://github.com/eQuantic/equantic-ui/issues/1239)).
  Proposed and archived through OpenSpec (`openspec/specs/native-ui-dispatcher`).
- **2026-11-26 · The emission shapes are one file each, read from their folder**: the shapes eqc's twins once failed the
  runtime's `tsc` on were one inline source in `SharedComponentTranspilationTests` and one list of the modules' names
  that kept them out of the runtime, and every pull request adding a shape appended to both, so the merge queue met the
  conflict there three times. Each shape is now a file of its own under `tests/eQuantic.UI.Web.Tests/Fixtures/Shapes`,
  read from the folder, and a module is an in-test proof when it comes from no library source, so a new shape is its own
  new file. The committed modules and the runtime's `tsc` are unchanged byte for byte
  ([#1906](https://github.com/eQuantic/equantic-ui/issues/1906)).
- **2026-11-24 · A glyph turns, a drag, a sortable list and the arrow keys follow the direction the page
  reads**: #1568 mirrored what the layout says, and what only the SDK knows still read left to right: a
  back chevron pointed at the wrong edge in Arabic, a `Switch` dragged toward its end, the arrow keys of
  a tab strip and a horizontal scroll offset all meant the physical side. `IconGlyph` gains
  `MatchTextDirection` (Flutter's `IconData.matchTextDirection`), which the curated `ChevronLeft` and
  `ChevronRight` set and the web draws with `scale: var(--eq-inline, 1) 1`; a horizontal drag, a
  sortable list and a scroll offset are read toward the end and from the start; and
  `NavigableKeys.Move` and `AdjustableKeys.Step` take the direction, so ArrowLeft steps to the next
  item where the page reads right to left. A subtree under `Directionality(TextDirection.LeftToRight)`, and the code, table and
  sheet hosts, keep the English reading. Photon binds physical as logical and stays outside 1.0.
  `CatalogReadsNoDirectionTests` refuses a catalog component that picks a glyph from
  `ComponentContext.TextDirection` ([#1569](https://github.com/eQuantic/equantic-ui/issues/1569)).
  Proposed and archived through OpenSpec (`openspec/specs/text-direction`,
  `openspec/specs/adjustable-keyboard`).
- **2026-11-26 · A README capture that cannot be taken says why, at once**: `scripts/capture-readme.sh ios`
  built the Wallet, launched it and then ended naming nothing. On a Mac with the repository on an external
  volume the simulator's screenshot could not be written under `/Volumes`, and the `python3` had no Pillow,
  and both were sent to `/dev/null`: the target ended with no line, or with "no capture there" after a
  minute of retries. Pillow is now asked for before anything is built (`readme-captures.py ready`), only a
  picture of nothing is waited out (it exits with its own code, 3), a check that refuses for another
  reason and a screenshot that fails stop the target at once with their own words, and the simulator writes
  its screenshot into the temporary directory, from where it is moved into the raw captures.
  `scripts/check-capture-readme.sh` proves each case against stubs in CI
  ([#1198](https://github.com/eQuantic/equantic-ui/issues/1198)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-11-27 · 0.2.0-preview.73 released** from `763be66ae`. It ships a box that hands the text and icons
  inside it their look (#1577), text that runs right to left on the web (#1568), a `LayoutBuilder` that
  builds its child against the room its parent gives it (#1555), an app's own gestures in the SDK's arena
  (#1563), twelve inputs and pickers with a style of their own (#1608), uploads kept where `IUploadStorage`
  says and sent three at a time (#1885, #1886), and a Server Action that states how long the browser waits
  for it (#1881). The release folded 27 API files, sixty ledger entries and four runtime deltas, for a
  base of 399,799 bytes, and its contract breaks are on the Upgrading page. The tag's first run, on
  `7ae0c72a9`, failed two guards and published nothing: the served runtime's budget lost the release
  commit's parent, because the tags were fetched one deep and a tag at HEAD cut its history to a root,
  and a wiki mark dated `LayoutBuilder` to 0.2.0-preview.69. #1930 fixed both, and the tag moved to its
  merge, whose run published 54 packages at 10:19Z. An app restores at 0.2.0-preview.73 from nuget.org
  ([#1928](https://github.com/eQuantic/equantic-ui/issues/1928),
  *[v0.2.0-preview.73](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.73)*).
- **2026-11-27 · A Flexible takes what its hugging line leaves, and the Studio's search field stays in its cell**: on a
  line its content sizes, Photon offered a Flexible's max-content probe the line's whole room, so a text entry between
  its icon and its clear button took it all. The Studio's search field ran 88dp into the next grid column, whose stepper
  took the press meant for the clear button. The probe is now offered what the line has left, and flexibles that
  overrun it together shrink as a browser shrinks them, which puts the entry at 192dp, as the web lays it out
  ([#1256](https://github.com/eQuantic/equantic-ui/issues/1256)). Proposed and archived through OpenSpec
  (`openspec/specs/flex-layout`).
- **2026-11-27 · A release commit keeps the parent its runtime budget is measured from**: a Bug under #1587
  ([#1930](https://github.com/eQuantic/equantic-ui/issues/1930)). The `v0.2.0-preview.73` tag's run and main's run
  on the same commit failed, and nothing was published. The served runtime's budget (#1922) measures a change
  against the checkout's first parent, which CI checks out two commits deep. The jobs then fetched the release
  tags one deep, and on a shallow clone a fetch sets each tip's history to its depth. A release commit is its own
  tag's tip, so that fetch cut it to a root, where every commit no tag points at kept its parent. Both tag fetches
  are now two deep. `ReleaseCheckoutTests` rebuilds that checkout, runs every tag fetch it reads in `ci.yml` and
  refuses one that loses the parent: at one deep it failed, naming the command. The same runs found a wiki mark
  that dated `LayoutBuilder` to 0.2.0-preview.69, the version in the tree when #1555 was written, which the
  version-mark guard could tell only once the tag existed. It now says 0.2.0-preview.73 in every language.
- **2026-11-27 · A select is named by its label, on the web and on Photon**: a `Select` had no way to be named, and a
  combobox is never named from its content, so every select was announced with no name on every target (VoiceOver
  said "pop up button, Lisbon"), which fails WCAG 4.1.2. `Select` takes a `label`, as `TextInput` does: drawn above the
  field and left out of the reading, and handed to the trigger, so the field is a combobox named by it with the choice
  as its value on both targets. `LabelHidden` keeps the name for a form that draws its own label. The dashboard
  sample's select carries one ([#1838](https://github.com/eQuantic/equantic-ui/issues/1838)). Proposed and archived
  through OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-11-27 · An anchored panel stays inside the viewport, and a date picker's calendar hangs under its field's
  end**: a date picker hung its calendar from the opener's start, so on a field that spans its column the calendar
  left the viewport at every width, and the page scrolled sideways on a phone. It now hangs `BottomEnd`, and every
  anchored panel its placement would put past the viewport's start or end edge comes back inside, 8dp from it: on
  Photon once its layer is laid out, on the web by the runtime, which measures the panel CSS placed
  ([#1933](https://github.com/eQuantic/equantic-ui/issues/1933)). Proposed and archived through OpenSpec
  (`openspec/specs/anchored-panels`).
- **2026-11-28 · A box's gradient on Photon runs along CSS's line and mixes its stops as the browser does**: Photon ran
  a corner's gradient from corner to corner, where CSS's corner keywords turn the line until its middle passes through
  the other two corners, and it mixed the stops straight, where a CSS gradient mixes them premultiplied. Measured in
  Chromium 156 on a 400 by 240 box, black into white toward the bottom right reads 127 at the top-right corner, which
  Photon put 73.5% of the way along. Red into transparent reads (255, 0, 0, 127) at its middle over nothing, where
  Photon read (128, 0, 0, 128). `GradientLine.Across` places the box's and the text's line, and `Paint` names its
  `GradientInterpolation`, which the CPU and the shader mix alike: premultiplied for the box's gradient, its glow and
  the text's gradient, straight for an artwork's run, which is an SVG paint server on the web and mixes straight there
  too. The skeleton's glint now fades without the grey band the straight mix drew
  ([#1955](https://github.com/eQuantic/equantic-ui/issues/1955),
  [#1956](https://github.com/eQuantic/equantic-ui/issues/1956)). Proposed and archived through OpenSpec
  (`openspec/specs/box-paint`).
- **2026-11-28 · A Photon window composites a group's opacity once and blurs a backdrop, as the goldens
  always did**: the windows' paths, `MetalBackend.RenderToDrawable` and `VulkanSwapchain.Present`, opened
  a pass of their own and encoded into it, skipping the phase that draws each layer into a target of its
  own, so a group at half opacity read (216, 137, 137) where two of its children overlapped and (230, 188,
  188) where one was, and a glass over sharp stripes kept their full contrast. The offscreen path the
  goldens take was right, which is why none saw it. Every frame now takes one entry,
  `RhiRenderer.Render(DisplayList, IRhiFrameTarget)`, whose frame target is the last pass: a render target
  offscreen, the drawable on Metal, the acquired image on Vulkan. The per-command fallback and the two
  `Encode` overloads are gone, `PopLayer` refuses a pop with no layer open, and the targets a frame draws
  into come from a pool kept across frames, which a resize empties. They used to be created and disposed
  in every frame, 20.7 MB a frame for one layer at 2880 by 1800. This unblocks #1938's fade on Photon
  ([#1952](https://github.com/eQuantic/equantic-ui/issues/1952)). Proposed and archived through OpenSpec
  (`openspec/specs/frame-passes`, `openspec/specs/renderer-textures`).
- **2026-11-28 · A select's label of nothing but spaces names nothing, and the factory hides a label**: after #1838 a
  `Select` labelled with spaces drew an empty line above its field and named its combobox with spaces, and `LabelHidden`
  could be set only with `new`, while every tree is written with factories. A blank label is now no label on both
  targets, `UI.Select` takes `labelHidden` as `UI.DatePicker` does, and the test of a hidden label checks that nothing is
  drawn above the field, where it could not fail before ([#1988](https://github.com/eQuantic/equantic-ui/issues/1988)).
  Proposed and archived through OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-11-28 · A type a target-typed `new(...)` builds is imported**: a page that built a vocabulary record with a
  target-typed `new(...)`, as an argument in its tree or an element of a collection expression, wrote the type by its name
  and imported nothing, and hydrated into a `ReferenceError` while its server's HTML was right. Every construction that
  writes a twin's name now registers the type for the module's import, from the runtime or from its sibling module
  ([#1989](https://github.com/eQuantic/equantic-ui/issues/1989)). Proposed and archived through OpenSpec
  (`openspec/specs/module-imports`).
- **2026-11-28 · A box tiles a grid, a vector drawing or an image behind its content, with what CSS gives a page, on
  Photon as on the web**: `BoxStyle.Pattern` took only a 1dp grid, so a brand's texture behind a surface could not be
  written ([#1937](https://github.com/eQuantic/equantic-ui/issues/1937), the first slice of #1042).
  `BoxStyle.Patterns` now holds a list from a closed set, `GridPattern`, and `DrawingPattern` and `ImagePattern` under
  `ArtworkPattern`, with a visitor every realizer implements. The bar is the CSS backgrounds model: repetition per
  axis, spaced and fitted, an anchor with an offset, a size in dp, a fraction or a fit, the area the tiles are placed
  in and the one they are clipped to, a window attachment, and several layers.
  The web writes each layer as a `background-image` entry, a drawing as an SVG data URL encoded by one table on both
  sides. A layer that differs by mode or contrast picks its URL through custom-property toggles, set under the rules
  that already pick `Image.DarkSource`'s artwork. Photon composites each tile once and draws each layer in one
  `TiledTexture` command that samples it with repeat addressing, so no seam shows at any scale.
  Measured in Chrome 157, Firefox 159 and iOS 27's Safari, the engines disagree on snapping. Chromium snaps neither the
  period nor the phase, Gecko the phase, and WebKit both. So Photon keeps the exact geometry: a rounded 866 px period
  would drift 2.25 px from Chromium by the tenth 330 dp tile at 2.625. All three paint `fixed` as `scroll` under a
  transform, and iOS anchors it to the document.
  The desk sample found a defect that the checks of the stylesheet's text passed: the contrast toggles' default came
  after the query that flips them, and won. A test now reads the cascade's order. A grid in a bordered or rounded box
  now starts and stops where the web's does ([#1939](https://github.com/eQuantic/equantic-ui/issues/1939)).
  Two defects outside the slice were found and filed. Photon's `Image` ignores its `DarkSource`
  ([#1945](https://github.com/eQuantic/equantic-ui/issues/1945)), and a Photon app gets no `Vectors` catalog from its
  SVG assets ([#1946](https://github.com/eQuantic/equantic-ui/issues/1946)). Proposed and archived through OpenSpec
  (`openspec/specs/box-paint`).
- **2026-11-28 · A twin passes the runtime's strict tsc, for a function that reaches itself and a parameter nobody
  reads**: a method or a local function that calls itself, directly or through another, crossed with its return left
  to inference, which TypeScript cannot give a return that depends on the function itself (TS7023, TS7022). Such a
  function now declares the return C# declares (`Recursion`, `MethodLowering.Returns`). A lambda, an anonymous method
  and a local function kept a parameter their body never reads, which `noUnusedParameters` refused (TS6133): it now
  takes an underscore in its place, by the one rule a method had (`UnreadParameters`), so two discards are `_` and `__`
  where they were one name twice, and an anonymous method's parameters say their types
  ([#1991](https://github.com/eQuantic/equantic-ui/issues/1991),
  [#1992](https://github.com/eQuantic/equantic-ui/issues/1992)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
- **2026-11-28 · The navigation family takes a style of its own and builders for what it repeats**: `Tabs`, `AppBar`,
  `BottomNavigation`, `NavigationRail`, `Breadcrumb`, `Pagination` and `PageIndicator` take `style:`, a
  `NavigationTheme` laid over the theme's with its `Merge`, as the inputs take `InputTheme`. `Tabs` takes
  `tabBuilder`, the bottom bar and the rail take `destinationBuilder` and `Breadcrumb` takes `crumbBuilder`, each a
  `Func<int, VisualNode>` over the part's index, drawn inside the component's own chrome with the part's text kept
  as its accessible name. `Breadcrumb`, `Pagination` and `PageIndicator` gain the `UI` factories they lacked, which
  shadow their types' names where the declarative surface is imported. Each widened constructor replaced its old
  one, as a preview allows
  ([#1610](https://github.com/eQuantic/equantic-ui/issues/1610), under
  [#1549](https://github.com/eQuantic/equantic-ui/issues/1549)). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
- **2026-11-28 · The build lock serves its waiters in the order they arrived**: `scripts/one-build-at-a-time.py`
  retried a non-blocking `flock` every second, so the lock went to whichever waiter tried next, and on 2026-11-28 the
  build of #1556 waited 2h21m while later arrivals took their turns. Each waiter now leaves a ticket beside the lock,
  named by its arrival and locked while it waits, and only the oldest live ticket tries the lock; a dead waiter's
  ticket is unlocked, so it is skipped and blocks nobody. The holder still inherits the lock. The self-test runs five
  arrivals in order, which the old loop never did in four runs, and proves a killed waiter blocks no one
  ([#1990](https://github.com/eQuantic/equantic-ui/issues/1990)). Proposed and archived through OpenSpec
  (`openspec/specs/session-pipelines`).
- **2026-11-29 · A Photon field whose value fails its validation says so to the platform's reader**: `TextEntry.Invalid`
  reached the web only, as `aria-invalid`, so a screen reader on macOS or Android read an invalid field as if it were
  fine. `SemanticNode` now carries `Invalid`, macOS serves it as `AXInvalid` through the attribute API and Android as the
  node's content-invalid flag. UIKit has no invalid state in its public API, so on iOS VoiceOver hears the message the
  field's live region announces. `eQuantic.UI.Testing`'s `Announcement` reads `aria-invalid`, and the parity suite
  compares the state on both targets ([#1967](https://github.com/eQuantic/equantic-ui/issues/1967)). Proposed and
  archived through OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-11-29 · A text entry declares its typing to the parity fixture**: the web realizer's C# lowering of a
  `TextEntry` declared no `input` handler while its TypeScript twin installs one, and the parity spec filtered `input`
  out of an entry's events, so a twin that stopped wiring typing still passed. The server now declares an entry's
  `input` with nothing to run when it takes text, the spec compares it, and the fixture holds a field that takes text
  ([#1985](https://github.com/eQuantic/equantic-ui/issues/1985)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-11-29 · An initializer on a vocabulary class the runtime transpiles sets its members**: an app's object
  initializer on a class of the vocabulary whose twin the runtime transpiles crossed as a configuration its
  constructor drops, as `new BuildOwner(build) { HoldsEveryArm = true }` did. Only `[TwinIsTranspiled]` tells an app's
  build a transpiled twin from a hand-written one, and only Forms carried it, though the runtime transpiles Elements,
  Sorting and Gestures out of Primitives too: the test that holds the mark read a copy of the folder list that had
  stayed at Forms. It reads the one list the runtime transpiles them by now, the three folders carry the mark, and a
  base the runtime transpiles comes through the runtime to an app's class that extends it
  ([#1993](https://github.com/eQuantic/equantic-ui/issues/1993)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-classes`).
- **2026-11-24 · Buttons, selection controls and progress take a style of their own**: `Button`, `FormSubmit`,
  `IconButton`, `Chip`, `Checkbox`, `RadioGroup`, `Switch`, `Slider`, `ProgressBar`, `PullToRefresh` and `Skeleton`
  take their family's slot record as `style:`, laid over the theme's slot member by member, on the web, in the
  browser's twin and on Photon, and a `RadioGroup` draws its options with an `optionBuilder` while each option's
  name stays its accessible name. Eleven `style` entries leave the catalog's guard
  ([#1606](https://github.com/eQuantic/equantic-ui/issues/1606), the style and builders of
  [#1547](https://github.com/eQuantic/equantic-ui/issues/1547)). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
- **2026-11-27 · A component lays out its children with a layout written in C#**: a layout the vocabulary did not
  have (a masonry grid, a radial menu) had no door, and `docs/FLUTTER-PARITY.md` listed `CustomMultiChildLayout` and
  `CustomSingleChildLayout` as gaps (#1556, a block of the catalog's 1.0 under #191). `CustomMultiChildLayout`
  takes its children as `LayoutId`s and a `MultiChildLayoutDelegate` the app writes in C#, with Flutter's steps:
  `GetSize`, then `PerformLayout`, where `LayoutChild(id, constraints)` measures a child as the content of a box with
  those bounds and answers its size and `PositionChild(id, offset)` places it; `HasChild` and `ShouldRelayout`, and
  each child laid out exactly once, refused otherwise. A delegate may override `Layout` to size the node from its
  children, which Flutter's cannot. `CustomSingleChildLayout` takes a `SingleChildLayoutDelegate` and is laid out as
  a layout of one. The node takes its room as a `LayoutBuilder`'s box. Photon runs the delegate in its layout pass;
  the browser runs the transpiled delegate after its own layout, with the children the server wrote hidden until it
  places them, and again on every resize. Email refuses both nodes. The dashboard's layout page shows a masonry grid
  and a radial menu ([#1556](https://github.com/eQuantic/equantic-ui/issues/1556)). Proposed and archived through
  OpenSpec (`openspec/specs/layout`).
- **2026-11-27 · A part names or describes its nearest dialog, group, region or field**: a Task under #1550
  ([#1916](https://github.com/eQuantic/equantic-ui/issues/1916)). The family slices make a dialog's title, a field's
  label and helper and a group's heading nodes, and every nameable took its name as a string, so a title that is a
  component of the app's own named nothing. `LabelPart` and `DescriptionPart` mark the part that names, and the part
  that describes, the nearest nameable they reach: a modal layer, a dialog panel, a group, a live region, a text
  entry, a checkbox, a radio or a switch, over the string it carries. The web lists the parts' ids in
  `aria-labelledby` or `aria-describedby`, on the server's lowering and the browser's alike, and Photon names and
  describes the stop by the text under them, in `SemanticNode.Description`, which now carries a text entry's own
  description too. A node holding two fields a part could name is refused on every target in one sentence, and a
  field that names itself is never the one a title beside it names: such a title waits for the dialog or group around
  it and names no control further on. A part inside a part is words of the outer one, read once, and a field in a
  table's cell is named by its part as anywhere else. `SemanticsParityTests` reads the cases with
  their descriptions on both targets, and the component-parity fixture holds the two web producers to one markup.
- **2026-11-27 · A referenced project's type is reached where the module writes a reference to it**: a page
  that showed the app's own `Order` and named a referenced project's `Order`, a class that reads a file, only in
  a cast of a null, a `default`, a delegate's type, a constant in the old `is` form or a member of an enum nested
  in it, failed at the referenced project's file, though the module writes nothing of that `Order`. The module's
  `./Order` was mapped back by its name to every declaration the page's syntax names. Each writer of a twin's
  name now records the symbol it wrote it for (`WrittenTwins`): a construction, an annotation, a class's base, a
  static call or read, a reduced extension's home, a hydration spec, a union's cases, a constraint to an
  interface's twin. Where every use of a name
  in the module is a write on record, the import means those types alone; where a writer recorded nothing, it
  means what it meant before, so an unrecorded writer costs precision and never a type the module writes.
  `ImportsOnTheWalkTests` holds the imports still decided the old way in a baseline that may only shrink, and
  fails on any twin a module writes and neither imports nor declares, which is how a target-typed `new(...)` of
  the vocabulary reached the browser with no import (#1989)
  ([#830](https://github.com/eQuantic/equantic-ui/issues/830)). Proposed and archived through OpenSpec
  (`openspec/specs/referenced-projects`).
- **2026-11-28 · A Server Action validates its arguments' DataAnnotations before it runs, and a form shows the
  verdict on its fields**: an action's arguments reached the method unchecked, so an app validated by hand or not at
  all, and a form heard no server verdict without code of the developer's
  ([#1984](https://github.com/eQuantic/equantic-ui/issues/1984)). The endpoint now validates every deserialized
  argument with .NET's DataAnnotations: a parameter's own attributes, every attribute and `IValidatableObject` of a
  model, and, recursively, each property holding a model and each element of a collection, with a cycle ending the
  walk and a depth of 32 bounding it. A graph that carries no rule is never read, so an action whose arguments have
  no DataAnnotations runs as it did. A refusal is `400` `application/problem+json`, .NET's `HttpValidationProblemDetails` keyed by path
  (`Address.PostalCode`, `Items[0].Name`), in the page's culture, and the action never runs. The browser throws
  `ServerValidationException`, and `FormController.SubmitAsync` puts each message on the field its path names; an
  error naming no field now goes into `SubmitError`, in `ApplyServerErrors` called by hand too, where it was dropped.
  The walk is the SDK's own over `Validator`, because `Microsoft.Extensions.Validation`'s host API is experimental in
  .NET 10 (ASP0029) and finds a type only from a minimal-API endpoint or a `[ValidatableType]`; the keys are its keys,
  so the swap later changes no page. There is no opt-out: an action that must accept an invalid model takes a type
  without the attributes. The dashboard's `FormScreen` shows it, with a rule only the server can answer. Proposed and
  archived through OpenSpec (`openspec/specs/server-action-validation`).
- **2026-11-29 · 0.2.0-preview.74 released** from `1ef67fc56`. It ships a box that tiles a grid, a vector
  drawing or an image behind its content, on Photon too (#1950), an anchored panel and a date picker's
  calendar that stay inside the viewport (#1944), a Photon window that composites its layers and blurs its
  backdrops (#1965), Photon gradients that run as CSS draws them (#1996), navigation with a style of its own
  and builders (#2000), and icons, drags and keys that follow the direction the page reads (#1921). The
  release folded 14 API files, eighteen ledger entries and seven runtime deltas, for a base of 404,333
  bytes, and its contract breaks are on the Upgrading page. The tag's first run failed one test on its macOS
  job, a dispatcher test that passed on main's run of the same commit (#2016), and published nothing. A run
  again of that job published 54 packages at 14:24Z. An app restores at 0.2.0-preview.74 from nuget.org
  ([#2014](https://github.com/eQuantic/equantic-ui/issues/2014),
  *[v0.2.0-preview.74](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.74)*).
- **2026-11-29 · A calendar fits its column, a phone, and the app's week**: a calendar's header reads the culture's
  short day names, .NET's `ShortestDayNames`, in every culture: pt-PT's abbreviated names were whole words cut to
  "domi…" in a 44 dp column, and en-US now reads "Su", fr-FR "di", de-DE "So.". The server sends the table with the
  culture's format data and the browser reads it verbatim; a culture switched while its data could not be fetched
  reads `Intl`'s abbreviated names, pinned and documented. `Calendar`, `DatePicker` and `DateTimePicker` take
  `firstDayOfWeek`, and a `DatePicker` opens its calendar in a `BottomSheet` in a compact window, on the web and on
  Photon. A modal layer leaving with its exit motion on the web stops being a trap as it starts leaving, so a sheet,
  a dialog or a drawer closed with Esc gives the focus back to its opener instead of the page's body ([#2019](https://github.com/eQuantic/equantic-ui/issues/2019),
  [#2020](https://github.com/eQuantic/equantic-ui/issues/2020), under
  [#202](https://github.com/eQuantic/equantic-ui/issues/202)). Proposed and archived through OpenSpec
  (`openspec/specs/month-grid`).
- **2026-11-29 · A cast of an enum value typed `any` passes the runtime's strict tsc**: a BCL enum such as
  `DayOfWeek` has no union type in the runtime, so its value is typed `any`, and eqc read its number from an object
  literal indexed by that value, `(({ 'sunday': 0, … })[day] ?? day)`, which the strict `tsc` refused (TS7053): the
  calendar's `(int)day` on #2019's branch did not build, and neither did a hash of such a value. Where the module is
  TypeScript the table is now written as an object any key indexes (`as Record<string, number>`), and the JavaScript
  is the same as before. The calendar reads its week start as `(int)day` again, where #2029 went around the cast with a `switch`. A shape transpiled into the runtime's fixtures, and the calendar, fail the strict `tsc` without the change
  ([#2025](https://github.com/eQuantic/equantic-ui/issues/2025)).
- **2026-11-29 · A local inferred from this is its class**: a local C# infers from `this` (`var n = this`) crossed with
  no type, so TypeScript typed it as the polymorphic `this` and the runtime's `tsc` refused another instance assigned to
  it (TS2322), the next of a walk or a sibling, where #1483 had fixed a declared one. It crosses typed as the class, and
  as the class or null only where a value assigned to it later may be null by C#'s flow state, so a closure that reads
  it reads an instance ([#1995](https://github.com/eQuantic/equantic-ui/issues/1995)). Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-statements`).
- **2026-11-29 · A Photon app gets the `Vectors` catalog of its SVG assets**: only `eQuantic.UI.Sdk` ran eqicon's
  `vectors` command, so a screen that named `Vectors.DeskTile` compiled on the web and failed on Photon, and the
  desktop sample's desk carried its two SVGs as text in C# and parsed them itself. `eQuantic.UI.Sdk.Native` now
  carries the web SDK's two targets and their two properties, writes the same catalog from the same `Assets` folder
  before the compile, and leaves the SVGs out of an Android package's assets, where nothing read them. eqicon
  removes the catalog an earlier build wrote once no drawing is left, which on Photon, with no prune of stale
  generated files, kept `Vectors.Mark` compiling after its file was gone. Each SDK ships
  its own `Sdk.targets`, so a test compares the two definitions element for element. Without the change the desk
  does not compile (`CS0103` on `Vectors`), and a consumer of the native SDK gets no catalog
  ([#1946](https://github.com/eQuantic/equantic-ui/issues/1946)). Proposed and archived through OpenSpec
  (`openspec/specs/vector-catalog`).
- **2026-11-29 · Main is green again: a radio option's colour is expected as the atomizer writes it**: #1999 brought
  the radio group's option builder with a test that expected the option's text colour as `TokenCss.Value` wrote it,
  and #2013, which landed right after, writes a colour with a More pair behind the contrast toggles while a theme's
  colour is still read through its variable with its Standard pair as the fallback. Each passed alone, and main's
  web job failed on every system. The realizer writes what #2013 means, so the test was stale: it now reads the rule
  from the atomizer's own map (`ThemeVarMap.Rewrite`), and fails on a realizer whose option text loses the theme's
  variable, and with it the More pair, which the Standard pair alone would have let through
  ([#2021](https://github.com/eQuantic/equantic-ui/issues/2021)).
- **2026-11-29 · A recycled frame fills the region lists of the frame before last**: the pressed frame's allocation
  guard read 34,849 bytes on the queue's Linux runner, over its 34,816 ceiling, where it had read 31,246 in October. A
  bisection found two steps, #1211 (+1,344 bytes) and #1884 (+928), and every frame allocated its thirteen region lists
  afresh, so a frame cost more each time a region grew. A host that recycles its frames now hands the frame before last
  to the next one, which fills its lists, and the guard reads a steady frame, after the JIT's final tier, the least of
  five batches: 28,312 bytes, under a ceiling of 31 KiB ([#2008](https://github.com/eQuantic/equantic-ui/issues/2008)).
  Proposed and archived through OpenSpec (`openspec/specs/frame-passes`).
- **2026-11-29 · A subtree fades along a gradient of any number of stops, on the web and on Photon, and Cura's azulejo
  is written in C#**: a brand's surface that fades its texture out toward an edge could not be written
  ([#1938](https://github.com/eQuantic/equantic-ui/issues/1938), the second slice of #1042). `OpacityMask(gradient,
  child)` now fades any subtree along a `LinearOpacityGradient` (an angle, its line long enough to touch the corners) or
  a `RadialOpacityGradient` (a centre in fractions of the box and a `RadialExtent`: fractions, dp or one of CSS's four
  sizes), with `OpacityStops` of any number, fixed up as CSS Images 4 fixes them: an offset below an earlier one moves
  up to it, repeated offsets make a hard step, and offsets outside 0..1 stay.
  The web lowers it to one wrapper element carrying `mask-image`, written alike by the server and the runtime's twin.
  Photon draws the subtree into the group layer `BeginLayer` already opens and composites it once through a new
  shader entry, `opacity_mask_composite`, which reads the stops texel by texel from a 2D texture of a new data format,
  `R32Float`, on Metal, Vulkan and the Reference backend, live windows included, and finds the stop at a pixel by a
  binary search: a hundred thousand stops draw within the parity tolerance on all three, and a list longer than the
  4096 × 2048 a texture every device holds is resampled by index, never refused. Every number of a mask is finite and
  at most a million either way, refused naming its parameter on both sides, since a larger one was written on the web
  as `Infinity%`, which drew the subtree unmasked. A mask and a pattern held in a page's state come back as the kind
  they are, since each now names its kind (`GradientKind`, `PatternKind`) and the payload carries it, and on the web a
  mask around a box that paints nothing no longer takes the presses meant for what lies under it in a `Stack`. A decoration that reaches past its
  surface needed no new member, only pins on both targets. Cura's azulejo is written in C# on `/azulejo` and on
  PhotonDesktop's Studio screen, and a new step of CI's samples job holds headless Chrome to the Reference backend's
  goldens: the fade probe's alpha within 2/255, and the hero within 4/255 on 99% of its pixels.
  The design was measured before it was fixed, in Chrome 157 and Firefox 159. The mask's geometry matched the analytic
  opacity within 0.5 to 1/255, a hard stop was exact in both, which is why Photon reads its stops exactly rather than
  from a filtered ramp, and a mask changed no hit test. The browsers blend sRGB-encoded values, where Photon blends in
  linear light, so Cura's dark slabs are held by each target's own golden and fenced from the comparison.
  The node was first called `Masked`, along a `Mask`. It takes WPF's word, `OpacityMask`, because in .NET a mask alone
  is a field's input pattern, and `Mask` stays free for `MaskedInput` (#1966).
  The Vulkan path was proved on Mesa's lavapipe under synchronization validation, in a throwaway run (46267248673)
  whose masked layer, turned mask and live window passed with the validation clean. Fourteen mutations were each caught,
  filtered stops among them, which soften a hard stop by up to 197/255.
  Defects found and filed on the way: a Photon window drew no offscreen layer
  ([#1952](https://github.com/eQuantic/equantic-ui/issues/1952), fixed by #1965); Photon blends translucency in linear
  light ([#1953](https://github.com/eQuantic/equantic-ui/issues/1953)); on the web a `Positioned` past an unclipped
  `Stack` paints over the stack's neighbours ([#1954](https://github.com/eQuantic/equantic-ui/issues/1954)); a Photon
  diagonal gradient ran corner to corner and interpolated its stops straight
  ([#1955](https://github.com/eQuantic/equantic-ui/issues/1955) and
  [#1956](https://github.com/eQuantic/equantic-ui/issues/1956), fixed by #1996); and a page that built a vocabulary
  record with a target-typed `new` hydrated into a `ReferenceError`
  ([#1989](https://github.com/eQuantic/equantic-ui/issues/1989), fixed by #1998). Proposed and archived through
  OpenSpec (`openspec/specs/box-paint`, `openspec/specs/layout`).
- **2026-11-29 · An app token's More pair reaches the web**: an app's own `ColorToken` with a More pair stepped up on
  Photon and never on the web, which wrote it with its Standard pair and flipped the contrast toggles only when a theme
  token differed at More. A token with a More pair is now written with both pairs behind the toggles, on the server and in
  the runtime's twin, and the stylesheet flips them under `prefers-contrast: more` whatever the theme states. A theme
  colour is still read through its variable, so its class does not change. A text and a tile tinted by one app token
  step up on both targets, measured in Chrome ([#1951](https://github.com/eQuantic/equantic-ui/issues/1951)). Proposed
  and archived through OpenSpec (`openspec/specs/design-system`).
- **2026-11-29 · The SDK's own code is written in C# 15, on .NET 10**: the projects directly in `src/` and `tests/`
  compile with `Microsoft.Net.Compilers.Toolset` 5.9.0 from restore and `LangVersion` `preview`, with `global.json`,
  the targets and CI unmoved, while the samples, the templates and `tools/` keep the .NET SDK's C# 14. The three
  types C# 15 asks of the runtime are compiled in, internal, where a project sets `EqCSharp15Types`, and
  `ContractSurfaceLanguageTests` fails on a union or a closed type an app could see in a contract assembly. The
  server's subscription answer is a union, an upload's place a closed hierarchy, and the code engine's keymap drops a
  flag for a labeled `continue`, held on both sides by a twin test
  ([#2018](https://github.com/eQuantic/equantic-ui/issues/2018), under
  [#160](https://github.com/eQuantic/equantic-ui/issues/160)). Proposed and archived through OpenSpec
  (`openspec/specs/release-contract`).
- **2026-11-29 · The twin's half of a theme colour reading its own variable has its test**: a runtime spec mirrors
  `ContrastLevelStylesheetTests.ARoleWhosePairAnotherRoleShares_ReadsItsOwnVariable`, so the twin's half of #1951's
  round-1 fix (the map matches a value whole first, and the colours written with a More pair first) fails a test when
  it goes, as the C# half already did ([#2030](https://github.com/eQuantic/equantic-ui/issues/2030), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-11-30 · A theme colour is rewritten once in a composite value**: the web's theme colour map, on the server and
  in the runtime, reads a border, a shadow or a gradient once, start to end, so a colour's fallback is its own Standard
  pair and never another role's variable written inside it. A theme whose plain role shares the Standard pair of a role
  with a More pair wrote `var(--eq-color-border-strong, var(--eq-color-border, …))` inside a border; the atomizer's
  shared fixture now pins that theme's composites on both sides
  ([#2009](https://github.com/eQuantic/equantic-ui/issues/2009), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-11-30 · A write on record is one the module makes, so a base's import is decided by its writes**: the record
  of the twins a module writes (#830) counted writes the module never made, which kept their names on the walk.
  A property's type was recorded where its getter or the compiler's accessors would be written, an auto-property's
  included, which has none; and an `out var`'s type was recorded while its declaration was decided, though two
  declarations of one name with different types are written `any`. Both record what is written now. The baseline of
  imports decided by the walk shrinks from three lines to none (`EmittedFlex: EmittedShape`, `EmittedFramed:
  EmittedShape`, `EmittedScopes: EmittedPointer`), and #1897's `FocusScopeNode: FocusNode` needs none
  ([#2040](https://github.com/eQuantic/equantic-ui/issues/2040)).
- **2026-11-30 · An image on Photon follows its dark artwork, and a decoded image is counted wide**: Photon draws an
  `Image`'s `DarkSource` in dark mode and its `Source` otherwise, as the web does, and a mode switched with the window
  open draws the other. A decoded image's RGBA bytes are counted once, by `RgbaImage.ByteCount`, in a type no product
  overflows, and an image an array cannot hold is refused with its size before anything is allocated; the CoreGraphics
  and WIC loaders, which counted in `int` and could decode short, ask it
  ([#1945](https://github.com/eQuantic/equantic-ui/issues/1945), [#1949](https://github.com/eQuantic/equantic-ui/issues/1949),
  under [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)). Proposed and archived through OpenSpec
  (`openspec/specs/native-images`).
- **2026-11-30 · An iOS field with no autofill hint keeps the app open**: the phone's keyboard on iOS closed the app
  whenever it was configured for a field that asks no autofill (a plain, number or decimal field, an obscured one, a
  code surface): it handed the .NET binding of `textContentType` a null the binding refuses to pass on, so the Wallet's
  Detail screen, whose sheet puts the caret in its amount field, closed at launch. The session now says which autofill
  a field asks, and none goes to UIKit as nil, its own default, through the setter's message. `check-ios-launch.sh`
  launches the Detail screen too and fails when the app is gone before its frames
  ([#2047](https://github.com/eQuantic/equantic-ui/issues/2047), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-11-30 · The contrast e2e marks the page once it has hydrated**: `tests/e2e/tests/contrast.spec.ts` marked
  the muted elements once `load` fired, and on a loaded machine the page hydrated after the marking. Hydration writes
  each served element's attributes as the client's tree says them (#1302), so the marks went with them and the case
  read back no colour at all: one case failed in each of two runs of the whole suite. The cases now wait for the
  page's hydration record and the frames after it. With hydration held until the marking, main's spec fails and this
  one passes ([#2037](https://github.com/eQuantic/equantic-ui/issues/2037), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-11-30 · The hydration e2e reads the arm the window holds**: two cases of `tests/e2e/tests/ssr-hydration.spec.ts`
  failed on main since #1794, which holds the one arm of an adaptive node the window resolves once a page has
  hydrated, with its gate kept as the arm's box: they compared the hydrated page with the server's markup of every
  arm. They now read the server's markup through that rule first, and fail on the commit before #1794, where the
  browser kept every arm. The suite does not run in CI ([#2034](https://github.com/eQuantic/equantic-ui/issues/2034),
  under [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-11-30 · The runtime's twins carry both sides of a merge**: #2042 reached main with main's side of five
  generated files that had conflicted when main was merged into it (`UI.ts`, `ChildSlots.ts`, their maps, and
  `node-kinds.generated.ts`), so the browser's vocabulary missed the opacity mask while carrying #2041's parts. The five
  are written again by their writers, never merged by hand, and the pins that compare them with those writers pass on
  main again ([#2053](https://github.com/eQuantic/equantic-ui/issues/2053), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-11-30 · The browser's vocabulary carries the custom layouts**: #2046 reached main with main's side of five
  generated files that had conflicted when main was merged into it (`UI.ts`, `ChildSlots.ts`, their maps, and
  `node-kinds.generated.ts`), so the browser's vocabulary missed `CustomMultiChildLayout`, `CustomSingleChildLayout`
  and `LayoutId` while carrying #2042's opacity mask. The five are written again by their writers over main, and the
  pins that compare them with those writers pass again. The browser's `layerCore`, which decides whether a stack's
  layer takes presses, now sees through `LabelPart`, `DescriptionPart` (#2041) and `LayoutId` as the C# one does,
  which `TheBrowsersLayerCore_SeesThroughEveryTransparentWrapper_AndNothingElse` compares
  ([#2056](https://github.com/eQuantic/equantic-ui/issues/2056), under
  [#191](https://github.com/eQuantic/equantic-ui/issues/191)).
- **2026-11-30 · Buttons, chips, checkboxes and radio groups take the developer's own content**: a Task under #1547
  ([#1607](https://github.com/eQuantic/equantic-ui/issues/1607)). A button, a submit, a chip, a checkbox and a radio
  group took what they show as a string. `Button`, `FormSubmit` and `Chip` now take a `child` node, `Checkbox` a
  `title` node and `RadioGroup` a `title` node, each drawn in the look the control's box states (#1577), so a string
  or a bare `Text` looks as it always did and a node of the app's own keeps its own look. A chip takes an `avatar`,
  in whose place a selected filter chip draws its check, so it keeps its width when it toggles. A control is named by
  the words of its content on both targets, so a child that is a component of the app's own still names it. A titled
  checkbox is named by its title, a part inside it, so a heading beside a list of checkboxes names the group around
  them, and a radio group is named by its heading through #1916's part, a radio group now being a nameable control in
  that rule; a disabled one, one with no handler and one with no options are no group, and their heading stays text.
  The `label` parameters and members of those five controls are gone, a preview break with one migration line each.
- **2026-11-30 · Inputs and pickers take the developer's own content**: a field's title, helper and error are nodes
  of the app's own, drawn in the look the field states for each, and the title names the entry while the helper or
  the error describes it through #1916's parts, so a title that is a component of the app's own names the field by
  the words it draws, on the web and on Photon. A field named in a cell of its own takes `semanticLabel`, a string
  never drawn, and a hidden title with none is refused. A select's hint and an upload area's title and hint are
  nodes, and `MoneyInput` and `NumberInput` take a style. The naming parts' claim is narrower on the three
  producers: a control that names itself is claimed against the parts that name, and the description beside it
  still describes it. A picker's drawn title does not name it yet
  ([#2061](https://github.com/eQuantic/equantic-ui/issues/2061))
  ([#1609](https://github.com/eQuantic/equantic-ui/issues/1609), under
  [#1548](https://github.com/eQuantic/equantic-ui/issues/1548)).
- **2026-12-01 · 0.2.0-preview.75 released** from `8aff86574`. It ships a subtree that fades along a gradient of
  opacities, on the web and on Photon (#1938), the SDK's own code written in C# 15 on .NET 10 while its public
  surface stays C# 14 (#2018), a calendar that heads its columns with the culture's short day names and starts its
  week where the app says (#2019), buttons, selection controls and progress with a style of their own (#1606), Server
  Actions that validate their arguments (#1984), parts that name what they stand beside (#1916), a component that
  lays out its children in C# (#1556), and an iOS field that no longer closes the app when it takes focus (#2047).
  The release folded 18 API files, twenty-four ledger entries and eleven runtime deltas, for a base of 410,386
  bytes, and its contract breaks are on the Upgrading page. The tag's first run failed one guard on its three web
  jobs: two wiki version marks still named an earlier release, and were corrected on the wiki. Its failed jobs were
  run again and published 54 packages at 01:33Z. An app restores at 0.2.0-preview.75 from nuget.org
  ([#2057](https://github.com/eQuantic/equantic-ui/issues/2057),
  *[v0.2.0-preview.75](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.75)*).
- **2026-12-01 · A mask engine answers what .NET's MaskedTextProvider answers**: the first of the five pull requests of
  the masked field. `eQuantic.UI.Masking`, an assembly both SDKs deliver with its namespace in scope, holds the mask
  engine, held to a corpus of 86 cases measured from .NET 10's real `MaskedTextProvider` and from winforms'
  `MaskedTextBox` composites transcribed over it, pinned and regenerated only under `EQ_UPDATE_MASK_CORPUS=1`, and run
  again under .NET and by its twin in the served bundle. `MaskFormatter` edits as `MaskedTextBox` edits, insert and
  overwrite, Backspace and Delete over a literal, a paste fitted character by character, held to the real composites
  over 2,000 seeded edits per corpus mask, and keeps an undo history `MaskedTextBox` does not have, cut when the page
  writes the field. The vocabulary gains the hook: `ITextInputFormatter`, `TextEdit`, `TextEditKind`, `TextCommand`
  and `TextEntry.Formatter`, which `TextInput` and `FormInput` hand on, and `TextEditingValue` moves to
  `eQuantic.UI.Primitives`. eqc carries a culture's `DateSeparator` and `TimeSeparator`, which were EQ2004. No host
  asks the formatter yet: the web's and Photon's halves follow
  ([#1966](https://github.com/eQuantic/equantic-ui/issues/1966), #1968 to #1974). Proposed and archived through
  OpenSpec (`openspec/specs/mask-engine`).
- **2026-12-01 · A picker is named by its drawn title**: a combobox, the trigger a listbox hangs from, joins #1916's
  nameable controls on the server's lowering, the browser's and Photon's semantics, so a `TimePicker`'s title, and a
  `DateTimePicker`'s time title, name the picker by the words they draw, an app's own component included, where the
  SDK's "Choose a time" named it and an app had to repeat the title in `semanticLabel`. `Select` takes `title:` and
  `semanticLabel:` where it took `label:`, and `TitleHidden` where it took `LabelHidden`, refused with no name, and
  its title is read where it stands as a field's is
  ([#2061](https://github.com/eQuantic/equantic-ui/issues/2061), under
  [#1548](https://github.com/eQuantic/equantic-ui/issues/1548)).
- **2026-12-02 · Lists and tables take a style of their own, and a table builders for its headings and cells**: a Task
  under #1551 ([#1614](https://github.com/eQuantic/equantic-ui/issues/1614)). `Accordion`, `Divider`, `List`,
  `ListDetail`, `ListItem` and `SwipeableRow` take a `ListTheme`, `Card` a `CardTheme`, and `Table` and `DataTable` a
  `TableTheme`, each laid over the theme's slot with the record's `Merge`. A `List` and a `ListDetail` hold what the
  developer built, so they lay their style over the theme's list slot for their subtree through a `Theme`, the first
  component of the SDK to place one, and a row's own style still wins. `Table` takes a header and a cell builder, and
  `DataTable` a header builder, which draw the content while the table keeps its chrome and a column's name stays the
  name its sort press is read by. `TableView` has no look of its own and keeps none. Placing a `Theme` showed two
  bugs no component had reached, fixed in the same pull request: a tree drawn once built the components under one
  with the outer theme ([#2081](https://github.com/eQuantic/equantic-ui/issues/2081)), and now draws with the
  subtree's theme, as a frame does; and a call to `theme.With(…)` crossed to the browser as a member its theme does
  not have ([#2082](https://github.com/eQuantic/equantic-ui/issues/2082)), so `AppThemeExtensions` is the runtime's.
- **2026-12-04 · A framed page and the page that frames it speak to each other**: `WebFrame` was isolated with
  no way back, so an editor framing the site it edits could not hear which text was tapped nor tell the frame to
  read its texts again. The frame gains `OnMessage`, which hears the document it loaded from that address's
  origin alone, and `Post`, a `FramePost` it sends once per version to that origin; the framed page takes
  `IFrameHost` (`IsFramed`, `Post`, `Subscribe`), which talks only to the origins the app allows with
  `AllowFrameHostOrigins` or `EQuantic:FrameHost:AllowedOrigins`, and is inert outside a frame and on the server.
  Those origins alone may frame the app's pages, besides its own, with the Content-Security-Policy on (its
  `frame-ancestors`) or off (`frame-ancestors 'self'` and the frame hosts on every page), so a page that shows
  editing controls when framed cannot be framed by another site. A value that is not an origin stops the app at
  start, the wildcard, `null` and a second directive among them, and so does a plain `http` one outside
  Development unless its host is the loopback. A frame that talks without `SameOrigin`, or to a document handed
  over whole, has no origin a message could be traced to, and both realizers refuse it, naming the fix, rather
  than give it a channel that hears nothing. A message is two strings in one tagged JSON
  string. A frame now takes the pointer, as a scroll view does: it inherited the `pointer-events: none` of
  the column around it, and a press inside a framed page went to the page behind it. Measured in Chromium with
  the sample framing itself under the machine's other name, both ways and with every other origin dropped
  ([#2078](https://github.com/eQuantic/equantic-ui/issues/2078), under
  [#898](https://github.com/eQuantic/equantic-ui/issues/898)). Proposed and archived through OpenSpec
  (`openspec/specs/embedded-documents`).
- **2026-11-30 · A primary constructor's parameter a method reads in a local's initializer is held**: eqc reads
  which parameters a class's instances hold from the members that read them outside an initializer, and it skipped
  every initializer under a member, a method's locals included. A parameter read only there was taken for the
  constructor's, the twin never stored it, and #1556's masonry sample laid out every column at a width of `NaN` in the
  browser. Only a property's own initializer is skipped now. Three conformance cases diverge from .NET on main and
  answer as .NET does with the fix ([#2033](https://github.com/eQuantic/equantic-ui/issues/2033)).
- **2026-12-01 · A test that waits decides on an event, never on the clock**: three tests that failed under load
  now decide on something the code under test does. The transpiled engine's keyed-list guard counts the comparisons
  a replacement makes, where it timed it against the build (#1505's guard). The case that cancels a frame between
  its timer turn and its drawing cancels at the moment the test environment announces, where it relied on two 0 ms
  timers falling in the same turn (#1800's guard). The dispatcher's wake test reads its own work and what its host
  owes, where it asked whether the process's queue was empty, which an earlier test's late work can refill at any
  moment: it held the 0.2.0-preview.74 tag's publish back once
  ([#2050](https://github.com/eQuantic/equantic-ui/issues/2050),
  [#2016](https://github.com/eQuantic/equantic-ui/issues/2016), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-12-05 · A list row, an accordion section and a revealed action take the developer's own content**: a Task under
  #1551 ([#1615](https://github.com/eQuantic/equantic-ui/issues/1615)). `ListItem`'s title and subtitle, `AccordionItem`'s
  title and `SwipeableRow`'s revealed action are nodes, each drawn in the look its component states on the box around
  it, so a string or a bare `Text` draws as it did. The action's `actionLabel` is `actionTitle`, since a label is the
  accessible name in this vocabulary. The row, the header and the action state no `Label`, so both targets name each
  by the words of its content, and a pressable row is read by its title and its subtitle together, as Flutter's
  `ListTile` merges them.
- **2026-11-29 · Dialogs, menus and notices take a style of their own**: `Avatar`, `Badge`, `EmptyState`, `Banner`,
  `Toast`, `CookieConsent`, `Dialog`, `BottomSheet`, `Drawer`, `Menu`, `ContextMenu`, `Popover` and `Tooltip` take
  their family's slot record as `style:`, laid over the theme's slot member by member, on the web, in the browser's
  twin and on Photon, and a `Menu` or a `ContextMenu` draws its items with an `itemBuilder` while each item's label
  stays its accessible name. `UI.Menu`, `UI.Popover` and `UI.BottomSheet` are new. Thirteen `style` entries leave
  the catalog's guard
  ([#1612](https://github.com/eQuantic/equantic-ui/issues/1612), the style and builders of
  [#1550](https://github.com/eQuantic/equantic-ui/issues/1550)). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
- **2026-12-05 · 0.2.0-preview.76 released** from `76a0a653f`. It ships a field's title, helper and error as content (#1609),
  a picker named by its drawn title (#2061), buttons, chips, checkboxes and radio groups that take the developer's
  own content (#1607), a mask engine that answers what .NET's MaskedTextProvider answers and a text entry's
  formatter (#1966), lists and tables with a style of their own (#1614) and with the developer's own content
  (#1615), a framed page and the page that frames it speaking to each other, with a frame now pressed inside a row
  or a column (#2078), and two fixes (#2088, #2090). The release folded the per-change API files, ten ledger entries
  and seven runtime deltas, for a base of 421,473 bytes, and its contract breaks are on the Upgrading page. Its first
  turn in the merge queue ended in a conflict with #2089, which merged meanwhile, so the release merged main and
  folded #2089 too. The tag's run was green on its first attempt and published 55 packages at 16:22Z. An app
  restores at 0.2.0-preview.76 from nuget.org, measured on a fresh app and an empty package cache
  ([#2080](https://github.com/eQuantic/equantic-ui/issues/2080),
  *[v0.2.0-preview.76](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.76)*).
- **2026-12-05 · A mask held in a page's state comes back as it was built**: the dashboard's kept mask read "Changed
  on the way" in Chromium, on main too. A get-only member crosses as data when the widest constructor is handed it,
  and `OpacityGradient.Stops` was matched to its own `private protected` constructor, which the reference assembly an
  app's build hands eqc does not keep, so a mask's stops crossed as the doubles of the wire's text. A member is now
  matched to the widest public constructor of the type being built, as System.Text.Json matches it, and a test holds
  every vocabulary type described alike from its reference assembly and its implementation
  ([#2073](https://github.com/eQuantic/equantic-ui/issues/2073)). Proposed and archived through OpenSpec
  (`openspec/specs/hydration-contract`).
- **2026-12-05 · A page that frames another hydrates in a test, and the server draws a sized frame as the browser
  does**: `HydrationAssert` failed every page that drew a `WebFrame`, because happy-dom wrote its refusal to load the
  frame's page into the page's own console. The harness now lets it load, and since a child frame may not navigate,
  the frame gets a window at its address with an empty document and nothing is fetched. The same page then showed
  that the server wrote a frame's size as a fixed or filling one only, without the `flex-shrink: 0` and the
  `calc(100vh - …)` the browser writes: the server now writes them too
  ([#2097](https://github.com/eQuantic/equantic-ui/issues/2097), under
  [#898](https://github.com/eQuantic/equantic-ui/issues/898)).
- **2026-12-05 · An off-screen layer takes no target**: on Photon a group layer nothing of which reaches the surface,
  a group opacity, a backdrop's or an opacity mask below the fold, takes no target and composites nothing, on the GPU
  renderer and on the Reference alike. A display list answers whether a layer reaches a surface
  (`DisplayList.LayerMeetsSurface`), conservatively, from each command's shape under its transform, its stroke, its
  shadow's blur and its clip. A layer across the edge composites as before, and no pixel changes: a golden scene of
  layers across and past the edge, drawn with none skipped, is reproduced exactly on all three backends
  ([#2038](https://github.com/eQuantic/equantic-ui/issues/2038), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
- **2026-12-05 · The catalog guard sees a member that takes only a glyph where content belongs**: a Task under #1545
  ([#2001](https://github.com/eQuantic/equantic-ui/issues/2001)). `CatalogCustomizationTests` named text and missing
  styles, and a member typed as a glyph, where Flutter takes whatever the developer builds, passed it unseen:
  `AppBar.Actions` and `NavItem.Icon` were two. It now measures a `glyph` kind beside `text`, an `Icons`, an
  `IconGlyph`, an `Icon` node or an `IconButton` in any shape a member can take, by the same walk text is measured
  by. It found fourteen on main, each listed with its reason: seven name a new Task,
  [#2091](https://github.com/eQuantic/equantic-ui/issues/2091), four the family slices that already promise them
  (#1611, #1613), and three are kept, the defaults an item's or a row's builder replaces and the glyph a tree draws
  beside a new item's name field.
- **2026-12-05 · 0.2.0-preview.77 released** from `028f174cd`. It ships dialogs, menus and notices with a style of their
  own and a menu's item builder (#1612), a page that frames another hydrated in a test with the server sizing a frame
  as the browser does (#2097), a mask held in a page's state that comes back as it was built (#2073), and the catalog
  guard that sees a member taking only a glyph where content belongs (#2001). The release folded two per-change API
  files, the one #2090 left after the last release included, six ledger entries and one runtime delta, for a base of
  421,762 bytes, and its contract breaks are on the Upgrading page. Its first turn in the merge queue ended when a
  macOS runner could not load `actions/checkout`, and its second when the run of the group the first turn discarded
  was cancelled: both runs share the group's branch name, so the cancel took the release out of the queue too. The
  third turn merged it. The tag's run was green on its first attempt and published 55 packages at 22:07Z. An app
  restores at 0.2.0-preview.77 from nuget.org, measured on a fresh app and an empty package cache
  ([#2101](https://github.com/eQuantic/equantic-ui/issues/2101),
  *[v0.2.0-preview.77](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.77)*).
- **2026-12-05 · A number or decimal field can say it takes a sign, so every phone's keyboard offers the minus**: a
  Task under #190 ([#2077](https://github.com/eQuantic/equantic-ui/issues/2077)). `TextEntryKind` had `Number` and
  `Decimal`, and every target opened a keyboard with no minus for both, so an iPhone could not type a negative value
  in a `NumberInput` or a `MoneyInput` whose `min` allowed one: francinebolos-web's loan reviews take a Euribor that
  stayed below zero from 2015 to 2022. Two kinds join the enum, `SignedNumber` and `SignedDecimal`, Flutter's
  `numberWithOptions(signed: true)`, and both inputs take them by themselves when their `min` is below zero. iOS opens
  `NumbersAndPunctuation`, as Flutter's embedder does, Android adds `NumberFlagSigned`, and the web asks for the text
  keyboard, `inputmode="text"`, since no `inputmode` opens an iPhone pad with a minus. An unsigned field keeps its pad.
- **2026-12-05 · An upload's refusal says why in the page's language**: a Bug under #206
  ([#2026](https://github.com/eQuantic/equantic-ui/issues/2026)). A European Portuguese back office read each
  refused photograph's row say "Only .jpg, .jpeg, .png, .webp files are accepted here.", beside an area the SDK
  already spoke Portuguese in, and the size in bytes where the area's hint said megabytes: `UploadPolicy.RefusalOf`
  wrote both refusals as English sentences. It answers the rule now, an `UploadRefusal` (`Format` or `Size`),
  `Upload.Refusal` names it on a failed upload, and the words are `SdkStrings.UploadRefused` in English, European
  and Brazilian Portuguese and Spanish, with the formats and the size named as the hint names them. The row says
  them, and the server answers a refused file with the same words under the request's culture, which the page names
  in the creation's address as a Server Action's call does: the Server references `Components` for them, an edge
  `docs/ARCHITECTURE-AUDIT.md` records. The protocol's engine no longer holds the largest policy's size, which
  refused a file past it in its own English before the policy was asked. A refused upload's `Error` is null, since
  it has no words of its own.
- **2026-12-05 · A page is hydrated in a test as a browser holding cookies sees it**: a Task under #898
  ([#2102](https://github.com/eQuantic/equantic-ui/issues/2102)). `HydrationAssert` asked for the page with no cookie
  and kept none across a redirect, so a page drawn for a cookie could only be hydrated in its anonymous form: a real
  site's pages, marked for an editor behind a preview link that turns a ticket into two cookies, passed their rows
  vacuously. `HydrationOptions.Cookies` now names the cookies the browser holds; the harness follows each redirect
  itself with a jar that keeps what each answer sets, Path and Max-Age honoured, and gives the window's own jar every
  cookie before the page's scripts run, `HttpOnly` kept, so the page's server actions carry them; a Secure cookie
  reaches them on the loopback, as a browser sends it there, one named `__Host-` or `__Secure-` too. Proved both ways: with the harness as it was, and with
  cookies sent on the page's request alone, the page drawn for a cookie and the one a redirect leads to fail, the
  second saying its server action heard nothing.
- **2026-12-06 · 0.2.0-preview.78 released** from `2d753b1b7`. It ships a page hydrated in a test as a browser holding
  cookies sees it, the ones a redirect sets included (#2102), an upload's refusal said in the page's language, on the
  page and from the server (#2026), and a number or decimal field that takes a sign, so every phone's keyboard offers
  the minus (#2077). The release folded three per-change API files, four ledger entries and two runtime deltas, for a
  base of 421,881 bytes, and its one contract break, `UploadPolicy.RefusalOf` answering the rule a file breaks, is on
  the Upgrading page, which the release wrote since none of the three had. It merged on its first turn in the queue.
  The tag's run was green on its first attempt and published 55 packages at 03:05Z. An app restores at
  0.2.0-preview.78 from nuget.org, measured on a fresh app and an empty package cache
  ([#2109](https://github.com/eQuantic/equantic-ui/issues/2109),
  *[v0.2.0-preview.78](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.78)*).
- **2026-12-06 · A block dragged freely over a grid lands where it is dropped, by pointer, touch and keyboard, on the
  web and on Photon**: a User Story under #1534 ([#2117](https://github.com/eQuantic/equantic-ui/issues/2117)), in three
  slices ([#2118](https://github.com/eQuantic/equantic-ui/issues/2118),
  [#2119](https://github.com/eQuantic/equantic-ui/issues/2119), [#2120](https://github.com/eQuantic/equantic-ui/issues/2120)).
  A scheduler's week could not move an event to another time and another day in C#: `Draggable` follows one axis,
  `Sortable` places by index and `DropTarget` takes files. `DropZone` and `DragItem` now say it: a zone reports a
  `ZoneDrop`, the item, the zone it left, the zone it lands in and the place of the block's top-start corner in the
  zone's coordinates, snapped to the zone's `Step` and kept inside it, with the pointer beside it; its guard is asked
  first and its hover is reported once a step. A mouse picks a block up past 5 px and a finger after a hold, so a tap
  still opens it; the keyboard carries it by the steps and across to the next zone of its group, each step said in the
  app's words (`Describes`). Photon carries it the same way, by one arithmetic both targets run (`ZonePlacement`), and
  the console's `/week` and the Photon studio's Week section move their events. On the web a carried item, a sortable
  list's too, now stays dimmed while the app builds again at each place it is told of: the build had been writing the
  dimming away at the first report since #1535. And a keyboard carry dropped by Enter or put back leaves the next Space
  to its button, a sortable list's carry too: it had been holding off the next Space's release anywhere on the page since
  #1536. Proposed and archived through OpenSpec (`openspec/specs/drop-zones`).
- **2026-12-06 · A field that takes a negative value always opens the minus, and a value field is never autocorrected
  on the web**: a Bug under #190 ([#2115](https://github.com/eQuantic/equantic-ui/issues/2115)), found in the review of
  #2077. `NumberInput` and `MoneyInput` took a sign only below a negative `min`, yet with no `min` they hand on a
  negative value, and one bounded only by a negative `max` takes nothing else, so on an iPhone both opened a pad that
  could not type what they accept. They now keep the pad only when their `min` is zero or more. **The keyboard of a
  field with no `min` changes**: a phone opens one with the minus, the web the text keyboard; a field that is never
  negative says `min: 0`. And the web now writes `autocorrect="off"` beside `spellcheck` and `autocapitalize` for every
  kind but `Text`, so Safari stops autocorrecting a value and offering words over its keyboard, as Photon already did.
- **2026-12-07 · A box anchored at both edges of a stack spans them on Photon, as it does on the web**: a positioned
  child that does not fill, anchored at the start and the end, takes the room between them as the web's block takes
  its anchor's width, so the studio's week draws its hour lines and a full outline where an event would land. The
  stretch is a block's: a pressable or a link stops it, the height is not stretched, and a shifted child keeps its
  own width, as the web's `fit-content` wrapper keeps it
  ([#2125](https://github.com/eQuantic/equantic-ui/issues/2125), under
  [#2069](https://github.com/eQuantic/equantic-ui/issues/2069)). Proposed and archived through OpenSpec
  (`openspec/specs/layout`).
- **2026-11-15 · Every accessor and indexer reaches its twin, and an accessor is never a server action**: a
  default interface event was dropped in silence where a default property and method crossed
  ([#1511](https://github.com/eQuantic/equantic-ui/issues/1511)), the server registered an accessor
  marked `[ServerAction]` and the twin wrote or dropped it in silence, a `[ServerOnly]` accessor of a
  property or an indexer crossed with its server code, and a subscription through an interface that
  fulfils a server-only accessor reached the browser
  ([#1512](https://github.com/eQuantic/equantic-ui/issues/1512)), and an indexer or a computed property
  of an abstract base or a primitive component, and its ordered statics, were never written
  ([#1513](https://github.com/eQuantic/equantic-ui/issues/1513)). One dispatch, `DefaultMemberWriter`,
  now writes the defaults of a class and of a record, the component's members are written on every path,
  the server skips every accessor (`IsSpecialName`), and EQ2019 refuses a `[ServerAction]` on any
  accessor and a `[ServerOnly]` on a property's or an indexer's. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-interfaces`, `openspec/specs/client-boundary`).
- **2026-12-01 · A sliver protocol runs a scroll view, and a list is its first sliver**: `CustomScrollView` lays its
  slivers out in order from its scroll view's offset and viewport, each handed a `SliverConstraints` and answering a
  `SliverGeometry`, and each builds only what it shows with the cache extent around it, so a list after a list in one
  scroll view builds its own window. `SliverList` takes its items' extent fixed or from an extent builder, and finds
  its window by arithmetic. An app writes its own sliver by deriving from `Sliver`. `ListView` is a scroll view of one
  list. The protocol runs in the build pass, where the catalog's windowed lists already ran, and the `RenderSliver`
  row of the parity table reads SAME with that difference
  ([#2065](https://github.com/eQuantic/equantic-ui/issues/2065), the first slice of
  [#1557](https://github.com/eQuantic/equantic-ui/issues/1557)).
- **2026-12-05 · Dialogs, notices, the empty state, the tooltip, the avatar and the consent card take the developer's own content**: a
  Task under #1550 ([#1613](https://github.com/eQuantic/equantic-ui/issues/1613)), the content half of the family
  whose style half is #1612. A dialog's title, content and actions, a banner's title and content, a toast's content
  and action, an empty state's icon, title and body, a tooltip's message, an avatar's child and the consent card's five
  texts were `string`s, and the empty state's icon an `Icon` whose glyph alone travelled. They are nodes, drawn in the
  look each component always gave its text, and a node that names its own look keeps it. The names follow #1580's
  decision 1: `Dialog.Body`, `Banner.Body`, `EmptyState.Body` and `Toast.Message` are `Content`, `DialogAction.Label` is `Child`,
  `Toast.ActionLabel` is `Action`, `Tooltip.Text` is `Message`, `Avatar.Initials` is `Child`, and the consent card's
  texts move from `init` members into the constructor. A dialog's title names it through a `LabelPart` that names
  only the dialog (`LabelPart.NamesContainer`, Flutter's `Semantics(namesRoute: true)`), so a title that is a
  component still names it and a field in the content never takes it. A tooltip's description follows the words of
  its lowered panel, so two tooltips whose messages are components describe their own anchors. An avatar draws its
  child whole, and one whose child is not a string takes the palette's first tint unless it is given a `name`. The
  family's seventeen content entries left the catalog guard's baseline. Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`); the wiki's Components and Analytics pages in five languages and the
  Upgrading page in two carry it.
- **2026-12-07 · 0.2.0-preview.79 released** from `7e7bf0ed8`. It ships a block dragged freely over a grid that lands
  where it is dropped, by pointer, touch and keyboard, on the web and on Photon, `DropZone` and `DragItem` (#2117), a
  field that takes a negative value always opening the minus, with a value field never autocorrected on the web
  (#2115), and a box anchored at both edges of a stack spanning them on Photon as on the web (#2125). The release folded
  two per-change API files, four ledger entries and two runtime deltas, for a base of 424,700 bytes, and its breaks,
  `DropZone` and `DragItem` in scope in every file and a number field with no `min` opening the minus, are on the
  Upgrading page, which the release wrote since none of the three had. Its merge queue runs could not finish: two
  failed to start on an error of GitHub's, and two lost a macOS job no runner took, so the owner merged it. The tag's
  run lost its macOS tests and samples the same way, passed when they ran again, and published 55 packages at 22:00Z.
  An app restores at 0.2.0-preview.79 from nuget.org, measured on a fresh app and an empty package cache
  ([#2128](https://github.com/eQuantic/equantic-ui/issues/2128),
  *[v0.2.0-preview.79](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.79)*).
- **2026-12-07 · A shortcut's focus scope is a factory argument, and every factory knob is held**: `Shortcut`'s
  `focusScoped` and `enabled` are constructor arguments its factory mirrors, where a screen set them in an
  initializer, against the rule that trees are written with factories. The factory contract's test now fails on an
  init-only knob a factory's type takes that its factory does not reach, the gap that let this one through; the 161
  knobs it measured when it arrived are a baseline that may only shrink, drained by
  [#2122](https://github.com/eQuantic/equantic-ui/issues/2122)
  ([#2074](https://github.com/eQuantic/equantic-ui/issues/2074), under
  [#2069](https://github.com/eQuantic/equantic-ui/issues/2069)).
- **2026-12-07 · A part takes a name of its own, as Flutter's Semantics(label:)**: a Task under #1545
  ([#1935](https://github.com/eQuantic/equantic-ui/issues/1935)). A composite with no words of its own, a glyph and a
  decoration a builder draws for a breadcrumb's current crumb, could be merged or excluded and never named. `Semantics`
  names it: one stop, a picture named by its `Label`, with nothing it draws heard besides, on a `role="img"` host on the
  web, since an `aria-label` on a generic element is read by no one, and as an image stop on Photon. An empty label
  names nothing. Proving it inside a merge found that the web's merge reading walked into every element holding
  something hidden, so a part named by its author over a decorative glyph lost its name there; an element named by its
  author is now one part whatever it hides, in the realizer and the browser's twin. A control named by its content that
  holds a labelled graphic is read differently by the browser than by Photon and the harness, an older gap filed as
  [#2096](https://github.com/eQuantic/equantic-ui/issues/2096).
- **2026-12-07 · Narrator reads a Photon window on Windows, through UI Automation over the one semantics tree**: a
  User Story under #307 ([#310](https://github.com/eQuantic/equantic-ui/issues/310)). The Windows shell landed with
  the semantics tree built and nothing on Windows reading it. The window now answers `WM_GETOBJECT` with a fragment
  root whose children are the tree's nodes, one element per node kept by its id, with a control type pinned beside
  AppKit's, UIKit's and Android's words in `NativeRole` (`UiaControlType`, the words Chromium's Windows provider
  gives the same roles) and the patterns its state gives it: a check is Toggle and never Invoke beside it, a radio and
  a pick are SelectionItem, a tab carries no Invoke, a field is Value, a slider RangeValue, a disclosure
  ExpandCollapse and a table's cell a GridItem, so a reader is never handed two ways to press one thing. Focus moves,
  each pattern's new state and the live regions (`UiaRaiseNotificationEvent`, assertive as the most important) are
  raised after the frame that changed them, and only once a reader has asked and still listens; a position that comes
  to hold another kind of node is another element, as on the Mac. The providers are .NET's own `ComWrappers` over
  vtables laid in the Win32 metadata's order, answering on the window's thread so a reader never races a frame. That
  thread had never been a single-threaded apartment: .NET puts a `Main` that declares none in the multithreaded one,
  so the shell's own request for one was refused, and UI Automation would have stayed off in every real app. The
  `Main` the native SDK writes now says `[STAThread]`, as WinForms' and WPF's do, and a window whose thread is still
  not one says UI Automation is off rather than answer from another thread. `PhotonHost.LandOn` focuses a stop
  without pressing it, which `SetFocus` needs. The pattern and property rules are tested on every OS, each against
  its most plausible wrong rule; `UiaClientTests` asks UI Automation itself, on Windows, what it reads in a real
  window. Narrator heard by a person on the wallet sample's desktop head is still owed. Proposed and archived through
  OpenSpec (`openspec/specs/native-accessibility`).
- **2026-12-07 · Photon blends translucency in sRGB-encoded values, as the web does**: every target Photon drew into
  was `*_sRGB`, so the hardware blended in linear light and a translucent paint came out lighter than on the web: white
  at half alpha over black read 188 on the Reference backend, Metal and Vulkan, where Chromium 156 reads 128. Every
  target, layer and window is 8-bit UNORM now and the shaders write encoded, premultiplied colours, so the hardware
  blends as the browsers and Flutter do. An image keeps its sRGB view and its look, filtered in linear light and encoded
  before it blends. Text keeps its weight: a glyph's coverage takes Skia's mask gamma with the contrast at zero, so
  its edges blend where the linear blend put them, within 2/255 on Material's surfaces, while an icon blends as an SVG.
  #1938's dark slabs join the cross-target golden. `PremultipliedColor` replaces `LinearColor` on the experimental
  native surface ([#1953](https://github.com/eQuantic/equantic-ui/issues/1953)). Proposed and archived through
  OpenSpec (`openspec/specs/blend-space`).
- **2026-12-08 · A Photon stop is described as the web describes it, and a sortable item's and a block's say their
  keys**: #1916 gave Photon's semantics tree a `Description`, the `aria-describedby` of the tree, but no shell handed it
  to its platform, so VoiceOver and TalkBack said nothing of a field's helper or error, and the keys of a sortable item
  or of a zone's block, which the web appends to the focused control's description, were nowhere. The macOS bridge now
  sets it as the element's `accessibilityHelp`, where WebKit puts `aria-describedby`, iOS as its `accessibilityHint`,
  and Android as a text field's hint after its label and any other node's tooltip from API 28
  ([#1920](https://github.com/eQuantic/equantic-ui/issues/1920)). The semantics walk describes every keyboard stop
  inside an enabled `SortableItem` with its list's instructions, and inside an enabled `DragItem` of an enabled
  `DropZone` with its zone's, after what describes it already; a field keeps its own keys and is not described
  ([#1596](https://github.com/eQuantic/equantic-ui/issues/1596)). A first draft added a `SemanticNode.Hint` for the
  keys, and gave it up once `Description` landed: the web says the keys through the same channel. Proposed and
  archived through OpenSpec (`openspec/specs/screen-reader-parity`, `sortable-lists`, `drop-zones`).
- **2026-12-09 · A build a test starts keeps every project's outputs out of the checkout**: a Bug under #2069
  ([#2011](https://github.com/eQuantic/equantic-ui/issues/2011)). The merge queue's macOS job once read the reference
  assembly of `src/eQuantic.UI.Primitives` while another build was still writing it (`CS0009`). The binary logs of 20
  local rounds under load showed why: `ReleaseContractTests` built a probe against `src/eQuantic.UI.Native.Engine`,
  which compiled the engine and the vocabulary into the checkout's own `obj` and `bin`, in the same second as another
  test's build, and nothing kept two of them from writing the same files. Every `dotnet` a test starts now runs with a
  recorder MSBuild imports into each project it builds, reading from the project's own evaluation where it keeps its
  outputs, and `ChildProcess.Dotnet` fails when one of them lies inside the checkout, naming the project and the path.
  It failed eleven cases on the tree before the fix. Those cases now hand the build `-p:ArtifactsPath=` with a folder of
  their own. The same job's failure on a test's own temporary projects is not explained by this and is kept as
  [#2094](https://github.com/eQuantic/equantic-ui/issues/2094). Proposed and archived through OpenSpec, with no
  requirement of the product moving.
- **2026-12-09 · A Photon window on Windows takes the files a person drops on it and chooses**: the Windows half of a
  Task under #1212 ([#1216](https://github.com/eQuantic/equantic-ui/issues/1216)). On Photon a page that took files in
  a browser took none: `IFilePicker` resolved to `null`, and a `DropTarget` drew its child behind a door `EmitVisitor`
  left open. The door is closed for every shell: each `DropTarget` is registered where it was drawn (`DropRegion`), and
  `PhotonHost` answers `DragFilesOver`, `DragFilesLeft` and `DropFiles` by the rules the browser's half keeps (every
  target under the files is over them, the innermost takes the drop, a disabled one refuses it and nothing around it
  takes it). On Windows the window registers an OLE `IDropTarget` (through `ComWrappers`, as the UI Automation bridge
  does) that hands the host the CF_HDROP paths of a drag from the file manager, and `IFilePicker` is answered by
  `DialogFilePicker` over the native open dialog, each file a `PathPickedFile` that reads its content when asked,
  typed as Windows types its extension and never exposing its path. Proved through the real `IDropTarget` with a shell
  data object, and by the desktop sample on Windows 11, where OLE took the window's target. macOS stays open on #1216.
- **2026-12-09 · On Windows a link that arrives while the app runs is no longer its launch link**: the Windows half of a
  Bug under #196 ([#874](https://github.com/eQuantic/equantic-ui/issues/874)). `WindowsPhotonRunner` only OFFERED the
  launch URL to the deep-link relay, and a relay that is only offered URLs takes the first it sees for the launch, so an
  app started from its icon answered `IDeepLinks.Launch` with a link that a second instance forwarded through
  `WM_COPYDATA` an hour later. The runner now tells the relay what the start came with, the URL among its arguments or
  nothing (`DeepLinkRelay.StartedWith`, as the phones do since #777), through `WindowsDeepLinks.Start`, which also keeps
  the forward to a running instance first. An app started by a link still answers it, and a later link is still heard.
  The Mac half stays open on #874: its shell calls `finishLaunching` by hand and runs its own loop, and which side of
  that line the launch AppleEvent lands on is to be measured on a Mac before the shell says `StartedWith`.
- **2026-12-09 · A pinned header is above the rows under it on Photon**: a pinned header painted under the rows
  scrolled below it and lost its presses to them, because Photon painted a surface's children in child order and a
  header is the first. A node's children are now emitted in paint order, its pinned ones after the rest and its
  floating ones after those, as the web's sticky header sits at z-index 100 and floating chrome at 110; measured in a
  browser with the same tree, the header is on top. Its focus stops, shortcuts and live regions keep their place in
  the document, so Tab, a chord's precedence and the order a reader hears two changes in do not move
  ([#2160](https://github.com/eQuantic/equantic-ui/issues/2160), under
  [#2069](https://github.com/eQuantic/equantic-ui/issues/2069)).
- **2026-12-09 · A declaration's class is never named as an adaptive gate's**: `height:38px` hashed to `vc191n`,
  and the browser read `eq-vc191n` as a compact gate's name, so a `Pressable`'s content was lifted in the browser
  and not on the server, and the page failed to hydrate as served. Both atomizers now write a hash that starts
  `vc`, `vm` or `vx` after an underscore (`eq-_vc191n`), and the runtime reads a class as a gate only when it is a
  gate's name as the producers spell one ([#2133](https://github.com/eQuantic/equantic-ui/issues/2133)).
  Proposed and archived through OpenSpec (`openspec/specs/adaptive-layout`).
- **2026-12-09 · CI installs the mobile workloads from one pinned set**: a Bug under #2069
  ([#2151](https://github.com/eQuantic/equantic-ui/issues/2151)). The macOS jobs installed the iOS and Android workloads
  with no version, so the newest set of the SDK's band arrived under an unchanged tree: 10.0.405.1 replaced 10.0.404
  (`microsoft.net.sdk.ios` 27.2.10029 for 27.2.10000) and every macOS samples build failed the iOS simulator head's code
  signing, which stopped the merge queue. The three installs now take `--version` from `EQ_WORKLOAD_SET`, written once at
  the top of `ci.yml`. global.json's `workloadVersion` was measured and left out: it fails every build on a machine
  without exactly that set installed (MSB4242). The newer set's failure is kept as
  [#2152](https://github.com/eQuantic/equantic-ui/issues/2152). Proposed and archived through OpenSpec, with no
  requirement of the product moving.
- **2026-12-09 · DirectWrite ends a cut line in a trailing ellipsis, inside the width it measures**: a Feature under
  #159 ([#170](https://github.com/eQuantic/equantic-ui/issues/170)). The last of four targets: a `Text` cut to its
  `MaxLines` on a Photon window on Windows ended where the wrap stopped, with no mark, while CoreText, Android and the
  web drew one, and `TruncationContractTests` carried DirectWrite as withholding. The last line a cut block shows is
  now laid out again from where it starts to the end of its paragraph, on one line, and DirectWrite's own trimming
  (`SetTrimming`, character granularity, with the ellipsis sign `CreateEllipsisTrimmingSign` makes in the line's
  face) cuts it at a character and puts the mark inside the box; `Measure` and `Rasterize` take that line from one
  helper, so the width measured and the glyphs drawn are one line. The first thing DirectWrite offered, trimming the
  wrapped block by its height, was measured and refused: it sets the mark after the last whole word (133.09 in a 160
  box, where the rebuilt line runs to 148.24), which the contract's assertions could not tell from a truncation, so a
  DirectWrite case now asks that the text before the mark runs past the wrap. A line that ends its paragraph is not
  cut and draws no mark, as the stand-in measurer stops at a hard break, and the paragraph after it is no longer
  drawn into it. The withholding case and the roster's flag are gone, and the raster case reads the ink on every
  rasterizer. Pixel goldens of truncated text on Windows move once. Proposed and archived through OpenSpec
  (`openspec/specs/text-measurement`).
- **2026-12-09 · Windows sets a shipped variable face at the weight on its axis**: the Windows half of a Feature
  ([#1061](https://github.com/eQuantic/equantic-ui/issues/1061)). A variable file a theme ships was drawn by DirectWrite
  at its default instance for every weight, where the web and, since #1101, the Apple shell set each weight on its
  `wght` axis. `DirectWriteTextService` now sets the axis of a variable file's text format
  (`IDWriteTextFormat3::SetFontAxisValues`) at the weight asked, clamped to the file's range, and the Windows tests
  read the Mac's table of widths along the axis. Measured on Windows 11: without the axis five of six weights drew
  at the default; asked for the file's own instance or for the weight, the widths and the coverage are the same once
  the axis is set, so nothing more is asked of DirectWrite. Android's half stays open on #1061.
- **2026-12-09 · Navigation takes the developer's own content**: an `AppBar` took a string as its title and at most
  three `IconButton`s as its actions, and a `NavItem` took one of the twenty-five curated `Icons`, so no icon pack's
  glyph, avatar or logo could sit in a bar or a destination. `AppBar`'s title, leading and actions are now nodes, with
  no cap on the actions, and `NavItem`'s `Icon` and `SelectedIcon` are nodes; the bar and the rail hand the content the
  ink and the icon size they used to stamp on their own glyphs. The title stays the screen's level-1 heading through its
  box: the bar wraps it in `MergeSemantics(title, headingLevel: 1)`, a parameter `MergeSemantics` gains, which the web
  writes as an `h1` for a title that is phrasing content and as a `div` with `role="heading"` for one that holds a
  box, and Photon writes as a heading stop. `NavigationRail` takes `leading` in its constructor. No conversion to a node
  is kept beside the old shapes, so `Icons.Mail` becomes `Icon(Icons.Mail)` at every `NavItem`
  ([#1611](https://github.com/eQuantic/equantic-ui/issues/1611), of #1549), and the catalog guard's navigation baseline
  loses the `glyph` entries #2001 listed for it. The route-naming half of Flutter's `namesRoute` is #2003. Proposed and
  archived through OpenSpec (`openspec/specs/catalog-customization`, `openspec/specs/screen-reader-parity`).
- **2026-12-09 · The build lock ends with its command**: a Bug under #160
  ([#1570](https://github.com/eQuantic/equantic-ui/issues/1570)). `scripts/one-build-at-a-time.py` handed the locked file
  to the command it ran, so the compiler server and the reusable MSBuild nodes a build leaves running inherited it and
  kept the lock after the build had ended, under parent 1, until someone killed them: six to eight builds of the
  sessions stalled behind one on 2026-12-02, 2026-12-05 and 2026-12-07. The wrapper now runs a holder that keeps the
  locked file for exactly the command's run and starts the command with every other descriptor closed. Measured with a
  real `dotnet build` and neither `MSBUILDDISABLENODEREUSE` nor `UseSharedCompilation=false`: on main's wrapper `lsof`
  named a node with parent 1 holding the lock once the build had ended, and on the fixed one nothing did, the node still
  running. The self-test's new case, a command that leaves a detached process behind, fails on main's wrapper. Proposed
  and archived through OpenSpec (`openspec/specs/session-pipelines`).
- **2026-12-09 · A calendar names its days from one CLDR, the same on every host**: a Bug under #202
  ([#2032](https://github.com/eQuantic/equantic-ui/issues/2032)). #2019 headed a calendar's columns with .NET's
  `ShortestDayNames`, which is the host's table: CLDR's short width on macOS and Linux and its narrow width on Windows,
  so an app served from Windows, and a Photon app there, headed its days with single letters ("S M T W T F S", "D S T
  Q Q S S") where Linux read "Su Mo Tu" and "dom. seg. ter.". The SDK now carries CLDR 49.0.0's short day names
  (`CldrDayNames`, 307 locales, the gregorian format context .NET's ICU path reads), written by
  `scripts/generate-day-names.cs` from npm's `cldr-dates-full` and `cldr-core` pinned by version and sha512, and
  `CalendarNames.DayNamesShortFor(CultureInfo)`, the one new member, looks a culture up by its name and its parents;
  zh-TW, which CLDR files as zh-Hant-TW, is listed by its likely script. The server's format data sends the same names,
  so the browser follows, and the host-split test attribute and its Windows case are gone. Proved on Windows: with the
  host's names six header cases fail, and without the zh-TW entry its case fails. Proposed and archived through
  OpenSpec (`openspec/specs/month-grid`).
- **2026-12-10 · A test reads git's output as the UTF-8 git writes, on Windows too**: a Bug under #2069
  ([#2172](https://github.com/eQuantic/equantic-ui/issues/2172)). On a Windows host five cases of `CodeDiffSourceTests`
  and `CodePatchTests` failed: `ChildProcess.Run`, handed no encoding, read git's output in the console's code page
  (437), so a file's "—" arrived as "ΓÇö", and the cases that diff what git showed them read the patch mangled twice.
  CI's Windows job skips those cases, its checkout too shallow to hold the commits they read. `ChildProcess.Git` now runs
  git with both streams read as UTF-8, every one of the fourteen git calls in the suites goes through it, and
  `ChildProcessTests` fails on a test that runs git any other way. `scripts/roadmap_board.py` stopped on the same host
  for the same reason, reading `gh` in cp1252, and now reads `gh` and `git` as UTF-8. Proposed and archived through
  OpenSpec, with no requirement of the product moving.
- **2026-12-10 · The Slang toolchain resolves on Windows and Linux x86_64, not on a Mac alone**: a Task under #1649
  ([#2173](https://github.com/eQuantic/equantic-ui/issues/2173)). `scripts/slang-toolchain.sh` pinned the macOS arm64
  archive alone, so `./scripts/generate-shaders.sh` stopped on Windows ("unsupported OS") and on Linux x86_64 ("No
  pinned SHA-256"). It now pins both by SHA-256, each equal to the digest GitHub lists, reads Git for Windows' bash as
  `windows` and runs `slangc.exe` there. Windows' `slangc` writes the Metal text with CRLF, so the generator writes it
  as LF. Run on a Windows 11 host, the generator downloaded, verified and extracted the
  compiler and wrote `Sdf.metal` byte for byte, as Ubuntu 24.04 did; a wrong pin was refused. The Linux and Windows
  `slangc` write the same bytes, and number the vertex stage's `VertexIndex` and `BaseVertex` the other way from the Mac's, so two SPIR-V modules come out with two ids swapped and
  the same program: the committed files are kept, and `CLAUDE.md` says to commit them only with a shader change.
  Proposed and archived through OpenSpec, with no requirement of the product moving.
- **2026-12-10 · 0.2.0-preview.80 released** from `f10e964e5`. It ships the twenty-one pull requests merged since .79:
  dialogs, notices, the empty state, the avatar, the tooltip and navigation taking the developer's own content
  (#2104, #2157), a scroll view of slivers with `ListView` rebuilt on them (#2154), a part named by its author with
  `Semantics` (#2162), a shortcut's knobs as factory arguments (#2155), every accessor and indexer reaching its twin
  (#1572), and Narrator, dropped and picked files, a variable face's weight and a trailing ellipsis on Windows
  (#2126, #2170, #2169, #2165). The release folded fifteen per-change API files, twenty-two ledger entries and six
  runtime deltas, for a base of 426,283 bytes, and wrote the Upgrading lines three of the breaks lacked. Its tag run
  lost `test (macos-latest)` to GitHub's macOS pool three times and `build-packages` twice, each "not acquired by
  Runner", and its fourth attempt passed every macOS job and stopped at the Windows template gate on
  "unzip: command not found", after every web shape had built and published. The owner chose to finish it with
  `Publish a release` from that run's own packages: 55 pushed at 17:02Z, and the release page written. #2185 then
  took three of a tag's six macOS jobs off the Mac, made a job no runner took run again on its own, and has the
  gate read the runtime with 7-Zip where unzip is missing. An app restores at 0.2.0-preview.80 from nuget.org,
  measured on a fresh app and an empty package cache at 17:56Z
  ([#2178](https://github.com/eQuantic/equantic-ui/issues/2178),
  *[v0.2.0-preview.80](https://github.com/eQuantic/equantic-ui/releases/tag/v0.2.0-preview.80)*).
- **2026-12-10 · A spreadsheet cell holds the value it means**: slice 5 of the spreadsheet's plan, a sub-issue of
  the epic #981 ([#987](https://github.com/eQuantic/equantic-ui/issues/987)). Every cell was a string, so `1234567`
  stood on the left, `7,01` on a pt-BR page was a word, a long text was cut with an ellipsis and the fill handle
  only tiled. A cell now keeps its input and, beside it, the value it means (`SheetValue`: a number, text, a boolean,
  a date or an error), read once when the input is written, in the app's culture by .NET's own rules and Excel's
  grouping (`1,000` is a thousand and `7,01` is text in en-US), with the culture's words for true and false and Excel's
  seven error codes. `SheetDocument` answers `GetValue`, takes `SetValue` and reads through `Reader`, and
  `ISheetCalculator` is the seam the formulas of #989 plug into; without one `=7*6` is text. A cell draws by its
  value's kind, a long text runs over the empty cells after it and a number too wide shows `###`; the fill handle
  continues a series, fills down to the data beside it on a double-click and clears what it leaves when dragged back;
  an entry offers its column's own text; the status bar counts a number or a date by its value. The engine and its
  twin read every input alike in en-US, pt-BR, de-DE and fr-FR. Filed on the way: `EdgeInsets.Horizontal` and
  `Vertical` cross to the browser as `undefined`
  ([#2202](https://github.com/eQuantic/equantic-ui/issues/2202)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet`).
- **2026-12-10 · A component hears when the app is shown, hidden, paused and resumed**: `IAppLifecycle` reports
  where the app stands, as Flutter's five `AppLifecycleState`s, and `AppLifecycleRelay` walks every state between
  two reports, from `Detached` straight into the state reported, where Flutter says `resumed` first. The web reads
  the page's visibility, focus, freeze and back-forward cache; Windows the window shown, minimized, activated and
  destroyed; Android the activity's callbacks; server rendering answers `Resumed`. Measured on a real window
  minimized and restored, on an Android 15 emulator (home, back to the app, back out) and in a browser, where the
  dashboard's clock stops while the page is out of view. The macOS and iOS shells do not report yet
  ([#1566](https://github.com/eQuantic/equantic-ui/issues/1566)). Proposed and archived through OpenSpec
  (`openspec/specs/app-lifecycle`).
- **2026-12-10 · A code surface says it is invalid, and a Go To that names nothing says so**: a sub-issue of the
  spreadsheet's epic #981 ([#1078](https://github.com/eQuantic/equantic-ui/issues/1078)). A `CodeSurface` carries
  `Invalid` and `Description` with a text entry's meaning: on the web its door takes `aria-invalid` and an
  `aria-describedby` to a hidden twin of the description, there from the first paint, on the server's first pass
  and in the runtime alike, and on Photon its code field carries both, which every shell already says (AppKit's
  `AXInvalid` and help, Android's content-invalid flag, UIKit's hint, UI Automation's validity and help text). When
  Enter in the name box names nothing, the box is invalid, described by the page's words for it
  (`SdkStrings.InvalidReference`, in English, Portuguese and Spanish), and shows them in a balloon under itself,
  over the grid: an anchored panel open always, whose polite live region exists before its words, so they are
  announced once on both targets. The text a code surface holds reached both targets with #1333; where the caret
  stands in it on Photon is [#2180](https://github.com/eQuantic/equantic-ui/issues/2180). Proposed and archived
  through OpenSpec (`openspec/specs/screen-reader-parity`, `spreadsheet`).
- **2026-12-10 · A picture that moves packs as its still, and main's README guard passes again**: a Bug under #2069
  ([#2200](https://github.com/eQuantic/equantic-ui/issues/2200)). #2193 put `hero.gif`, the same C# components on the
  web, native desktop, iPhone and Android, at the top of the README in place of `web-dashboard.png`, and main failed
  `ReadmeCapturesTests` on every system: the GIF had no record, and a picture moved. The README is every package's
  readme on nuget.org, which gives an animated image no control to stop it (WCAG 2.2.2), and GitHub gives one, so the
  owner kept the GIF on GitHub. A picture is now still, or a GIF whose record in `captures.json` names its still, the
  PNG of the same name, which `WritePackageReadme` writes in its place in every package's readme and
  `scripts/check-package-readme.cs` expects there. `hero.png` is a frame of each of the GIF's four parts, two by two.
  `web-dashboard.png`, no longer shown, left the folder, its record and the capture script. The guard fails with the
  still taken out of the record and with a still that moves. Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-12-10 · A release asks macOS only for what it builds, and a job no runner took runs again**: a Task under
  #160 ([#2184](https://github.com/eQuantic/equantic-ui/issues/2184)). `0.2.0-preview.80`'s tag run (48576014993)
  published nothing: GitHub's macOS arm64 pool never placed `test (macos-latest)` or `build-packages` on a runner,
  and main's push run of the same commit (48575871151) lost its three macOS jobs the same way. A job the pool cannot
  place is cancelled, not queued, so each of the six macOS jobs the tag asked for was one more it could lose. On a
  tag, `test (macos-latest)` and `samples` now run on Linux and read the proof of their commit's run on main, in
  the merge queue or by hand on a branch (`scripts/commit-proof.sh`), waiting while it runs and failing loudly when
  there is none or it ended without the job; `publish-nuget` runs on Linux, as `Publish a release` does. A tag now
  takes three macOS runners. A new workflow reruns the failed jobs of a push's run or a run by hand only when every
  failed one carries the not-acquired annotation, nothing published, the attempt is below 4 and a run on main is
  of main's head (`scripts/rerun-starved-jobs.sh`). Both scripts prove every path against a stub of `gh` on every
  pull request, 17 and 19 cases, and taking out any one of their 23 decisions fails them; read against the real
  runs, the reader names 48575871151's cancelled job and the helper refuses it because main moved on. The same tag
  run's Windows template gate then stopped on "unzip: command not found" after every web shape had built and
  published, since some `windows-latest` images no longer carry unzip in their bash; the gate reads the Server
  package's runtime with the image's 7-Zip where unzip is missing, and on `windows-latest` both read the same
  1,735,683 bytes. Proposed and archived through OpenSpec (`openspec/specs/release-publishing`,
  `openspec/specs/working-agreement`).
- **2026-12-10 · A glyph's weight is held on Vulkan to the precision its blend unit works at**:
  `AGlyphKeepsItsWeightTests` failed on Vulkan on an NVIDIA GeForce GTX 1070 (3 levels from the linear blend where
  the bound is 2). Read level by level, the GPU rounds the premultiplied source to 8 bits before it blends, as
  Vulkan allows for a fixed-point attachment: it matches that rounding at 224 of 256 levels and misses exactly
  where it predicts. Vulkan is held to the bound plus that one level; the Reference and Metal keep theirs
  ([#2189](https://github.com/eQuantic/equantic-ui/issues/2189)). Proposed and archived through OpenSpec.
- **2026-12-10 · The public API script declares and retires on Windows, and fails on what it cannot place**:
  under Git for Windows' bash, `scripts/public-api.sh update` compared the build's `C:\...` paths with its
  own `/c/...` root. It declared nothing and said it succeeded, and it deleted a retired shipped entry from
  `PublicAPI.Shipped.txt` instead of writing its `*REMOVED*` line, so the break was lost to the release notes.
  Both parsers now convert the path, a retirement is told by the file's name, and an entry no declaration file
  can take fails the run, measured against a planted member and a planted shipped entry
  ([#2186](https://github.com/eQuantic/equantic-ui/issues/2186)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-12-10 · The served runtime names its locals short and keeps every class's and function's name**: a Task
  under #2194 ([#2195](https://github.com/eQuantic/equantic-ui/issues/2195)). Every page downloads the served runtime
  before its own module, and the Server's `BundleRuntime` minified its syntax and whitespace but not its identifiers,
  so every local kept the long name it has in the TypeScript. Both bundles, `runtime.js` and `runtime.dev.js`, are now
  built with `--minify-identifiers --keep-names`: what nothing reads by name is renamed short, and every class and
  function keeps the `name` a component's identity, the hydration registry and a stack trace read. The served runtime
  went from 1,736,798 to 1,300,896 bytes, from 425,490 to 363,999 gzipped (60,888 less at the budget's level) and from
  336,820 to 292,751 with brotli, with no source changed. The Conformance suite, which runs every case on the served
  runtime, passes whole (8,766), and so do the Server's tests (752).
- **2026-12-10 · The browser's lowering is a strategy per node kind, and a kind only some pages show is registered by its node's class**: a Task under #2194 ([#2197](https://github.com/eQuantic/equantic-ui/issues/2197)). `shared/lowering.ts` was one module of 7,095 lines and 224 functions whose `lowerNodeKind` switched on the node's kind (64 arms) and again in `settleParts`, so a kind added to the vocabulary edited a switch and every page carried the lowering of every kind. It is `shared/lowering/` now, `walk.ts` (the walk, which finds a strategy through `registry.ts`), `styles.ts`, a module per family named after the C# partial file it mirrors, and `strategies.ts`, whose `STRATEGIES` is typed `satisfies { [K in NodeKind]: TableEntry<K> }`, so a kind with no entry is a `tsc` error naming it, as `assertNever` was. An entry is a `LoweringStrategy` (`lower`, and `settle` for the nine kinds the naming walk speaks of) or `deferredTo(owner)`: sixteen kinds (the code and sheet surfaces, the table viewport and its cell, a sortable and its item, a drop zone and its item, a canvas, a web frame, a camera preview, a listener, a raw gesture detector, a layout builder and the two custom layouts) have their classes moved from `vocabulary.ts` to modules of their own (`code-surface-node.ts` and its siblings), each importing its lowering, which registers itself, so the core lowering imports none of them. A deferred kind lowered before its owner loaded throws, naming the kind and the module that registers it, and draws nothing. `NodeKindTsGenerator` writes `NODE_KINDS` and derives `NodeKind` from it, and `lowering-strategies.spec.ts` walks it, loads each owner alone and reads the import graph: no core module reaches a deferred lowering, each of those has its owner for its only importer, and the folder has no cycle. The DOM did not move by a byte (`component-parity.spec.ts` kept its fixture, no pin moved); nothing leaves `runtime.js` yet, since the factory surface and the runtime's barrel still import every owner, which is #2196's. Proposed and archived through OpenSpec (`openspec/specs/web-lowering`). Two bugs the secondary review found in the moved code, already on main, are fixed in the same change, since neither moves the DOM: a closed anchored panel with motion no longer holds an Escape binding that took Escape from an open panel before it ([#2215](https://github.com/eQuantic/equantic-ui/issues/2215)), and only the latest render of a code or sheet surface writes its text and caret into the assistive door ([#2216](https://github.com/eQuantic/equantic-ui/issues/2216)); and three more in the same lowering, found by the review's second round, are fixed the same way: a finger's press on a code surface reaches the model once, not again by the compatibility `mousedown` that follows its release in the next render, and a release on a note, the completion list or a pressable inside the surface is no release of the code under it ([#2217](https://github.com/eQuantic/equantic-ui/issues/2217)); a gradient declared in a container that went away is declared again in the one adopted after it ([#2218](https://github.com/eQuantic/equantic-ui/issues/2218)); and an entry that selects on focus selects all when Tab returns after a press made while it held the focus ([#2219](https://github.com/eQuantic/equantic-ui/issues/2219)).
- **2026-12-10 · The working agreement says how a wiki page is written for the documentation site**: a Task under
  #160 ([#2181](https://github.com/eQuantic/equantic-ui/issues/2181)). The site at ui.equantic.tech reads the wiki's
  version marks, its Changelog and its sidebar, and the agreement named none of them, so the sessions that write the
  wiki at each release kept the shape they knew: Components' "A style of your own for lists, cards and tables" reached
  the wiki with no mark and failed the site's snippet guard on a site built from 0.2.0-preview.75, it and the sections
  for the inputs (.73) and the navigation (.74) opened with an italic summary where the mark belongs, Uploads' "Drawing
  your own" was rewritten in place for .78's `UploadRefusal` with no mark, and the releases from .76 to .80 wrote
  Upgrading alone while the Changelog stopped at .75, because Version Management names Upgrading and no Changelog.
  "Documentation and the ledger", in `CLAUDE.md` and `AGENTS.md` alike, now says that what a release brings carries the
  mark of the release it ships in, which no italic summary replaces, and a later change is a marked subsection that
  leaves the older text as it was, that a tagged release adds its entry to the English Changelog with the summary of
  its annotated tag, that the sidebar keeps the reader's journey, and that a guide page says what the current release
  does. Version Management, the pull request template and `openspec/config.yaml` follow. Proposed and archived through
  OpenSpec (`openspec/specs/working-agreement`).
- **2026-12-10 · A tiled texture's horizontal seams draw on an NVIDIA GTX 1070 as the Reference draws them**: a Bug
  under #203 ([#2175](https://github.com/eQuantic/equantic-ui/issues/2175)). On that GPU (driver 560.94, Windows 11)
  the Vulkan backend drew the two pixel rows after every horizontal seam of the golden scenes' 4-by-3 tile wrong, and
  never a vertical seam. The filter's upper row there is texel row -1, which `tileIndex` wrapped with
  `((index % size) + size) % size`; SPIR-V defines `OpSRem` of a negative dividend, and the driver answered it wrongly
  for the height of 3. Rebuilt on that machine (#2173), a form that still took the remainder of -1 failed the same way,
  and one that takes the remainder of a non-negative index only passes all 30 Vulkan parity scenes. Proposed and
  archived through OpenSpec, with no requirement of the product moving.
- **2026-12-11 · The runtime is a set of modules, and the code editor's family is one of them**: a Task under #2196
  (the second of its four changes, under #2194 and #898). `runtime.js` is now the core. The Server's `BundleRuntime`
  runs `eqc runtime-set`, one bun build with splitting of the core, the dev runtime, the modules the library's
  `modules.generated.json` leaves out of the barrel (the code engine and the components built on it) and the module that
  owns the code surface's lowering, and writes `runtime.modules.json` from the bundler's exports. eqc imports a name
  from the module that exports it (`@equantic/runtime/<Entry>`), and a twin the manifest lacks is EQ0003. The server
  serves the set at `/_equantic/runtime/<set hash>/`, one URL per module whatever the app's build, so a hot reload
  evaluates an owner module once per document and `registerLowering` stays strict. The SDK and the package carry the
  folder, and the VS Code preview follows the import map's prefix to it. Proposed and archived through OpenSpec.
- **2026-12-11 · The component library leaves the core**: a Task under #2196 (the third of its four changes, under #2194
  and #898). `runtime.js` is now what `boot.ts` reaches and nothing else of the SDK's transpiled library: the generated
  barrel `shared/components/index.ts` is gone, `runtime-exports.ts` re-exports no twin but the element classes that extend
  `Element` (a base and its derived classes import each other), and every other component, engine and deferred owner
  module is a module of the runtime's set that a page imports where it reaches it. Two guards read the bundler's
  metafile, `EveryTwinInTheCoreIsImportedByTheCore` and `NoModuleIsInTwoOutputs`, and the served runtime's budget came
  down to the core. Every route of the dashboard loads fewer bytes on first load than before the first change.
- **2026-12-11 · The document preloads its page's module graph**: the last of the four changes of #2196 (under #2194 and
  #898). eqc's bundle worker reads each output's static imports with bun's own parser, and eqc writes
  `wwwroot/_equantic/modules.graph.json`: for each page and the layout, the app's modules it reaches and, through the
  set's graph the manifest now carries (`imports`), every module of the runtime's set behind them. The server writes one
  `<link rel="modulepreload">` per module of the core's closure (the dev runtime's where the dev loop runs) and of the
  page's and the layout's graph, with the page's nonce, after the import map, each by the URL the page then imports it
  by. A first load fetches its graph in one round, each module once, by its link; the bytes a page downloads did not move.
- **2026-12-11 · A benchmark anyone can rerun puts eQuantic.UI beside Blazor's two interactive modes**: a Feature under #2194
  ([#2241](https://github.com/eQuantic/equantic-ui/issues/2241)). `benchmarks/` holds BenchBoard three times with the same routes,
  data and element ids (eQuantic.UI built from the tree, a Blazor Web App on Interactive Server and one on Interactive
  WebAssembly, both from the template of the pinned SDK with prerendering on), one YARP proxy in front of them over TLS and
  HTTP/2 with no compression of its own, and a C# harness on Playwright and the Chrome DevTools Protocol. The harness checks
  that the three leave the same DOM at every step before it measures and fails the run when they do not, counts the total
  page on the wire with each response's `Content-Encoding`, times the first working click, FCP and LCP, the click latencies,
  the browser's heap and the server's memory per session, shuffles the framework order every round, and keeps every round's
  raw JSON, failures included. `REPORT.md` and the README's benchmark section are written by its report writer and hold the
  placeholder `‹pending›` until the first published run, which comes after #2196 and is measured with #2240; a test fails if
  the committed files are not the writer's output. A change that touches only `benchmarks/` no longer pays for the build,
  the conformance suite, the Mac jobs or the samples. Proposed and archived through OpenSpec (`openspec/specs/benchmarks`).
- **2026-12-11 · A Photon app publishes with Native AOT on Windows, and CI holds its warnings and its image**: a Task under
  #307 ([#2204](https://github.com/eQuantic/equantic-ui/issues/2204)), the first row of the native track's Native AOT
  matrix that the owner promised in Discussion #1518. `dotnet publish -p:PublishAot=true` failed at restore on every
  host (NETSDK1207, on the two netstandard2.0 projects an app builds with, which no edge's `GlobalPropertiesToRemove`
  reaches), so no Photon app had ever been published with it; the two projects declare the property local and false now.
  The `aot-windows` job publishes `samples/PhotonDesktop` for `win-x64` on `windows-latest`, counts its `IL2xxx` and `IL3xxx`
  warnings per code and per source against a baseline that may only shrink (none today: the publish reports none), and
  runs the image with 120 frames: it presented them through the Reference backend, built its 124 accessibility elements and
  exited 0, and the check reads what it printed, never only its exit code. A warning planted in the sample failed the job
  naming `IL2026` and `IL3050` at its file, and the image built from that code crashed, which the image check reported. Not covered
  yet: macOS, iOS, Android and Linux.
- **2026-12-11 · A reader hears where a field's caret stands, on Windows first**: `SemanticNode` carries a field's
  selection (a code surface's `Reading`, the edited field's caret), and the Windows bridge offers UI Automation's text
  pattern: the document, the selection, ranges that move by grapheme, word, line and document, a range's Select, and
  the text events Narrator reads a caret's move from. A real UI Automation client drives every new slot against a
  Photon window. A password field's value, which every shell had handed a reader as the secret, is now the dots it
  draws. Android, macOS and iOS follow under [#2180](https://github.com/eQuantic/equantic-ui/issues/2180).
  Proposed and archived through OpenSpec (`openspec/specs/native-accessibility`).
- **2026-12-11 · A reader is told a field is a password's, on Windows and Android**: `SemanticNode.Obscured` carries
  `TextEntry.Obscure`. UI Automation answers `IsPassword`, watched so a field whose dots are shown tells Narrator, and
  Android sets the node's password state, read as `password="true"` in the emulator's accessibility dump. macOS and
  iOS follow under [#2256](https://github.com/eQuantic/equantic-ui/issues/2256). Proposed and archived through
  OpenSpec (`openspec/specs/native-accessibility`).
- **2026-12-11 · A save keeps what a referenced project compiled.** Every save of any page of an app that referenced a
  project or a source package compiled again each referenced type a module imports, about 870 ms of a 957 ms save over
  the formula package. A warm build keeps those compiles as it keeps the app's own, and a change to the container's
  registrations compiles everything again, which also closes a stale `services.provide` after a lifetime edited inside
  a method. The dashboard's `/sheet` calculates again, and its fastest warm save is 463 ms against a ceiling of 1500
  ([#2224](https://github.com/eQuantic/equantic-ui/issues/2224)).
- **2026-12-11 · A sheet calculates its formulas, in a package an app opts into**: the first pull request of slice 7 of
  the spreadsheet's plan, a sub-issue of the epic #981
  ([#989](https://github.com/eQuantic/equantic-ui/issues/989)), closing 7a
  ([#2207](https://github.com/eQuantic/equantic-ui/issues/2207)) and 7b
  ([#2208](https://github.com/eQuantic/equantic-ui/issues/2208)). A package that packs its sources with an
  `EqSourceLibrary.marker` is compiled by each app's build as a referenced project is, and eqc decides what the
  runtime provides by a type's assembly, not by its namespace, so `eQuantic.UI.Sheet.Formulas` reaches the browser
  while `runtime.js` stays byte for byte the same. An app opts in with the package reference and
  `new SheetController(calculator: new FormulaCalculator())`. The engine reads Excel's grammar and precedence
  (`=-2^2` is 4), computes the first tier of 42 functions, recalculates only what follows a change, once per step and
  with no recursion, holds a circular reference at 0 and names it in the status bar. A formula is stored in Excel's
  form and shown in the culture's (`=SUM(1,5;2)` in pt-BR). An app adds its own function in C#. A chain of 100 000
  cells recalculates in 62 ms in .NET and 215 ms in the browser, against budgets of 100 and 400. `ISheetCalculator`
  widens and its old members go (`Bind`, `Evaluate(cell, document)`, `Dependents` over a set, `Circular`, `Store`,
  `Display`, `Holder`; `Shift`, `Relocate`, `Move` and `Assist` are declared for the slices after this one), and
  `SheetController` takes the calculator. Excel's own answers for the fixture wait for the saved workbook. Fixed in
  the same change: four edge cases of the typed values
  ([#2214](https://github.com/eQuantic/equantic-ui/issues/2214)), a bare type as a switch statement's case that was
  compiled to an equality, silently ([#2222](https://github.com/eQuantic/equantic-ui/issues/2222)), and
  `string.CompareOrdinal`'s five-argument overload, which the build refused
  ([#2223](https://github.com/eQuantic/equantic-ui/issues/2223)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet-formulas`).
- **2026-12-11 · A static class that holds no state crosses as functions, and a page imports the factories it calls**: the first
  of four changes under #2196 ([#2196](https://github.com/eQuantic/equantic-ui/issues/2196), under #2194 and the 1.0 epic
  #898). A static class with no static field, property, event, static constructor or type parameter is written as one module
  per method and per `const`, exporting `Class$member` (`UI$button`), and every call, method group, extension call and bare
  constant read the bound tree shows imports the function it names. The rule reaches the SDK's 25 such classes (`UI`,
  `ChartsUI`, `SpreadsheetsUI` and the engines' helpers among them), the app's generated `AppUI`, a referenced project's and
  the app's own, and is read from the class's symbol, from an assembly's metadata too, where a reference shows public members
  only. On the dashboard sample every page's first load went from four modules to three (the `/azulejo` page from six to three),
  and no chunk imports every app component; the served runtime grew by 1,867 bytes raw and 770 gzip, one header and one barrel
  line for each function, until the module set of the next change takes the library out of it. Proposed and archived through
  OpenSpec, with the runtime's budget recorded.
- **2026-12-11 · Main green again after #2206.** `SheetSummaryTests`' whole-sheet test wrote `1,5` into 100 000 cells
  in the culture the test host ran in, and since a cell's value is read when it is written (#987), CI's invariant
  culture read it as text; it had passed on a Mac whose culture reads a comma as the decimal point. The cells are
  now written in pt-BR, proved both ways with the host's culture set to the invariant one
  ([#2220](https://github.com/eQuantic/equantic-ui/issues/2220)).
- **2026-12-11 · A number being typed is written once**: a Task under #208
  ([#2198](https://github.com/eQuantic/equantic-ui/issues/2198)), second pull request. `MoneyInput` and `NumberInput` each
  kept a buffer of what the reader had typed, the rule for when it is a number the field takes, its complaint, the rule for
  when a parent's rebuild keeps it and the settling on focus. They are now one internal `NumberEntry`, and each component
  says only how its number is read, written, exemplified and named in a message. The pair goes from 21 repeated windows to
  17 in `repeated-code.baseline.txt`, and the baseline says what the 17 are: the declaration, assignment and adoption of the
  same eight `TextInput` settings, which cannot be written once without a public base type. `DatePicker` and
  `DateTimePicker` stay at 3 windows, with their reason: constructor assignments and five declared settings, no behaviour.
  Behaviour is unchanged on the web and on Photon. Proposed and archived through OpenSpec with no spec delta.
- **2026-12-11 · Android sets a shipped variable face at the weight on its axis**: the paint now carries the
  file's `wght` variation, clamped to the file's range, and the typeface is asked for its own weight so minikin
  lays no fake bold over the instance. Measured on an Android 15 emulator against the table the Mac and Windows are
  held to: every weight measured 1.000 em before, and 0.5, 0.835, 1, 1.1, 1.3 and 1.5 em after, at 170 dp. With
  this, every shell and the web set the axis ([#1061](https://github.com/eQuantic/equantic-ui/issues/1061)).
  Proposed and archived through OpenSpec (`openspec/specs/font-faces`).
- **2026-12-11 · CoreText stops a cut line at its paragraph's end**: a Bug ([#2174](https://github.com/eQuantic/equantic-ui/issues/2174)),
  found by the review of #2165. A block cut to its lines on the Mac rebuilt its last line to the end of the content so
  CoreText could mark it, and a line that ended its paragraph at a hard break ran the next paragraph into it:
  `Text("short\nsecond", maxLines: 1)` drew "shortsec…" where the web, Android and Windows draw "short". The line that
  ends its paragraph is now drawn as the layout gave it, a cut line is rebuilt to its own paragraph's end, and
  `TruncationContractTests` holds both on the macOS job as it holds DirectWrite on Windows.
- **2026-12-11 · One concept is written once, and an instrument fails the second copy**: a Task under #208
  ([#2198](https://github.com/eQuantic/equantic-ui/issues/2198)). A copy-paste detector over windows of six consecutive
  lines of code (blank lines, comments and imports left out) found 842 windows repeated in 137 pairs of files across the
  runtime's hand-written TypeScript and the C# the transpiled twins come from. `NoRepeatedCodeTests` now holds it: it
  finds the windows again on every run, compares the pairs of files with `repeated-code.baseline.txt`, and fails a pair
  that is new or has grown naming both places by file and line, while the baseline may only shrink and its regenerator
  writes a removal and refuses a copy. The first pull request made three of the runtime's pairs one implementation each:
  `index.ts` is `export *` of the aggregator `shared/runtime-exports.ts` plus the names a page's own code reaches beyond it
  (64 windows), a node's configuration type is derived from its wire shape in `nodes.ts` (33), and the sortable list and
  the drop zone share `dom/carry.ts`, the controller, the pointer carry and the keyboard carry (66), which also takes
  2,173 bytes gzipped off the served runtime, recorded as a delta of its own. The C# pairs
  (`MoneyInput` and `NumberInput`, `DatePicker` and `DateTimePicker`, the spreadsheet's `FormulaBar`, `StatusBar` and
  `Spreadsheet`) stay in the baseline for the second pull request. Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-12-11 · A formula's references follow the grid**: 7c of the spreadsheet's slice 7
  ([#2209](https://github.com/eQuantic/equantic-ui/issues/2209), of
  [#989](https://github.com/eQuantic/equantic-ui/issues/989)). Rows and columns inserted or deleted move every
  reference past the band, widen or shrink a range and write `#REF!` into the text of a reference wholly inside a
  deleted band, and an undo gives each formula's text and value back exactly from the snapshots the edit records. A
  fill, Ctrl+Enter and a paste of what the sheet copied write each formula with its relative references moved by the
  distance from its source, anchored ones held and `#REF!` off the grid, never as a series; a paste from elsewhere is
  written as typed, and a copy puts on the clipboard what the cells show. `SheetController.MoveRange` moves a range in
  one undo step, with no gesture bound to it until #986. Measured by the spec's eleven scenarios in .NET and by seven
  operation scripts run in .NET and in the browser's twin in `en-US`, `pt-BR`, `de-DE` and `fr-FR`. The sheet's repeated
  code is folded in the same pull request
  ([#2239](https://github.com/eQuantic/equantic-ui/issues/2239)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet-formulas`).
- **2026-12-11 · TalkBack hears where a field's caret stands, and what was typed**: Android's half of
  [#2180](https://github.com/eQuantic/equantic-ui/issues/2180). A field's node carries its selection and says it is
  editable, and after each frame a field reports the text-changed and selection-changed events Android's own edit
  field reports. `FieldEdits.Between` finds where the text changed without splitting a surrogate pair, and a code
  field's window of lines, which slides as its caret moves, is told as edited only when the change ends at the caret
  (the rest of the slide is [#2262](https://github.com/eQuantic/equantic-ui/issues/2262)).
  `uiautomator events` on an API 35 emulator read the tap, the typed letter and two caret moves, and nothing
  without the change. Proposed and archived through OpenSpec (`openspec/specs/native-accessibility`).
- **2026-12-11 · The Mac and the iPhone report where the app is, as every other target does**: `IAppLifecycle`
  resolves on macOS and iOS ([#1566](https://github.com/eQuantic/equantic-ui/issues/1566)), so a component that stops
  its clock at `Hidden` stops it under a minimized Mac window and in a phone's background. The iOS scene delegate
  reports the scene's own callbacks and only the scene that connected last may speak, as only the front activity does
  on Android; the Mac window reads the application's activation and hiding with the window's miniaturizing and
  occlusion together, says nothing before the window first appears and nothing after it closed. Measured on an iOS 27
  simulator (home: `Inactive`, `Hidden`, `Paused`; back: `Hidden`, `Inactive`, `Resumed`) and on a real Mac window
  driven by the system's own calls, which also found that the window's loop ended whenever its application was
  hidden or the window minimized, taking the process with it. The `WidgetsBindingObserver` row of the parity audit
  reads SAME. Proposed and archived through OpenSpec (`openspec/specs/app-lifecycle`).
- **2026-12-11 · Main green again after #2231.** The two build cost tests the formula engine brought held a build's
  time to twice what the machine that recorded it measured, and a shared runner is about three times slower: a save of
  the formula package's page read 1396 ms against twice 654 on `ubuntu-latest`. The work stays held exactly, and the
  time to an order of magnitude above its record, the perf harness's rule for a time read on any machine, which still
  fails a build ten times slower than its record ([#2237](https://github.com/eQuantic/equantic-ui/issues/2237)).
- **2026-12-11 · Main's samples job green again after #2231.** The dashboard's `/sheet` had referenced the formula
  package, and a package eqc compiles from its sources costs every save of any page its compile (#2224): the fastest
  warm save of the dashboard read 2044 ms, then 4367 ms, on the macOS runner, against a budget of 1500. The dashboard
  stops referencing the package until #2224 lands, its `/sheet` holding values as before, and a warm save reads
  311 ms again; the Studio's gallery keeps calculating ([#2249](https://github.com/eQuantic/equantic-ui/issues/2249)).
- **2026-12-11 · The Mac's real-window test asks Finder off the main thread, and a timeout says what the child wrote**: a
  Bug under #2069 ([#2234](https://github.com/eQuantic/equantic-ui/issues/2234)). The real-window lifecycle test of #2232
  timed out on its first GitHub macOS runner while its twin, which takes the same steps, passed in 4 s. Its window host
  ran `open -b com.apple.finder` inside the lifecycle listener, on the main thread, and the likely cause is a Finder that
  had to start first holding the window's loop still past the deadline: the twin ran second, and main's next run passed
  the same test. `ChildProcess.Run` killed it and said nothing of how far it got, so nothing measured which step stalled.
  Finder is asked off the main thread now, and a child killed at its deadline is reported with the last lines it wrote.
- **2026-12-11 · The Mac's real-window test takes the front it is given**: a Bug under #2069
  ([#2244](https://github.com/eQuantic/equantic-ui/issues/2244)). After the unhide, the test's host waited for the app
  to be `Resumed`, and a GitHub runner's session never gives the test process the front: the run stopped at `Inactive`
  and timed out, which #2234's timeout output showed. A settled `Inactive`, two seconds with no `Resumed`, now ends
  the run from behind another application, which is what putting Finder in front proved. Three rounds on a runner
  passed.
- **2026-12-11 · The runtime check finds boot by its export**: a Bug under #2069
  ([#2229](https://github.com/eQuantic/equantic-ui/issues/2229)). #2199 shortened the served runtime's locals, so `boot`
  is declared under a short name and exported as `boot`, and the two CI checks that looked for `function boot` failed
  `build-packages` on every run of main from 17f6821ec on. A pull request's own run skips that job, which is how the
  change went green. Both checks look for the export now.
- **2026-12-11 · The shared-library sample's check reads the factory as functions**: #2242 made the app's generated
  factory cross as one module per method, and `check-shared-library-sample.sh` still asserted `AppUI.wordmark()` and an
  `AppUI.ts`. The `samples` job runs on macOS, only in the merge queue, and #2242 left the queue before its run
  ended, so every later pull request failed there. The check now asserts `AppUI$wordmark` and its module, and reads a
  project's path with either separator, so it runs on Windows too. Each assertion was shown to fail on a copy of the
  sample with its link taken away ([#2257](https://github.com/eQuantic/equantic-ui/issues/2257)).
- **2026-12-12 · The runtime, the pages and the AOT row measured again, from one tree**: every step that moved the
  served runtime since 0.2.0-preview.80 built again at its own merge and at the commit before it, each with its own
  bun arguments or its own eqc, and its core (`runtime.js` and its static chunks since #2260) measured raw, `gzip -9`
  and `brotli -q 11`: 1,735,683, 425,369 and 336,697 bytes at .80, 574,475, 179,689 and 155,027 at `b0bda507e`. The
  dashboard sample's pages measured again with `scripts/measure-page-downloads.py` in Release and Production agree
  with #2196's tables on 30 of 32 routes byte for byte raw; `/sheet` and `/table` grew with #2267, which merged after
  the last slice was measured. Blazor's `blazor.web.js` from the SDK `global.json` selects (10.0.9) is 200,538, 54,980
  and 47,537; the 246,229 #2194 recorded was .NET 11.0.0's file. The Native AOT row and the app lifecycle on every
  target are read from CI's run of `main`. Written in `docs/SERVED-RUNTIME-GROWTH.md` with the method, in the wiki's
  Performance, Runtime and Build Flow pages in five languages, and on the site
  ([#2240](https://github.com/eQuantic/equantic-ui/issues/2240)).
- **2026-12-07 · A component holds a focus node, and one traversal moves it on every target**: a component
  could not hold the focus or move it from code; four counters each reached one kind of stop, and Photon and the
  web walked Tab by two orders nothing shared. `FocusNode` and `FocusScopeNode`, with Flutter's names
  (`RequestFocus`, `Unfocus`, `HasFocus`, `HasPrimaryFocus`, `NextFocus`, `PreviousFocus`, `Changed`), are
  held by a component and handed to the `Focus` and `FocusScope` nodes around any child. One `FocusManager`,
  written once in the vocabulary and transpiled into the runtime, decides where Tab, Shift+Tab and a request
  land on both targets, in each target's tree order, with Flutter's three scope edges (`TraversalEdgeBehavior`);
  a request is applied after the write that follows it and lands where the stop is, scrolling nothing, while a walk
  brings the stop it reaches into view, and a modal layer's Tab walk is a closed-loop scope. The walk is not the
  runtime's core: a page downloads it where it builds a `Focus`, or when its first modal layer opens. At
  the root Photon wraps and the web lets the browser's Tab leave the page; with nothing focused, the browser's Tab
  also enters it, from where the person is, past what the walk skips. Content the manager does not own (an
  `HtmlElement`'s input or link, an `iframe`, a native `select`) stays reachable in the browser's order.
  `Navigable.FocusVersion` is gone: `TreeView` holds a `FocusNode` and asks it for the keyboard, and doing so
  showed the web applying a request made inside a `SetState` before that state's write, which it no longer does
  ([#1897](https://github.com/eQuantic/equantic-ui/issues/1897), slice 1 of
  [#1565](https://github.com/eQuantic/equantic-ui/issues/1565)). Proposed and archived through OpenSpec
  (`openspec/specs/focus-traversal`).
- **2026-12-09 · A button's, a field's and a revealed action's glyph take the developer's node.** `Button`'s leading,
  `IconButton`'s icon and selected icon, `TextInput`'s and `FormInput`'s leading, `CultureSwitcher`'s icon and
  `SwipeableRow`'s action icon each take a `VisualNode`, as a parameter of the constructor the factory mirrors, read
  back through a property with no public setter, the shape #2122 settles for every knob. Each component states the size and
  the colour it gave the glyph on the box around the node, so `Icon(Icons.X)` with no look of its own draws as the glyph
  did, on Photon and on the web, and an icon that names its own colour keeps it, which the icon button used to throw
  away. The seven `glyph` entries left the catalog's baselines, and the variant matrix moved only by the box around
  each icon, at the icon's own bounds. A glyph does not convert to a node, so each call that handed one writes
  `Icon(...)`, as Flutter asks, and the Upgrading page has the lines
  ([#2091](https://github.com/eQuantic/equantic-ui/issues/2091)).
- **2026-12-09 · A Photon app's icon written in C# draws its SVGs on every head**: a Bug under #1587
  ([#2010](https://github.com/eQuantic/equantic-ui/issues/2010)). The native SDK wrote the `Vectors` catalog for the app's
  screens since #1946 and still handed eqicon the icon's source alone, so an `AppIcon.cs` that draws `Vectors.Launcher`
  built the web icon and failed on every device head, and a native app's icon had to redraw its brand as shapes. The
  native `_EQuanticAppIconInputs` now asks for the catalog first and hands it beside the icon to the Android, iOS,
  Windows and macOS icons and to the one drawn with no target framework. `AppIconVectorsSdkTests` draws each head's icon
  with this build's eqicon and reads the SVG's colour back at its centre. The wiki's Assets page says so in its five
  languages. Proposed and archived through OpenSpec (`openspec/specs/app-icon`).
- **2026-12-09 · A Photon window draws in its image's format, and survives a frame that throws**: driven on a real
  device under the Khronos validation layer, on a surface with no window, a Vulkan window's frame loop broke five of
  Vulkan's rules: every pass bound the pipelines made for the offscreen RGBA, whatever its image's format; a presented
  image's render pass carried a dependency no pipeline was made for; one render semaphore served every image; a resize
  right after a present destroyed images the present still used; and a frame that threw left its pass open and its
  acquire semaphore signalled, so the frame loop never drew again. On Metal, the unended encoder of a pass that threw
  aborted the process. A pass is `IDisposable` now and one disposed unsubmitted is abandoned, pipelines exist for
  every format a pass may draw into, each image has its semaphore, a swapchain waits for its presents before its
  images go, and a window frame that throws leaves its image to the next one
  ([#1963](https://github.com/eQuantic/equantic-ui/issues/1963), [#1964](https://github.com/eQuantic/equantic-ui/issues/1964),
  [#2139](https://github.com/eQuantic/equantic-ui/issues/2139)). Proposed and archived through OpenSpec
  (`openspec/specs/frame-passes`).
- **2026-12-12 · 0.3.0-preview.1 released** from `e772e9acd`, a new minor, at the owner's choice over 0.2.0-preview.81. It
  ships the thirty-seven pull requests merged since 0.2.0-preview.80. A page downloads the components it reaches and
  nothing else (#2196): the runtime a page loads first is a core of 179,689 bytes gzip, from 425,369, measured step by
  step in `docs/SERVED-RUNTIME-GROWTH.md` (#2273). A sheet holds the value each cell means, calculates Excel's formulas
  and its references follow the grid (#2206, #2231, #2267). A component hears the app's lifecycle on every target
  (#2187, #2232), and a reader hears a field's caret and that it is a password's on Windows and Android (#2259, #2261,
  #2263). A Photon app publishes with Native AOT on Windows (#2248), and a benchmark anyone can rerun puts eQuantic.UI
  beside Blazor (#2266). The release folded twenty-five per-change API files, thirty-seven ledger entries and twelve
  runtime deltas, for a base of 180,487 bytes, and taught the version-mark guard to read a mark on work not yet
  released, which found 72 marks still promising 0.2.0-preview.81. Its tag run passed every job on its first attempt and
  published 56 packages through trusted publishing, and wrote the release page. An app restores at 0.3.0-preview.1
  from nuget.org, measured on a fresh app and an empty package cache at 10:27Z
  ([#2275](https://github.com/eQuantic/equantic-ui/issues/2275),
  *[v0.3.0-preview.1](https://github.com/eQuantic/equantic-ui/releases/tag/v0.3.0-preview.1)*).
- **2026-12-12 · A text field takes every knob as an argument.** `TextEntry` took ten of its knobs only through an
  object initializer and four through a factory tail, and `TextInput`, `NumberInput` and `MoneyInput` six more through
  the initializer alone, sixteen in the knob baseline (#2074). Edgar's decision for #2122 is that a knob is a
  constructor argument, never a tail, so `TextEntry`'s constructor takes all fourteen, its factory mirrors it with no
  tail, the three components take theirs the same way, and every property loses its init accessor. A Roslyn rewrite
  moved the 113 initializer sites of the tree to named arguments, comments kept, and the runtime's `TextEntry` takes
  the knobs before its config. The baseline lost the slice's sixteen lines
  ([#2142](https://github.com/eQuantic/equantic-ui/issues/2142)).
- **2026-12-12 · A component's build reads a value that animates, on the web and on Photon**: a block of the 1.0
  catalog under #193 ([#1559](https://github.com/eQuantic/equantic-ui/issues/1559)). `AnimatedBuilder(value, builder)`
  hands its builder a value on its way to `value`, on every frame, on the curve and duration of a `MotionSpec`, from
  `from:` when the node appears, with a `repeat:` and an `onEnd:`. A build that hands another value starts a run from
  where the value is, and a frame rebuilds only the builder's child. `Simulation` (position, velocity and rest, in
  seconds, as Flutter's) and `CurveSimulation` are written once in a new `Motion` folder of the vocabulary, which the
  runtime transpiles, together with `ValueAnimation`, the run each target keeps per node, and `CurveEvaluator`, no
  longer server-only, so the browser and Photon compute the same value. The parity table's `AnimatedBuilder` row reads
  DIFFERENT. The spring stays out until the design handoff specs it, an open question #1560 owns. Proposed and archived
  through OpenSpec, with the `motion` capability's first requirements.
- **2026-12-12 · A formula is written with help: coloured references, Point mode, F4, completion and the argument hint**: a User Story under #989 ([#2210](https://github.com/eQuantic/equantic-ui/issues/2210), 7d of the spreadsheet formulas epic [#989](https://github.com/eQuantic/equantic-ui/issues/989)). An app that passes `new FormulaCalculator()` to its `SheetController` writes nothing more and gets, in the browser and in a Photon window, each reference of a formula being edited drawn in a tone in the cell's editor and the formula bar, with its range outlined on the grid in the same tone (dashed for the range being pointed, solid for the others), the tones taken from `SheetTheme.References` or, when a theme names none, derived from its data series and darkened or lightened until they read at 4.5:1 against the cell; Point mode, where an arrow, a click, a drag or a header writes a cell, a range or a whole column or row after `=`, an operator, `(` or the list separator, with Shift stretching and F2 leaving for Edit mode (`SheetEditMode.Point`, appended); F4 cycling `A1`, `$A$1`, `A$1` and `$A1` on a typed range's end at the caret, a pointed range whole and a selection by its first reference, which is ⌘T in a Photon app on a Mac and F4 in a browser, where ⌘T is the browser's; completion of the catalogue's names by prefix, an app's own functions included, with Tab writing `NAME(` and opening the hint; and an argument hint that marks the caret's argument, brackets the optional ones, uses the culture's list separator and expands a repeating parameter as arguments are typed (`SUM(..., [number4], [number5], ...)`). The list and the hint are the code editor's own, moved into one place both use, and the sheet's surface owns the door so a screen reader hears the list. `ISheetEntryAssist`, which the first pull request declared and 0.3.0-preview.1 shipped, was reshaped without keeping the old shape beside it: its `Language` and its three old signatures are retired, a break of the contract surface for the next release's notes. The rules were measured in Excel for the web on 2026-12-12, and what it could not show (the list's own keys, Ctrl+arrow in Point mode, the hint's separator in other cultures, F4 with the caret at a reference's start) follows Excel's documented behaviour and is marked "to measure in desktop Excel" in the change's design. Both doors stay the textbox a textarea is and complete from their lists, each list named after its field, which an axe pass in Chromium required. Five scenes of it are written once in the dashboard, set in a face whose advances are Photon's measurer's, drawn by Photon's reference renderer and held in Chromium to the same pictures, pixel and text box. The wiki's Formulas and Lists and Data pages say it in five languages. Proposed and archived through OpenSpec (`openspec/specs/spreadsheet-formulas`, `openspec/specs/spreadsheet`).
- **2026-12-12 · A gesture's state change is written in the task that asked for it, and its result paints in the frame
  that follows**: a Bug under #2194 ([#2284](https://github.com/eQuantic/equantic-ui/issues/2284)). BenchBoard
  measured every light gesture at 32 ms against Blazor's 16: the runtime rendered a `SetState` on the next animation
  frame, so its DOM changed inside that frame's callbacks and anything waiting for the change and then for a frame
  saw it one frame late (every first mutation but the route change's ran in a frame callback, measured with the
  harness's own Chromium). A render now runs in the microtask checkpoint that ends the asking task, as Flutter builds
  in the frame the mark was made for and Blazor renders in the event; a render asked for during a render, or after a
  task already ran eight, waits for the frame with its hidden-tab backstop. The style atomizer looks up a declaration
  it already atomized under the theme in use, which was about a fifth of the grid's render. On a quick run, toggle,
  filter typing and form submit went from 32 to 16 ms unthrottled, sort 1,000 rows from 101 to 78 ms and inline edit
  from 68 to 50 ms; what is left, the grid lowered whole by a gesture that changes one row, is
  [#2288](https://github.com/eQuantic/equantic-ui/issues/2288). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
- **2026-12-12 · A header pins or collapses over its scroll view, on the web and on Photon**: a User Story under #191
  ([#1558](https://github.com/eQuantic/equantic-ui/issues/1558)). `CustomScrollView` gains `SliverPersistentHeader`, a
  header that occupies `maxExtent` and collapses to `minExtent`, pinned or scrolling away; `SliverMainAxisGroup`, a
  section whose pinned header lets go at the section's end; and `SliverAppBar` with `FlexibleSpaceBar` and
  `CollapseMode`, an app bar that collapses into a toolbar that stays at the top, its one title shrinking into it. The
  look of a collapse is declared as `BoxStyle.Collapsed` beside `Scrolled` and followed in the frame already drawn,
  with nothing built again, on both targets; a header that collapses is a `Pinned` with a `CollapseExtent`. The sliver
  protocol widens: a sliver's `Layout` and `Build` take a `SliverContext` beside the constraints, and
  `SliverConstraints` and `SliverGeometry` gain `Overlap`, `MaxScrollObstructionExtent` and `Inner`. Photon pins as the
  web's sticky does: a header is released at the end of its parent, one nested in another pins inside it, and the pin
  holds at every offset. `AppBar.Scrolled` goes, with its migration line in Upgrading: the bar's box declares its
  scrolled look from the theme. Floating and snap are #2158 and #2159. Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`, `openspec/specs/interaction-states`).
- **2026-12-12 · A page's document carries only what that page has**: a Bug under #2194
  ([#2283](https://github.com/eQuantic/equantic-ui/issues/2283)). For the same page the document was four to seven
  times Blazor Server's, and a document is never compressed. The shell's frame, the theme's faces and its stylesheet
  are now one file per theme mode, and a theme the runtime does not carry is a script, both linked from
  `/_equantic/shell/<hash>` and cached `immutable`; Photon's theme and the invariant culture's format, which the runtime
  holds, are not sent; the template's comments stay in the template; the nonce is written only under a policy; and what
  every layout box and every pressable declares alike is a class of its kind (`eq-box`, `eq-press`) rather than two or
  seven atomic classes on each. Measured on the benchmark's app: `/form` from 56,721 to 24,803 bytes, `/` from 138,492
  to 97,292, `/grid` from 1,609,146 to 1,297,360, whose rest is mostly the markup's atomic classes. Every route of the dashboard has its document's size
  recorded, and `DocumentBudgetTests` fails when one grows past it. Proposed and archived through OpenSpec
  (`openspec/specs/served-document`).
- **2026-12-12 · A section wrapped in its own theme reads in that theme's faces, on the web and on Photon**: a Bug
  under #2069 ([#2300](https://github.com/eQuantic/equantic-ui/issues/2300)). An app that places
  `new Theme(brand, child)` over a section, with a `brand` whose `TextFamily` and `MonoFamily` differ from the app's,
  saw the section's text in the app's faces on the web, and the issue took Photon to draw the section's. The first
  failing test on Photon showed it did not either: it measured and painted every text of the section in the host's
  theme, and an app's `MonoFamily` was measured by a component (a code block's gutter, the editor's caret) in the
  platform's face while the same text was drawn in the app's. The email already honoured the section's faces and
  only gained a test. Now the text, the code and every component built inside the section read in the section's
  faces on the web, on Photon and in an email, nearest theme first; on the web the faces are written on the
  section's own element with no element added, by the server and by the runtime alike, so they survive hydration
  and a component re-rendered alone; a family that ships files is declared by the page that uses it, in the head of
  the served page and in the document by the runtime; a component measures in the face it draws in; and a section
  that names the app's own faces writes nothing. A bridge drawn in a theme of its own
  (`new VisualNodeComponent(node, brand)`) is a themed subtree on the web, as it is on Photon: where its theme's
  faces differ from the page's, its root carries them and its text is set and measured in them, and a bridge with
  no theme of its own is drawn in the page's theme. The merge of a role, a node and a theme takes the faces apart from
  the role (`EffectiveTypeStyle.Resolve`, breaking in preview). A section's role sizes and default colours still
  follow the app's theme, and a component re-rendered alone loses a section's `dir`, which is
  [#2309](https://github.com/eQuantic/equantic-ui/issues/2309). Proposed and archived through OpenSpec
  (`openspec/specs/typography`).
- **2026-12-12 · A session writes a wiki section on the page of its kind, now that Components, Code Editor and Photon
  are split**: a Task under #160 ([#2289](https://github.com/eQuantic/equantic-ui/issues/2289)). The documentation
  site's phase 5 split the three longest wiki pages in the five languages: Components keeps the component model, a
  base of the app's own and the catalog, and Interaction and Accessibility, Fields and Styles, Lists and Data, and
  Layout, Links and Overlays take what the components share (wiki `3809ed9`); Code Editor and Photon say what an app
  writes, and how each draws moved to their Internals pages (wiki `3ae92e6`). The Workflow section names the page each
  kind of section goes on, and a wiki branch cut before the split carries its change to the page its section moved
  to. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-12-12 · No bundle of the runtime is tracked anywhere under the Server's wwwroot**: a Bug under #2069
  ([#2277](https://github.com/eQuantic/equantic-ui/issues/2277)). #2267 committed `runtime.js`, `runtime.dev.js` and
  their maps at `src/eQuantic.UI.Server/wwwroot/`, leftovers of the layout before #2260 in a worktree built before it,
  because `.gitignore` ignored only the new `wwwroot/runtime/` folder and `ServedRuntimeIsABuildOutputTests` asked git
  only about that folder. Evaluated on `main`, the four were `None` items with no `Pack` and no copy, so nothing
  packed, embedded or served them: they were a build output that would lag the runtime's source. They are removed,
  `.gitignore` ignores every `runtime*` name and every map under that `wwwroot/`, and a new case fails when any
  tracked file there is a bundle or a map, and when the earlier layout's names are not ignored; with the four tracked
  again it fails, and the folder's case passes, which is how they got in.
- **2026-12-12 · An anchored panel, an overlay and a banner take every knob through their factory.** `Anchored`'s
  twelve knobs, `Overlay`'s five, `Popover.Placement`, `Tooltip.Placement`, `Banner`'s actions and dismiss and
  `Drawer`'s edge and width are constructor parameters after the ones each had, and the factories mirror them, so a
  screen writes `Anchored(anchor, panel, open: isOpen, onDismiss: Close)` and never an initializer. The properties are
  read-only, every call site in the tree passes the knobs by name, the vocabulary's `Anchored` and `Overlay` take them
  in the C# order, and the 24 lines leave `factory-knobs.baseline.txt`. Nothing draws differently: the parity fixture
  and the variant matrix did not move ([#2140](https://github.com/eQuantic/equantic-ui/issues/2140),
  [#2141](https://github.com/eQuantic/equantic-ui/issues/2141)).
- **2026-12-12 · The benchmark's headline shows the first paint beside its two figures** (#2316). The harness's
  headline now carries the FCP of the same cold loads of `/` as `firstPaint`, in `REPORT.json`, in `REPORT.md`'s
  headline and in the root README's section, regenerated from run `20261212-193053-62f1faf7`: eQuantic.UI 300 ms,
  Blazor Server 392 ms, Blazor WebAssembly 396 ms. With the largest paint, which equals it in this run, it is what
  eQuantic.UI wins of the cold load in all three columns. The site's benchmarks page, whose title claimed less to
  download and a sooner first click while Blazor Server won both, reads the new figure in eQuantic/equantic-ui-web#23.
- **2026-12-12 · The benchmark's first run is published**, as part of #2194:
  `benchmarks/results/20261212-193053-62f1faf7`, measured on `main` at 62f1faf7f (after #2290, #2295 and #2301) by the
  Benchmarks workflow, 16 rounds on a GitHub-hosted runner, and written into `REPORT.md`, `REPORT.json` and the root
  README by the harness's report writer. On `/`, cold, under a weak 4G with a 4x slower CPU: eQuantic.UI 326.7 KB to its
  first working click at 2,243 ms, Blazor Server 148.8 KB at 1,736 ms, Blazor WebAssembly 2,209.7 KB at 14,415 ms.
  eQuantic.UI paints first (300 ms against 392 and 396), matches both on the light gestures unthrottled (16 ms), answers
  the heavy gestures sooner than Blazor Server on the weak 4G (an inline edit in 513 ms against 2,044), and holds 846 KB
  per session on the server at 50 sessions against Blazor Server's 1,642 KB and Blazor WebAssembly's 773 KB. Blazor
  Server wins the first load's bytes and the first click, Blazor WebAssembly wins the heavy gestures on the weak 4G, and
  both Blazors win them unthrottled. The run's raw JSON and screenshots are committed; its server logs are left in the
  workflow's artifact.
- **2026-12-12 · A page's first paint waits for nothing its document does not carry**: a Bug under #2194
  ([#2298](https://github.com/eQuantic/equantic-ui/issues/2298)). Since #2283 linked the shell's stylesheet, a cold page
  painted about twice as late under the benchmark's weak 4G. The sheet was the page's one render-blocking request, one
  round trip after the document's, and its bytes crossed beside every module the head preloads. Every document carries
  the sheet again by default, with no cookie and nothing that varies by one; every other saving of #2283 stays. An app
  can choose `UseLinkedShellStylesheet()`: the first page a browser opens carries the sheet and fetches its file without
  waiting for it, an `eq-shell` cookie names the file, and every later page links it from the cache. That saves the
  sheet's bytes on later pages, at the cost of a functional cookie and a document that varies by it. Measured on the
  benchmark's app, cold, in Chromium under the weak 4G, the first paint of `/` came at 452 ms before #2283, 760 after it
  and 424 now; `/grid` at 432, 848 and 420; and `/form` at 436, 624 and 424. A document carries 15,565 bytes of sheet
  (`/` 112,857), which a later page under the option does not (`/` 97,292). `FirstPaintTests` fails when a page's first
  paint waits for a resource its document does not carry, in both modes. Proposed and archived through OpenSpec
  (`openspec/specs/served-document`).
- **2026-12-12 · The Icons page drops the provider it once had, and the vocabulary allowance for it goes too**: a Task
  under #160 ([#2305](https://github.com/eQuantic/equantic-ui/issues/2305)). The documentation site removed the history
  a release left in 26 guide pages, and the Icons paragraph on `IIconProvider` in `eQuantic.UI.Core` stayed, because
  `WikiVocabularyTests` excused the word for it. The allowance and the paragraph leave together, the paragraph's last
  sentence staying as the present fact it states, in the five languages. Proposed and archived through OpenSpec.
- **2026-12-12 · The benchmark's report is written for a program to read, and the site's page is built from it**: a User
  Story under #2194 ([#2274](https://github.com/eQuantic/equantic-ui/issues/2274)). The harness's report writer writes
  `benchmarks/REPORT.json` wherever it writes `REPORT.md` (a run's own folder, the published report, and the pending
  file before any run): the run, the main profile and every table of the report, each number with its raw value, its
  unit and its state, `pending`, `missing`, `failed` with the count of failed loads, or `measured`, the four things the
  Markdown's cells say. The pending file is committed, and a test fails when it is not the writer's output. The site's
  `/benchmarks` page (eQuantic/equantic-ui-web) reads it when it builds, from `main`, and fails its build when it
  cannot. Proposed and archived through OpenSpec (`openspec/specs/benchmarks`).
- **2026-12-12 · The repository says how it is governed**: a Task under #1414
  ([#2308](https://github.com/eQuantic/equantic-ui/issues/2308)). `GOVERNANCE.md` states who decides and how, how the
  code is written (AI coding agents under the maintainer's direction, by the rules in `CLAUDE.md` and `AGENTS.md`),
  how releases are published (trusted publishing, no stored key), what sponsorship buys and does not, and what
  happens if the maintainer stops. `SECURITY.md` names the supported versions without quoting one that goes stale.
- **2026-12-12 · The repository shows a Sponsor button**: a Task under #1353
  ([#2304](https://github.com/eQuantic/equantic-ui/issues/2304)). `.github/FUNDING.yml` names the maintainer's GitHub
  Sponsors account, so the repository's header offers a Sponsor button once the repository's Sponsorships feature is
  on and the profile is approved.
- **2026-12-13 · An anchored panel takes its own press, and the formula bar's hint survives only a pointing press**: a Bug under #2069 ([#2322](https://github.com/eQuantic/equantic-ui/issues/2322)), found by the second review round of #2320 after it merged. On Photon an open `Anchored` panel's own pressables, fields, links, code surfaces and sheets take their press and their pointer, with or without a dismiss scrim and in a panel inside a panel, while what the panel stands over takes neither and a press on its padding is the panel's, as on the web, where the panel is an element above its scrim: #2320's first round had made the padding the panel's and counted only a pressable as its own, so a popover's field and link stopped answering. The formula bar's argument hint closes on every blur of its field, as the cell's does, and only the press on the grid that took the keyboard from the bar and points into the call brings it back, on both targets, while on the web a press on a panel's padding or a hint's text moves no keyboard, as on Photon. On the web the dashes of a pointed range follow the window when the grid is resized. Gestures, pointer listeners, canvases and hover under a panel still reach what lies under it on Photon (#2321). Proposed and archived through OpenSpec (`openspec/specs/anchored-panels`, `openspec/specs/spreadsheet-formulas`).
- **2026-12-13 · The working agreement's guards hold for every name, every login and every retry**: a
  Bug under #160 ([#2325](https://github.com/eQuantic/equantic-ui/issues/2325)). The commit guard now
  refuses an assistant's co-authorship line whose name holds an n, which `[^\n]` in a POSIX bracket
  let through; the owner's approvals compare whole logins and pin the head they checked; and
  `new-issue.py` asks for an issue once, so a timed-out request cannot make two. Found by the
  secondary review of eQuantic/equantic-os#25, which ported these guards from here.
- **2026-12-14 · A face's check completes its request.** A page the browser builds asks for every file of a family it
  declares with a `HEAD`, and judged each answer by its status, leaving it unread. Chromium cancels a request whose
  answer is left unread and reports it `net::ERR_ABORTED`, on a page that never left, so DevTools showed a cancelled
  request for every face such a page declared, and `every-route.spec.ts` failed on main on `/sheet-goldens` reached by
  a link. The runtime now reads every answer to its end, empty as it is, before it judges the file, and the spec's
  watcher still forgives an aborted request only for the event streams
  ([#2385](https://github.com/eQuantic/equantic-ui/issues/2385)).
- **2026-12-14 · The CSP e2e loads the first page in every culture the app serves.** #2346 reported six inline-style
  refusals on the dashboard's first load in pt-BR, which reproduced neither on main nor on the branch they were seen on,
  and the guard that should have settled it loaded the default culture only. `content-security.spec.ts` now reads the
  cultures from the dashboard's own switcher (en, pt-BR, es, ar), loads `/` in each through the cookie the switcher
  writes and through the URL's `?culture=`, checks the culture each was served in, counts what the switch itself raises
  against the culture it switched to, and fails on any violation. With `style-src-attr` dropped from the policy it fails
  in all four cultures by both carriers, six refused styles a page, the six of the report
  ([#2356](https://github.com/eQuantic/equantic-ui/issues/2356)).
- **2026-12-14 · The preloads e2e counts only the page's modules.** Since #2352 the head links a named culture's format
  data as a deferred classic script of the shell's, `/_equantic/shell/culture.<name>.<hash>.js`, which the
  `served-document` spec makes classic by design, and `document-preloads.spec.ts` took every `.js` under `/_equantic/`
  for a module of the page's graph, so it failed on main expecting a `modulepreload` for it. A script a classic
  `<script src>` of the shell's fetched is now set apart from the modules, by the element and not by the extension,
  while any other classic script under `/_equantic/` stays among them, and the case runs asked in en-US and in pt-BR,
  checking every shell script is deferred and the culture's is fetched once and named by no link. A chunk of the graph fetched with no link naming it still fails the case in both cultures
  ([#2391](https://github.com/eQuantic/equantic-ui/issues/2391)).
- **2026-12-14 · A named culture's format data is a file the shell links**: a Task under #2328
  ([#2292](https://github.com/eQuantic/equantic-ui/issues/2292)). A page in a named culture wrote that culture's
  `NumberFormatInfo` and `DateTimeFormatInfo` into every document, uncompressed. It is now
  `/_equantic/shell/culture.<name>.<hash>.js`, a deferred script in the head, fetched beside the modules and run before
  the boot module, answered `immutable` and compressed like the theme's data, whose script moves to the head beside it.
  Any instance of an app answers any culture's address, and one whose ICU data gives another hash answers its own file
  for the culture, never kept. The
  dashboard's documents, asked in English, are 1,874 bytes lighter each, and a page in pt-BR about 2 KB, the size of its
  file (2,042 bytes).
- **2026-12-14 · A feature is designed after reading how Flutter, Blazor and MAUI built it**: a Task under #1414
  ([#2334](https://github.com/eQuantic/equantic-ui/issues/2334)). `docs/PRIOR-ART.md` lists, area by area, the
  documentation and the source files of Flutter, Blazor and .NET MAUI, and of .NET's runtime and compiler for the
  semantics eqc reproduces, 138 links checked on the day. `docs/PRINCIPLES.md` §6 gains its second half. A feature's
  OpenSpec design opens with a Prior art section (what each project does, why, and what this design does better or
  differently), and carries a design.md for that. `CLAUDE.md`, the architect agent and the review instructions say
  the same, and say that the idea is taken, never the code.
- **2026-12-14 · A floating header is fixed to the window on Photon**: a Bug under #2069
  ([#2161](https://github.com/eQuantic/equantic-ui/issues/2161)). The web lowers a floating `Pinned` as
  `position: fixed` at its offset, across the window, out of the flow. Photon laid it out in its column, a gap below
  it, and pinned it like a sticky header once the rows scrolled past. It is now laid out against the window and placed
  there once every ancestor is placed, a line gives it no room and no gap, and it is painted at the end of its layer,
  above the whole page, where no scroller it is written in clips it, keeping its place in the document for Tab. Measured in Chrome and on Photon with one tree: the header at 8 across
  the window, the rows at 0 and 70, scrolled or not. Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
- **2026-12-14 · A place opens in the person's map**: `IMaps` opens the person's map searching for a text or on a
  labelled point, and every Photon shell registers it. Each shell composes its system's link: `bingmaps:` on Windows,
  `geo:` on Android, `maps.apple.com` on macOS and iOS. Windows and Android fall back to a map's web page where no map app
  claims the link, and the app's `OpenUrlPolicy` is not asked, since the shell composed the link. A shell's door to its
  system is now `SystemLinks`, shared by `UrlLauncher` and `MapLauncher`. Windows asks for an app id as well as a
  command, so a scheme an app from the Store claims (Maps, the new Outlook) is seen. An Android app always lists `geo` in
  its `queries`, and the server's render and the browser register an unavailable `IMaps`, so a page that takes one
  constructs on the web. Windows opened the Maps app, and the Android emulator handed Google Maps the exact `geo:` link. The iOS
  simulator and the Mac stay on [#916](https://github.com/eQuantic/equantic-ui/issues/916). Proposed and archived
  through OpenSpec (`openspec/specs/opening-links`).
- **2026-12-14 · A second AddUI leaves the authorization result handler resolvable**: a Bug under #2069
  ([#2383](https://github.com/eQuantic/equantic-ui/issues/2383)). An app that called `AddUI` twice could not resolve
  `IAuthorizationMiddlewareResultHandler`: the resolution never returned, with or without a handler of the app's. The
  second call took the handler that answers a refused client navigation for the app's, moved it under the key it
  resolves the app's by, and it resolved itself. `Decorate` now leaves that handler in place when it is still the last
  one registered, and each decoration moves the handler it wraps under a key of its own, so a decorator the app put over
  the SDK's handler between the calls is wrapped without the SDK's handler ever resolving it. `AddUITwiceResultHandlerTests`
  resolves the handler on a thread of its own within ten seconds, with no handler of the app's, with one before, between
  and after the calls, and with a decorator of the app's between them: on main the wrapped cases time out. Found by the
  architecture review's probe (#2354). `AddUI` safe to call twice everywhere is #2366.
- **2026-12-14 · Flutter's answer comes first in a feature's prior art**: a Task under #1414
  ([#2343](https://github.com/eQuantic/equantic-ui/issues/2343)). A feature's design reads Flutter first, and its answer
  weighs most; Blazor and .NET MAUI are read after it, Blazor mostly for what is the web's or .NET's own and MAUI for
  the platform bridge. `docs/PRIOR-ART.md`, `docs/PRINCIPLES.md` §6, `CLAUDE.md`, the OpenSpec design rule, the
  architect agent and the review instructions say that order.
- **2026-12-14 · A text, an image and the status components take every knob through their factory.** `Text`'s
  italic, semantics exclusion, runs, gradient and transition, `Image`'s dark artwork, radius, focal point and zoom,
  `Avatar`'s photo and presence, `Badge`'s neutral, dot and ring looks, `EmptyState`'s actions, `Markdown`'s style and
  `PageIndicator`'s variant are constructor parameters after the ones each had, and the factories mirror them, so a
  screen writes `Text(content, italic: true)` and never an initializer. The properties are read-only, an image checks
  its focal point and its zoom where it is built, every call site in the tree passes the knobs by name, the
  vocabulary's `Text` and `Image` take them in the C# order, and the 18 lines leave `factory-knobs.baseline.txt`.
  Nothing draws differently: the parity fixture and the variant matrix did not move
  ([#2147](https://github.com/eQuantic/equantic-ui/issues/2147)).
- **2026-12-14 · The architecture review is a project skill, with two instruments, revised by its trial round**: a Task
  under #2353 ([#2355](https://github.com/eQuantic/equantic-ui/issues/2355)). Before 1.0 is tagged, the SDK's developer
  surface is reviewed end to end in one pass, once every delivery that shapes a contract is on `main` (#2354). The
  procedure is `.claude/skills/architecture-review/SKILL.md`, so the same review runs again before each major instead
  of being rebuilt from memory. It takes the version and the feature issue as arguments, builds through the host's
  lock, reads the `PublicAPI` files in a stated order, bounds the wiki to the pages its sidebar lists for app authors,
  and asks twelve questions, the surface class first. Its report gives each finding its evidence, prior art, lane,
  points and state, and passes the docs guards. A trial round may run early when the maintainer asks, filing nothing.
  The 1.0 review's trial round ran it early, and what it found wrong is fixed here. `scripts/surface-inventory.cs`
  reads the built contract assemblies, every project found by its file and its assembly's real name, so the three Font
  Awesome packs are no longer skipped. It lists 67 classes and records open with nothing to override, where it listed
  63, since a record's copy constructor no longer reads as an extension point. It sets apart the eight types that a
  `private protected` constructor closes to an app, which it listed as open. It also lists the extension points, the
  setters, the static state, the async members without a `CancellationToken`, the tuples, the extension methods, and
  the types no sample, template or wiki page names, and it writes its reading to a file the review commits.
  `scripts/registration-probe.cs` calls every `IServiceCollection` extension of the contract assemblies once and
  twice, with a timeout on every resolution. Against the trial's Release build it reproduces, in
  about twenty seconds, the resolution of the authorization result handler that never returns after a second `AddUI`.
  `docs/PRIOR-ART.md` gains the upstream files the review reads, by its question. The working agreement's spec
  (`openspec/specs/working-agreement`) now says that a release starting a stable major line is preceded by the review,
  with every contract finding filed before the tag.
- **2026-12-14 · The runtime's twins' maps are a build output, no longer committed**: a Bug under #2069
  ([#2164](https://github.com/eQuantic/equantic-ui/issues/2164)). The 508 maps committed beside the twins held their
  mappings on one line each, so any two pull requests that moved a line of the same C# conflicted on its map: four of
  the five pull requests that went DIRTY on 2026-12-09 conflicted on `UI.ts.map` alone, and since the factories were
  split one per module (#2242), two pull requests touching `UI.cs` conflicted across about a hundred `UI$*.ts.map`. The runtime's project now
  writes them into its `obj` with `eqc twin-maps`, through `RuntimeTwins`, the one place the twins' sources and
  compiler settings live, which the twins' test goes through too, and the Server builds the runtime's set with
  them there. Measured: the 508 maps the build writes are main's committed ones byte for byte, and the Server built
  from main and from the change serves the same set, every file and map. `NoSourceMapIsCommitted` fails
  when a source map is committed again. Proposed and archived through OpenSpec, with no requirement of the product
  moving.
- **2026-12-14 · What the runtime's core is made of, measured**: a Task under #2328
  ([#2297](https://github.com/eQuantic/equantic-ui/issues/2297)). `scripts/runtime-core-split.cs` splits the core every
  page downloads by area, from the set's metafile and source maps, with each area's raw bytes and its marginal saving at
  Brotli 11 and gzip 9. The core is 579,133 bytes raw. The Server sends it at 207,876 bytes, compressed at Brotli's
  fastest level, where Brotli 11 gives 156,623. The .NET semantics are 41.1% of its module bytes. Four cuts are filed
  with their measured savings: #2338 (the set precompressed at Brotli 11), #2339 (a page imports the .NET semantics it
  uses), #2340 (device realizations leave the core) and #2341 (no table viewport for a page with no table).
- **2026-12-14 · A Photon app on Windows creates and signs with a passkey**: `WindowsPasskeys` realizes `IPasskeys`
  over `webauthn.dll`, with its header transcribed in one place, and the relying party's JSON is read and written as a
  browser does, its origin `https://` and the relying party's id. Calls against the real API show it available,
  refusing bad options before any prompt, and cancelling an open prompt through the token. A cancelled token answers
  the caller at once, because a suite once waited eight hours on a cancellation the system logged and never ended,
  and the prompt is never owned by the desktop or the shell's window, over which the cancellation is ignored. A
  shifted structure crashes the call, so the passing tests hold the header's layout. A person created a passkey at Windows Hello and
  signed with it, and the signature verified with the key the creation returned. The relying party id an app's
  options leave out stays on [#1020](https://github.com/eQuantic/equantic-ui/issues/1020). Proposed and archived through OpenSpec
  (`openspec/specs/device-passkeys`).
- **2026-12-15 · A canvas sized in numbers holds its size in the browser.** `/layout` hydrated with four differences
  from the server's markup once #2358 put `SweepRing` on it, and the value that animates caused none of them: all four
  were the ring's `<svg>`. C#'s `Canvas(draw, width: 96, height: 96)` crosses with its float to `SizeValue` conversion
  passed through, and the runtime's `Canvas` twin, alone among the node twins, held the number rather than normalizing
  it through `SizeValue.from`, so the browser built a canvas of 96 as one that fills, with no `viewBox` and nothing
  drawn, where the server had drawn the picture. The twin now normalizes it, from its constructor and from its
  initializer alike, and `every-route.spec.ts` passes on every route ([#2407](https://github.com/eQuantic/equantic-ui/issues/2407)).
- **2026-12-15 · A password's field is a secure text field on the Mac.** VoiceOver on the Mac read a password's field
  as an ordinary `AXTextField` and echoed what was typed into it. Its element now carries AppKit's `AXSecureTextField`
  subrole, the one `NSSecureTextField` and WebKit's `type="password"` carry, which AppKit describes as "secure text
  field", and a field whose dots are shown loses it as the same element. iOS stays fenced: UIKit has no public trait for
  a secure field, and its `secureTextEntry` is read from a text input, which Photon's element is not, so VoiceOver there
  reads the field's dots and never its secret, until #2419 makes the element a text input as Flutter's is
  ([#2256](https://github.com/eQuantic/equantic-ui/issues/2256)).
- **2026-12-15 · The culture file tests ask for .NET's cultures, not the account's.** Two tests of #2292 failed on a
  Windows account in pt-BR: ASP.NET builds a request's culture with the account's overrides by default, and there the
  request's pt-BR took Windows' own data for it, which differs from .NET's (two decimal digits rather than three, no
  AM/PM designators, another long date pattern), so the page wrote its format into the document, as designed for a
  culture changed from .NET's. The file the server serves was .NET's all along. The tests' host now asks for the
  cultures without the overrides, so the suite holds on any machine; whether the SDK should default to that is #2398
  ([#2386](https://github.com/eQuantic/equantic-ui/issues/2386)).
- **2026-12-15 · The goldens step bounds every wait on Chrome.** The `samples` job's cross-target goldens step takes
  17 to 29 seconds on the macOS runner, and a merge group's runner sat in it 46 minutes until GitHub lost it with no
  log, so the group was built again. The step had no limit of its own, and the script waited on the browser with no
  bound or no name: the DevTools socket's connection and each send forever, an unanswered command for a minute and then
  "The operation has timed out.". The step now stops at 10 minutes, and every wait the script makes on Chrome and the
  dashboard fails at its bound naming itself, inside a run limit of 5 minutes; a socket that closes fails what waits on
  it at once. Each picture is written as it is taken, and the step after it keeps them on any failure. What starved the
  runner is #2412's question, for the next log ([#2402](https://github.com/eQuantic/equantic-ui/issues/2402)).
- **2026-12-15 · A build that changes nothing leaves the served runtime's files as they were**: eqc's `runtime-set`
  emptied the Server's `wwwroot/runtime` and wrote every file again, on every build of the Server, hot reload's start
  included, since its compiler asks MSBuild for eqc's arguments. The bytes were the same but for the bundler's
  metafile, yet each of the 622 files was deleted and created again, and dotnet watch, watching the Server's project in
  the source tree, read files deleted and added, reloaded the projects, and hot reload degraded after it: pages
  mounted, eqc loaded cold. The set is built whole in the scratch folder now and written into the served one file by
  file, a file of the same bytes left as it was, and the metafile is written with its members in order, so the same
  set writes the same metafile. `RuntimeSetIsWrittenInPlaceTests` builds the set twice into one folder, and holds the
  served metafile to what bun wrote, with every object's members in order of their names.
  [#2416](https://github.com/eQuantic/equantic-ui/issues/2416)
- **2026-12-15 · A name read from content takes the name a part's author gave it**: a control with no label of its
  own, and a dialog's title and description parts, are named by the words they hold, and both readers this repository
  checks against read only text there ([#2096](https://github.com/eQuantic/equantic-ui/issues/2096)). A button holding
  a labelled icon was nameless and one holding a named part read the text the part hides, on Photon and in the web
  harness alike, so the parity suites passed over it; Photon alone misread a dialog named by such a part, and let a
  text a reader passes over into a button's name, which the issue took as already right on both targets. Photon's
  `TextWithin` and the harness's `TextOf` now take a labelled `Icon`, `Image`, `Vector` or `Drawing` and a named
  `Semantics` or `Group` by their name and nothing they hold, as a browser takes a child's `aria-label` or an image's `alt`, and
  Photon leaves out what an `ExcludeSemantics` hides. Proposed and archived through OpenSpec
  (`openspec/specs/screen-reader-parity`).
- **2026-12-15 · On Photon, a dialog opened from the keyboard is held to focusing its safe action**: #2104's work saw a
  copy of the dialog leave the keyboard nowhere when it opened ([#2099](https://github.com/eQuantic/equantic-ui/issues/2099)).
  Measured on the real `Dialog` through `PhotonHost`, opened with Enter from the page's button: main focuses the `Ghost`
  action it marks, and Enter on reflex keeps, with the safe action first or last, and so does the commit before #2104.
  The host has done it since #1813 moved the focus into a layer that opens. New cases hold it on the component itself:
  they fail when the host lets the first stop win over the marker, the safe action last, and when nothing moves the
  focus into the layer.
- **2026-12-15 · A drag never stops at the screen's edge**: a User Story under #1660, in the 3D epic #1624
  ([#1664](https://github.com/eQuantic/equantic-ui/issues/1664)). `Listener(child, holdsPointer: true)` holds a
  mouse press on it once the press travels past `Touch.PressCancelSlop`, until it ends: the cursor hides, the moves
  keep coming past the screen's edge, and the cursor shows again where the hold began. Every `PointerEvent` carries
  Flutter's `Delta`, and Escape, or the system taking the pointer away, ends the hold as a cancel for the listeners.
  The browser holds it through its pointer lock, read once per event for the listeners and the gesture arena. Windows
  parks the hidden cursor at the window's centre and warps it back after each move, and macOS detaches the cursor from
  the mouse. On a real Windows window driven by the system's mouse, a drag past the left edge of every screen reported
  its whole travel, and the cursor came back within 2 px of where the hold began. Without the hold, the same drag
  stopped at x = 0. The served runtime grew by 6 bytes.
- **2026-12-15 · What an open panel stands over takes nothing that starts on it**: #2323 made a press inside an open
  anchored panel the panel's for the controls a press lands on, and Photon still armed or told the rest under the point:
  a finger on the formula bar's hint panned the grid, a long press or a secondary click on a menu's padding opened the
  page's menu, and a drag on a popover's padding carried the item under it
  ([#2321](https://github.com/eQuantic/equantic-ui/issues/2321)). Measured on main, one case per kind under a filled
  panel and a clear one, 14 of 20 reached the page. The panel's layer now counts every region kind a pointer is asked
  about, and every lookup asks the same question through `Covers`: a canvas, a listener, a detector, a drag surface, a
  scroll, a table, a sortable item, a drop zone, a context target, a tap and a hover of the page take no part where a
  panel stands. On the web the panel's element answers the listener rule over its whole box, which it did before only
  through its own `overflow-y: auto`. Proposed and archived through OpenSpec (`openspec/specs/anchored-panels`).
- **2026-12-15 · On Windows, a press ends whatever takes the mouse from it**: the window captures the mouse when the
  left button goes down, and handled `WM_CAPTURECHANGED` only for a held drag (#2399) and `WM_CANCELMODE` not at all,
  so any other press whose capture something else took (Alt+Tab, a system dialog, another window) heard no up and no
  cancel and stayed held until the next down ([#2428](https://github.com/eQuantic/equantic-ui/issues/2428)).
  Reproduced on the Windows runner with the real window first, then fixed: the shell tells the host a cancel, as the
  other shells do when their platform takes a touch away, and a release ends its press before the window gives the
  capture up itself, so its own `ReleaseCapture` never turns a release into a cancel. The held drag's own handler is
  folded into the same one, which ends its hold with the press. Proposed and archived through OpenSpec
  (`openspec/specs/raw-pointer`).
- **2026-12-15 · The Mac's real-window test keeps its window in view, and unhides the app once it is hidden**: a Bug
  under #2069 ([#2410](https://github.com/eQuantic/equantic-ui/issues/2410)). `MacRealWindowLifecycleTests` failed a
  queue group that could not have caused it, and twice before on GitHub runners, each time with nothing heard after
  "step: unhide". Reproduced here with a run that now writes what AppKit holds when it hears nothing for ten seconds:
  the app unhidden and not active, its window in view under another application's window, so occluded, which the
  shell rightly reads as out of view, and the run waited for its deadline with nothing left to hear. The window the
  test drives now floats above every application's normal windows from the run's first turn, so it stays in view
  behind the application put in front, which is what the case asserts. And the unhide waits for the application's
  own hide notification, on the main thread's next turn: told Hidden before the hide was done, as an occlusion can
  tell it, the old program lost its unhide, left the app hidden and never ended, given 120 s as well as 60. A case
  drives that order on every run.
- **2026-12-15 · On Photon, a text under a scale is as sharp as the text set at that size**: a text's raster was made at
  the device scale and sampled `Nearest`, so a scale around it magnified the texels, and a collapsing header's title at
  its expanded scale of 1.5 was drawn with stepped edges ([#2342](https://github.com/eQuantic/equantic-ui/issues/2342)).
  Measured against the same words set at the scaled size, the scaled ones differed by a mean of about 20 of 255 on Metal
  and on the Reference backend. A text and a rich text's runs are now rasterized at the scale they are drawn at, as Skia
  and the browser rasterize a glyph, snapped to a 32nd and capped at four times the device scale, and the two pictures
  are the same. An icon and a field's text under a scale are
  [#2430](https://github.com/eQuantic/equantic-ui/issues/2430). Proposed and archived through OpenSpec
  (`openspec/specs/transformed-surfaces`).
- **2026-12-15 · On Photon, a press that goes down while another is followed ends that one with a cancel**: the host
  follows one press, and `HearDown` began by forgetting the one it was following, so its listeners heard no up and no
  cancel and stayed in the state their down left them in, a dial still dragging
  ([#2427](https://github.com/eQuantic/equantic-ui/issues/2427)). The followed press is now cancelled where it was
  last before the new one is heard, as the gesture router already ends a pointer that goes down again. Whether Photon
  should follow more than one pointer, as Flutter and the web do, stays a decision of its own. Proposed and archived
  through OpenSpec (`openspec/specs/raw-pointer`).
- **2026-12-15 · The Mac wheel's tests state the event they read**: `MacWheelTests` once read a three-line notch that
  moved nothing, in one full suite on a loaded Mac ([#2167](https://github.com/eQuantic/equantic-ui/issues/2167)). Quartz
  computes a scroll event's line and point deltas from the window server's state as it makes the event, and AppKit
  reads a wheel's travel from those fields alone: written to zero, they read as the same notch of `-0` the suite met,
  and nothing else changes what AppKit reads. So each case now writes into the event the deltas it means, reads them
  back before AppKit does, and a new case has Quartz make a notch with no lines and still reads three. The reader was
  left as it is: it reads `scrollingDeltaY`, as Flutter's macOS embedder does, and a notch whose event carries no lines
  moves nothing anywhere. The Mac tests ran 15 times beside eight busy processes without a failure.
- **2026-12-15 · dotnet watch survives a sample's first save, and the edit-to-view measure says how far a save got**:
  every project that declares its API carried `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` twice as additional
  files, from `Directory.Build.targets` and from the PublicApiAnalyzers package's own targets. A build never minded.
  Once a hot-reload rebuild wrote into a project dotnet watch watches, it reloaded the projects, Roslyn's
  GeneratorDriver threw "Cannot find the old value" on the duplicate, and dotnet watch and the app ended on the first
  save: the queue's edit-to-view step then waited 300 seconds, measured one edit of four and failed its group. The
  files are added once, RS0016 and RS0017 still fire, and `AdditionalFilesTests` fails on a project that carries a file
  twice. The measure names a dotnet watch that failed at once, waits for a save as long as its path moves, says where a
  save stopped, and makes once more a save whose path ended without the screen showing it. Measured on a Mac: four
  edits of four with the fix, twice, and the crash on every run without it.
  [#2403](https://github.com/eQuantic/equantic-ui/issues/2403)
- **2026-12-15 · Every twin is held to the size C# makes of a number**: eqc hands a twin the number a `SizeValue` or a
  `TileLength` converts from, and nothing held the twins to normalizing it until a canvas of 96 was built in the browser
  as one that fills ([#2407](https://github.com/eQuantic/equantic-ui/issues/2407)). `SizeSeamsTests` now derives, by
  reflection over the vocabulary, every constructor parameter and settable property a number crosses into this way, 25
  of them, and requires a case for each in `size-seams.spec.ts`, which builds the twin as eqc emits it and holds what it
  keeps to what C# made ([#2418](https://github.com/eQuantic/equantic-ui/issues/2418)). The derivation found a second
  twin: `BoxStyle` kept `MaxWidth` and `MaxHeight` as the number and read a zero as no cap, where C# makes a box zero
  wide and the server writes `max-width: 0`. Both are now Hug unless set, and a number is the fixed size C# made.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-vocabulary-values`).
- **2026-12-15 · The keyed-list guard counts the element engine's comparisons, on both engines**: a Bug under #2069
  ([#2072](https://github.com/eQuantic/equantic-ui/issues/2072)). #1505's guard against a keyed list replaced at n²
  cost timed its .NET half, the best of three replacements over the best of three builds under 20, and a ratio of two
  wall-clock times answers to the machine's load. The owner now counts every comparison it makes of an old node with a
  new one, `BuildOwner.Comparisons`, through the one method every match goes through. Both halves read it: 2,000 keyed
  members replaced, every key changed or every key kept with a member of another type, grow the count by at least 1,
  or 2,001 when the keys are kept, and never by more than 2,001. With #1505's walk put back, the count is 4,000,001 and
  4,002,001, and both halves fail. The transpiled half no longer replaces `Element.canUpdate` from its script. Proposed
  and archived through OpenSpec (`openspec/specs/element-tree`).
- **2026-12-15 · The release rules name the architecture review, and its two instruments share one library**: a Task
  under #2353 ([#2404](https://github.com/eQuantic/equantic-ui/issues/2404)) that carries the review round of #2393.
  Workflow step 5, alike in `CLAUDE.md` and `AGENTS.md`, and `CLAUDE.md`'s Version Management now say that a release
  opening a stable major line is preceded by the architecture review, run from its skill, and that its tag waits while
  a contract finding is open, and the working-agreement requirement names that text
  (`openspec/specs/working-agreement`). `scripts/surface-inventory.cs` and `scripts/registration-probe.cs` find the
  projects through one library, `scripts/instruments`, which reads a build as stale by what MSBuild says its project
  compiles, linked files included, and evaluates the projects a few at a time; `test-runtime` compiles both on a pull
  request's own run. The inventory counts an interface's implementers through their bases, with the interfaces that
  extend it apart, and counts a record's copy constructor as a way in: of the eight types it closes to an app on the
  1.0 trial's Release build, five are closed by their constructors and three records by a `private protected abstract`
  member. The probe counts its deadline from the projects found, a failure of its own still writes its report and
  removes its folder, and the deadline never removes the folder while a builder is being created on it.
- **2026-12-15 · Two wiki branches that each add an Upgrading entry under one release merge without a conflict**:
  the wiki's `.gitattributes` marks every copy of Upgrading `merge=union`, and the merge queue's checkout merges in
  git's `diff3` style, which keeps each entry whole where the default style shares the blank line two entries end
  with. Replayed over the wiki's history, a merge had conflicted on those pages 164 times, each page counted, 96 of
  them within one release, and there the union wrote what the person wrote 76 times. Every other union result is
  named by the new `WikiUpgradingPagesTests`, a heading or an opening line kept twice, or is text the person wrote
  while resolving.
  The wiki branches of #2347 and #2405, which conflicted, merge with both entries whole. An entry written under a
  release that ships without its pull request still stands in that release's section, union or not, which is
  [#2417](https://github.com/eQuantic/equantic-ui/issues/2417). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`), [#2401](https://github.com/eQuantic/equantic-ui/issues/2401).
- **2026-12-16 · A number set on a transpiled size holds the size .NET holds**: `SizeValue`'s and `TileLength`'s
  conversions from a number pass the number through, because the vocabulary's hand-written twins normalize it. Code eqc
  writes normalizes nothing: `Card.Width` held the bare number, and so did a local, a parameter, a returned value, an
  array element, a cast and a `foreach` variable in a page, whose `Kind` read nothing in the browser where .NET read
  `Fixed`. eqc now calls the conversion, `SizeValue.fromFloat`, wherever the value does not land in a member or a
  parameter of a type whose twin is written by hand, and a number handed straight to a node twin still crosses as the
  number it is. The conformance harness references the component library on both sides, as the SDK hands it to every
  app. `ASizeFromANumberConformanceTests` holds it, failing with main's eqc and with every runtime type passing it
  through. [#2425](https://github.com/eQuantic/equantic-ui/issues/2425)
- **2026-12-16 · eqc passes a read of a `static readonly` field where it is written**: a named call written out of its
  signature's order holds each argument that does something in a temporary so they run as written, and excused only a
  constant and a lambda. A read of a `static readonly` field of a type that shows no initialization joins them: a type
  of source whose statics the emitter keeps as plain fields (`TypeInitializer.Orders` is false), or a type read from
  an assembly that is `beforefieldinit` and whose static constructor only builds values, read from its IL. A type
  whose initializer runs at the first read keeps its temporary (the twin runs a non-constant initializer lazily at
  the first read, which .NET never does after an argument written later), and so does a read through a user-defined,
  tuple or explicit conversion, the one C# inserts at the parameter included, for a constant as for a field. Both sides
  executed in `WrittenArgumentOrderConformanceTests`. Slice 4 of
  [#2448](https://github.com/eQuantic/equantic-ui/issues/2448), so the spacing steps can become `static readonly`
  without growing a temporary in the twin of every out-of-order call that passes one,
  [#2470](https://github.com/eQuantic/equantic-ui/issues/2470). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
- **2026-12-16 · A pressable around one control is that control, and the dashboard is read by axe**: an axe pass over
  every route of the dashboard sample found 178 problems, and two of the SDK's on every page or grid
  ([#2319](https://github.com/eQuantic/equantic-ui/issues/2319)). A `Menu` wraps the icon button it opens from in a
  `Pressable`, and the web made that wrapper a button around the `<button>`, two controls nested on every page, while
  Photon and the web harness read one button with no name. A pressable whose content is one other pressable now lends it
  its name and its state on both producers and on Photon, and on the web a tooltip's description too, and keeps only
  the press, which the inner pressable's click reaches. A link or a drawing's input shape, whose keyboard would not, is
  lent nothing. The corner
  between a table's header bands, a header with nothing in it, is a cell that keeps its place. The pass runs as an e2e
  suite that holds each route to exactly the rules it still fails, each citing the issue that removes it: the rows axe
  does not see through `aria-owns` ([#2431](https://github.com/eQuantic/equantic-ui/issues/2431)), the landmarks the
  vocabulary lacks ([#2436](https://github.com/eQuantic/equantic-ui/issues/2436)), four of the SDK's rules (#2432 to
  #2435) and the sample's own ([#2437](https://github.com/eQuantic/equantic-ui/issues/2437)). Proposed and archived
  through OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-12-16 · A merge queue's run reads the wiki pages of the pull requests queued ahead of it**: `scripts/checkout-wiki.sh`
  read a group's pull requests from the commits between the event's base and head, and when an entry sits behind one
  the queue has not merged, that base is the other's queue commit. The pull request ahead was then in no list, since it
  was outside the range and still open, and #2422's run read the wiki without #2421's pages: five
  `WikiUpgradingPagesTests` failed and the queue dropped a sound pull request. The range now starts at the target
  branch's tip, so it holds every pull request ahead and then the group's own, in the queue's order, and the event's
  base is read by nothing. A case of the self-test fails on the script as it was and on a fix that reads every open
  pull request's branch. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`),
  [#2442](https://github.com/eQuantic/equantic-ui/issues/2442).
- **2026-12-16 · A theme states its spacing scale, and the targets can resolve a step against the nearest one.** `Space`
  is now a step of the theme's scale or a literal number, the ten `Space.S1` to `Space.S16` constants still carried
  beside it, so no screen moved by a pixel and nothing yet writes or measures a step: no member takes a `Space` until
  the next slice. `IAppTheme.Spacing` answers the 4dp grid by default, `PhotonTheme` and `MaterialTheme` state it, and
  `theme.With(spacing: SpaceScale.OnGrid(6))` gives a section another. The web declares the ten `--eq-space-*` at
  `:root` from the app theme and, where a `Theme`'s scale differs from the one in effect, again on its child's own
  element as atomic classes, in both producers and for a bridge drawn in a theme of its own; a browser reads them at
  each section of a served page. `TokenCss.Space` writes a step as `var(--eq-space-s4)`, Photon's measure and the email
  walk have the resolver that reads the theme in effect, and the client twins of the new types, their operators and
  their equality are executed against .NET. What each target draws with them comes with the members that take a
  `Space` ([#2448](https://github.com/eQuantic/equantic-ui/issues/2448)).
- **2026-12-16 · Every design system is planned before its code, starting with the values a theme holds**: epic
  [#1035](https://github.com/eQuantic/equantic-ui/issues/1035) gains its frame and the plan of its first feature,
  [#2450](https://github.com/eQuantic/equantic-ui/issues/2450), under `docs/design-systems/`. A design language is
  faithful to its author's specification, every claim about a system or a platform is read online and cited, and a
  gap of the SDK is closed by changing the SDK. The plan measures the start (no shell hands Photon the person's text
  size, three of four never read less motion, the web's spacing variables are read by nothing), lists sixteen gaps
  with the structural change that closes each, and slices the feature into eleven issues built on #2448's `Space`.
  The agent that writes each feature's plan is `.claude/agents/design-system-architect.md`
  ([#2483](https://github.com/eQuantic/equantic-ui/issues/2483)).
- **2026-12-16 · A draggable, an adjustable, a stepper and the pickers take every knob through their factory.**
  `Draggable`'s axis, limits, rest offset, move callback, normalized report and follow, `Adjustable`'s value, role,
  words, axis and label, `Stepper`'s range, step, size, disabled state, suffix and label, `Calendar`'s label, the
  disabled state of `DatePicker`, `DateTimePicker`, `TimePicker` and `Select` and the hidden title of `DatePicker`,
  `DateTimePicker` and `Select` are constructor parameters after the ones each had, and the factories mirror them, so
  a screen writes `Stepper(count, Set, min: 1, max: 9)` and never an initializer. The properties are read-only,
  `OnReleased` and `OnAdjust` included, no factory of the family sets anything but the node's key after `new`, every
  call site in the tree passes the knobs by name, the vocabulary's `Draggable` and `Adjustable` take them in the C#
  order, and the 20 lines leave `factory-knobs.baseline.txt`. Nothing draws differently: the parity fixture and the
  variant matrix did not move ([#2144](https://github.com/eQuantic/equantic-ui/issues/2144),
  [#2149](https://github.com/eQuantic/equantic-ui/issues/2149)).
- **2026-12-16 · Regex crosses with .NET's answers**: `System.Text.RegularExpressions` did not cross. The build refused
  most of it, four members passed it and failed in the browser, and the static `IsMatch` read its pattern as
  JavaScript reads one, although over 30 measured cases no setting of either engine agrees with the other. The runtime
  now reads a pattern with .NET's grammar, its errors .NET's at .NET's offsets, and writes a `RegExp` the browser runs
  as .NET would: the classes as code-unit sets written whole, Unicode as .NET's, the case folded as the culture folds
  it (measured equal over the BMP in the invariant culture, en-US and tr-TR), the anchors over the line feed alone, and
  the groups numbered as .NET numbers them. What the browser cannot match as .NET does is refused when the pattern is
  built, never matched differently. eqc maps `Regex`, `Match`, `Group` and their collections to the twin, which is an
  entry of the runtime's set of its own (`standalone-modules.ts`): about 10 KB gzip that only a page using a regex
  downloads, and a guard fails when the core reaches it. A seeded comparison of thousands of patterns over texts that
  tell the engines apart found where .NET's own two engines disagree, and the twin gives the documented answer there,
  and one of malformed patterns found that `[\w-.]` was refused and that .NET, reading a pattern twice, reports another
  error than the first one a reader meets. Neither held an atomic group in a lookbehind, which matched nothing: a
  run that puts every construct inside every other found it
  ([#1131](https://github.com/eQuantic/equantic-ui/issues/1131)). Proposed and archived through OpenSpec
  (`openspec/specs/runtime-regex`).
- **2026-12-16 · The Mac's real-window test says what covered its window, and why its run ended**: a Task under
  #2069 ([#2440](https://github.com/eQuantic/equantic-ui/issues/2440)), three diagnostics found by the review of
  #2439. A run that goes silent names the windows above its own on every layer under the menu bar's, each with its
  layer: the window floats on layer 3 since #2439, and the run read the normal layer alone, so a run covered again
  by another application's floating panel or a system alert would have printed "above: none". A case builds the
  windows the way Core Graphics describes them and asserts the panel is named and the menu bar is not. The line also
  says whether the screen is locked and whether the display sleeps: each covers every window and no window list
  names it, and a run on a locked Mac read "occlusion=8192 above: none". The blocks the run hands AppKit are kept
  in a collection any thread may add to, since the silence watcher adds from the thread pool while the main thread
  does, and an exception there would end the process. And each case asserts the window's level after its own
  checks, and every message carries the child's exit code and stderr, so a child that ended before its first step
  fails on that, not on a level it never printed.
- **2026-12-16 · What axe finds in the SDK's own controls**: four rules the dashboard's axe pass held against the SDK's
  own controls are gone, on the web and on Photon. A table's selection column named none of its checkboxes, which draw
  no words beside them: each is now named for what it selects, in the culture's words, and a `Checkbox` takes a `Label`
  as a `Switch` does ([#2432](https://github.com/eQuantic/equantic-ui/issues/2432)). A scroll view holding nothing that
  takes the keyboard could not be reached without a pointer: it is now a Tab stop that scrolls by the keys a focused
  scroller takes ([#2433](https://github.com/eQuantic/equantic-ui/issues/2433)). A fold drawn in a code diff's text was
  a Tab stop inside what a reader is told is not there: what a code surface draws now takes a press and no stop
  ([#2434](https://github.com/eQuantic/equantic-ui/issues/2434)). A word a code diff marks as changed kept its syntax
  colour on its wash, and read at 3.63:1: it is now drawn in the theme's primary text, on a wash weak enough that it
  reads at 4.5:1 in every theme ([#2435](https://github.com/eQuantic/equantic-ui/issues/2435)). Proposed and archived through OpenSpec
  (`openspec/specs/data-table`, `openspec/specs/scrolling`, `openspec/specs/code-diff`).
- **2026-12-17 · A component derives from an abstract component of its own**: a component over an abstract component of
  the app's or the library's own compiled and ran in .NET, and its twin broke twice. The derived component wrote
  `super()` whatever its `: base(controller)` handed, so the base never received the controller, and the abstract base
  was written as a concrete class with a `build` that threw, which `tsc` refused beside an abstract member (TS1244) and a
  subclass's `build` (TS2416). eqc now hands `super()` the base clause's arguments as the bound tree binds them, writes an
  abstract component as an abstract class and leaves its `Build` abstract. The spreadsheet's grid and bars now share
  `SheetView`, which holds the lifecycle each declared itself.
  [#2246](https://github.com/eQuantic/equantic-ui/issues/2246)
- **2026-12-17 · Two builds write the runtime's set one at a time**: two builds of the Server from one checkout in
  different configurations, `dotnet watch` rebuilding Debug beside `dotnet test -c Release`, shared the runtime set's
  scratch folder and its served one. Each run deleted the scratch folder the other's bun was still reading, and both
  wrote the one served folder, so one failed with bun refusing the set. `eqc runtime-set` now holds each folder it
  writes for its whole run, through a lock file opened with no sharing, which the system releases when the process ends.
  A second build waits, then finds the set in place. Debug's eqc and Release's write the same 662 files, byte for byte,
  so one served folder serves both. A build that cannot hold a folder within ten minutes fails, naming the folder and its
  holder. `TwoBuildsOfTheRuntimeSetTests` holds it, failing with no lock and with the scratch folder held alone.
  [#2473](https://github.com/eQuantic/equantic-ui/issues/2473)
- **2026-12-17 · A canvas hears a press that ends without its up as a cancel**: a Bug under #2498
  ([#2491](https://github.com/eQuantic/equantic-ui/issues/2491)), found while fixing #2447. `Canvas` had nothing for a
  press that ends with no up: the system taking the pointer away, a second press while the first was still followed, the
  browser turning a touch into a scroll. Since #2502 Photon let the canvas go silently, and the web's lowering had no
  `pointercancel` handler, so an app's drag drawn on a canvas stayed open. `Canvas.OnPointerCancel`, Flutter's
  `Listener.onPointerCancel`, is now called once in place of the up: on Photon where a press it follows ends without its
  up, a shell's cancel (both desktop shells' lost capture) and a second press, and on the web on the browser's
  `pointercancel`. No up follows it, and a canvas that hears only the cancel takes the press. Without the host's call
  three Photon tests fail, without the region the cancel-only one, and without the web's listener two specs. Proposed
  and archived through OpenSpec (`openspec/specs/raw-pointer`).
- **2026-12-17 · On the web, a canvas whose press loses its capture hears a cancel**: a Bug under #2498
  ([#2515](https://github.com/eQuantic/equantic-ui/issues/2515)), found in #2514's review. A canvas captures the pointer
  at its press, and a press can lose that capture before its up: to another capture, or to the canvas's element leaving
  the page, when the browser fires `lostpointercapture` at the document. The up then never reached it, and nothing
  listened, so a drag drawn on the canvas stayed open. The web's canvas now follows its press by pointer and ends it at
  its up, its cancel, or its capture lost first, which calls `OnPointerCancel` once, through its own listener or the
  document's. A canvas hears an up or a cancel only for a press it took and has not seen end, as on Photon, so a canvas
  inside a table, whose viewport takes the capture and releases it, hears no second cancel, and a second press of the
  same pointer ends the press still followed. Without the change a capture lost before the up, an element that leaves
  the page and a neighbour's up each fail their spec; the captures lost after an up or a cancel stay no second end.
  Proposed and archived through OpenSpec (`openspec/specs/raw-pointer`).
- **2026-12-17 · A carried item keeps the keyboard however the app builds it again**: a drop zone reports every place
  its keyboard's carry reaches, and the dashboard's week draws where the item would land before the items of the day,
  so each report built every item one place further along. On the web the element that held the keyboard was replaced
  and the focus fell to the page as soon as the carry started, so Tab after the carry began from the top of the page;
  on Photon, which knows an element by its place, the focus fell after Space and stood on another item after Escape
  ([#2123](https://github.com/eQuantic/equantic-ui/issues/2123)). The carried item is now followed after the write of
  each report and of the cancel, as a focus node's request is applied after the write that follows it (#2392), on
  Photon in the frame after each key; and Tab moves on from the item once the cancel's rebuild is written. Proposed and
  archived through OpenSpec (`openspec/specs/drop-zones`).
- **2026-12-17 · On Photon, a press that ends without its up ends what it armed**: #2427 made a press that goes down
  while another is followed end that one's listeners, and the host still kept what the followed press armed. Its canvas
  took the next press's moves and its up wherever they landed, so the control that press went down on was never
  pressed; its table's scroll was dropped without a cancel; and a shell's cancel never let the canvas go
  ([#2447](https://github.com/eQuantic/equantic-ui/issues/2447)). The host now ends both, on a new press and on a
  shell's cancel: the canvas hears nothing more of the press, as the web's canvas hears nothing of a pointer the browser
  cancels, and the table's scroll hears its cancel. A cancel the canvas hears itself is #2491. Proposed and archived through
  OpenSpec (`openspec/specs/raw-pointer`).
- **2026-12-17 · An unboxing to the wrong type throws in the browser, as in .NET**: a Bug under #2069
  ([#2488](https://github.com/eQuantic/equantic-ui/issues/2488)), found by the session proving #2470. The twin's
  `$eq.unbox` asked only a box, so a value outside one passed as it was: `(int)o` over a string carried the string
  on, and `Calls.Pair(b: (int)o, a: Seq.Int(1))` ran `Seq.Int(1)` where .NET threw first. A value outside a box is
  now checked by what it shows: an integer by its kind, its fraction and its range, a real as a number, a decimal,
  a char as one code unit, a bool, an enum over its underlying type, and a struct or a record struct of the app's
  through `$eq.unboxTo`, by its twin's class. A nullable target lets null through. What the browser holds alike
  still passes, as the wiki states: an int and a double of one value are one number. Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-expressions`).
- **2026-12-17 · The sheet's perf gates count what a key, a character and a step change, on both engines**: a Bug
  under #2498 ([#2510](https://github.com/eQuantic/equantic-ui/issues/2510)). After #2508 counted the summary, the
  spreadsheet's other gates still bound wall-clock time: on the web a keystroke and a character under 150 ms and a
  scroll step under 5 ms, on Photon the fastest of forty under 60 and 12 ms. The clocks are gone, and what they caught
  is counted. The web's half reads the page's own record of its mutations: forty keys, forty characters and two hundred
  steps keep every cell they built, add and remove no node, and write fewer attributes and texts each than the window
  holds cells. Photon's half keeps the cells in the window and the layout nodes a frame walks, and holds what each
  frame measures to the texts it shows: a step at most once each, a key or a character, which builds the sheet again,
  at most twice and as much as the one before. Both halves count the questions each frame asks the sheet's own spans,
  `SheetSpans.Asked`, and hold them under 10,000 with the window ninety thousand rows down, where a step, a key and a
  character ask a few thousand. With the first row found by a walk from row 0, they ask 270,058 to 1,896,452 and all
  six fail; with every text measured twice, every cell written, every cell keyed anew or forty rows and columns past
  the window, the case that guards it fails. A test decides on what happened, never on the clock (#2085).
- **2026-12-17 · The sheet summary's guards count the cells it reads, on both engines**: a Bug under #2498
  ([#2508](https://github.com/eQuantic/equantic-ui/issues/2508)). The guards of the status bar's summary timed it
  with a `Stopwatch`, and the read a key that moves nothing answers from the cache took 7.691 ms against a 5 ms bound
  on a shared Linux runner, which ejected an unrelated pull request from the merge queue. The controller now counts the
  cells the summary reads, `SheetController.SummaryReads`, and both halves read it: a whole sheet selected over 100,000
  cells in use reads 100,000 and a key that moves nothing reads none, and fifty moves of a drag read the 5,175 cells
  their ranges cover. Without the cache both halves read 200,000; with the summary walking whatever the ranges cover
  the whole sheet reads 104,857,600, and with it reading the cells in use whatever they cover the drag reads
  50,000,000. Each fails by its count. A test decides on what happened, never on the clock (#2085). Proposed and
  archived through OpenSpec (`openspec/specs/spreadsheet`).
- **2026-12-17 · Photon's table and harness gates count what a frame does, and no clock**: a Bug under #2498
  ([#2511](https://github.com/eQuantic/equantic-ui/issues/2511)). After #2508 and #2510, Photon's perf harness still
  held the dense scene's realize time under 33 ms at its p95, and the table's steps under 12 ms and its rebuilds under
  100 ms on the fastest. The clocks are gone, and what they caught that the cells and the layout nodes could not is
  counted too. Work per node: every frame measures each text it shows at most once, through a measurer that counts.
  Work outside the tree: the table's spans count the questions a step asks them, which stay under a hundredth of the
  sheet's rows and columns. The dense scene's steady frame measures its 72 texts and walks the same 249 nodes as the
  frame before it, and a table step asks its spans 2,530 questions, a rebuild 6,722. With every text measured twice,
  the dense scene and both table steps fail; with forty rows and columns past the window, the rebuild builds 5,870 cells
  against 1,500; with the first row found by a walk over the rows, a step asks 1,051,105 questions. Each fails. A test
  decides on what happened, never on the clock (#2085).
- **2026-12-17 · What an app sets outside C# is named `Eq…`, a retired name is refused, and an opt-in package takes the SDK's version**: a Task under #2353 ([#2375](https://github.com/eQuantic/equantic-ui/issues/2375)). Every MSBuild property, item metadata, target and configuration section an app writes began with the company's name (`EQuanticSourceMaps`, `EnableEQuanticUICompilation`, `EQuantic:ServerActions`), which CLAUDE.md's rule that no identifier carries it had owed a rename since it was written. They are now `Eq…` (`EqSourceMaps`, `EqEnableCompilation`, `EqSigningIdentity`, `EqBundleId`, the metadata `EqFont`), the targets are `EqCompile`, `EqCopyRuntime` and `EqClearCache`, and the SDKs' own names are `_Eq…`. The configuration has one root, `Eq`: `Eq:ContentSecurityPolicy`, `Eq:FrameHost`, `Eq:ServerActions`, `Eq:ServerEvents`, `Eq:Uploads` and `Eq:Photon`, with `Eq__X` in the environment and `--Eq:Photon:X` on a command line. The SDK reads an old name only to refuse it, since a setting it stopped reading would be ignored in silence and an app would ship unsigned: a build that sets one fails with EQ4011, listing every old name with its new one wherever it was set (the project, `Directory.Build.props`, `-p:`, the environment), and an app that still has a section the SDK read under an old root stops at its start (the server) or before its window opens (Photon), naming the key, while a section of the app's own under either root is left alone. The table of retired names is `EqRetiredNames.targets` and stays through 0.x and 1.x. An opt-in package is referenced by its id alone, `<PackageReference Include="eQuantic.UI.Lucide" />`, and a target of the SDK run before the packages are collected gives it the SDK's version, with or without Central Package Management; another version in a `Version`, a `VersionOverride` or a central `PackageVersion` fails with EQ4010, and beside the repository's own source tree a versionless reference fails with EQ4012, which says to write the `ProjectReference`. `EQuanticUIVersion` and `IsEQuanticDevMode` leave the developer surface: the SDK no longer reads the first (every `eQuantic.UI` package takes the SDK's version, and a project outside the SDK that reads it needs a property of its own name) and the second is its own `_EqSourceTree`; an icon pack with the old `EQuanticIconPack.marker` is refused too. The renames are a break an app meets, and the notes carry the `developer-surface.baseline.txt` diff and the five `*REMOVED*` `SectionName` lines of `eQuantic.UI.Server`. The pages that name them say it in every language they are written in, and Upgrading holds the migration under 0.3.0-preview.2. Proposed through OpenSpec as `what-an-app-sets-is-named-eq`, whose delta the pull request's last commit archives into `openspec/specs/developer-surface-names` and `openspec/specs/sdk-version`.
- **2026-12-18 · A run dispatched on a branch reads that branch's wiki pages**: a Bug under #2498
  ([#2516](https://github.com/eQuantic/equantic-ui/issues/2516)). A pull request that changes the Apple track asks
  for the macOS jobs with `gh workflow run ci.yml --ref <branch>`, and that run read the wiki's master: the wiki
  step's branch came only from `github.head_ref`, which a dispatch leaves empty. So it failed the wiki guards its pull
  request's own run passed (#2489's run 49953586028). `scripts/checkout-wiki.sh` now decides the branch from the
  run's facts, which both wiki steps of `ci.yml` pass in place of the expression each computed: the event, the pull
  request's head repository and branch, and the ref. A dispatch on a branch reads its wiki branch, and a dispatch on
  a tag, a push and a fork's pull request read master. The self-test states every fact for each case and reads
  `ci.yml`, failing on a step that does not pass one. Each rule removed fails its case, and the real wiki checks out
  at a dispatched branch's wiki branch. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
- **2026-12-18 · A project with no source file builds through the Google Fonts target**: a Bug under #2498
  ([#2519](https://github.com/eQuantic/equantic-ui/issues/2519)). A project of either SDK with no `Compile` item stopped
  on MSB4184, `ReadAllText('')`, in `EQuanticGoogleFonts`: the files that mention `GoogleFont` were found with an item
  condition batched over the candidates, and a condition batched over an empty list still runs once, with empty
  metadata. Both SDKs now read the candidates in an item group conditioned on there being one, so a project with none
  reads nothing, and starts no fetch unless a lock beside it waits to be brought in step.
  `AProjectWithoutSourcesGathersNoFontsTests` runs each SDK's shipped target in a real MSBuild: the empty project fails
  with MSB4184 on main's targets and builds with the fix, a project whose sources name a family still hands the fetch
  that file only, and a project with no source and a lock still starts the fetch, which a guard on the whole target
  would skip. The real web SDK, run up to `AssignTargetPaths` over a project with no `Compile` item, shows the same.
  Proposed and archived through OpenSpec (`openspec/specs/font-faces`).
- **2026-12-18 · `MapUI` maps the Server Actions, and `AddUI` builds one configuration however many times it is called**:
  the Server Actions are an endpoint `MapUI` maps, `POST /api/_equantic/actions`, anonymous to ASP.NET Core's
  authorization middleware and decided by the SDK's own rule, so `app.UseServerActions()` goes with the public
  `ServerActionsMiddleware`, and the actions run after the app's whole pipeline, wherever it wrote `UseAuthentication`
  and `UseAuthorization`. Measured through the app's own pipeline, the old order answered an `[AllowAnonymous]` action
  401 under a fallback policy, and a signed-in caller of an `[Authorize]` action 401 when the line stood before
  `UseAuthentication`; both now run as the `server-actions` spec always said, and an action that names no requirement is
  still answered 401. `AddUI` finds the `UIOptions` an earlier call registered and runs its lambda on that one object,
  runs only the package registrations no earlier call ran, and registers every service an app may replace with
  `TryAdd`, so a library's second call brings its pages, topics and origins to the app's one configuration and adds no
  second registry, header filter, policy or decorator. The probe of the registrations showed a second call adding 16
  descriptors before and none after.
  A `Use…` method an app and a library both call writes what it writes once: the same endpoint or registration callback,
  head tag, upload policy and Google Tag Manager container; an explicit asset provider wins over a scanned one in any
  order; and the authorization result handler is decorated by every call, so a handler the app registered between a
  library's call and its own still answers a refused navigation 401 or 403. The endpoint resolves the app's authorization
  service from each request's services.
  `PageAttribute.SsrCacheDuration`, `ScriptEndpointExtensions` (both `MapScriptJs`) and the public `MapPages` leave: nothing
  read the first, nothing called the second, and `MapUI` already calls the third. The migration is in the wiki's
  Upgrading page. The defect half of the review's finding on `AddUI`, a second call hanging the handler's resolution, is
  [#2383](https://github.com/eQuantic/equantic-ui/issues/2383). Proposed and archived through OpenSpec
  (`openspec/specs/server-setup`, `openspec/specs/server-actions`), [#2366](https://github.com/eQuantic/equantic-ui/issues/2366).
- **2026-12-19 · A class that crosses as functions builds where two of its names differ only in case, and is no type a
  page compares with**: a static class that holds no state crosses as one module per member, named `Owner$member`
  camel-cased beside its nested types' `Owner$Nested`. A nested type `Net` beside a method `net`, which C# accepts, wrote
  `Prices$Net` and `Prices$net`, which the app's build refuses as one file on the disks of macOS and Windows (EQ1005), so
  the class failed the build. Such a class now stays one class and builds, and the rule reads every member it declares,
  the private ones too, where a library writes it and where an app reads it from the package alike. And
  `x.GetType() == typeof(Prices)` named a class no module writes, so the bundle failed on its import: the comparison is
  refused with EQ2004, naming the class, since no value is of a static class. `AClassThatCrossesAsFunctionsEdgesTests`
  holds all three. [#2243](https://github.com/eQuantic/equantic-ui/issues/2243)
- **2026-12-19 · A theme carries typed records of its own**: a design language or an app declares a record of data
  and answers it from `IAppTheme.Values` (`ThemeValues.Of`), a component reads it with `context.Theme.Value<T>()`
  on the server, in the browser and on Photon, and a subtree lays a record over it with `With(values:)`. The values
  cross to the browser with the theme, in the wire a Server Action's result uses, and a record that cannot cross is
  a build error on both SDKs (EQ3108, EQ2020). `eQuantic.UI.Material` publishes the roles it derives as
  `MaterialColorRoles` and carries its sources, as the formula package does, so a page that reads a role gets its
  twin and an app that reads none pays nothing; its light on-container roles moved from tone 10 to tone 30, as
  Google's current scheme states them. Two defects were closed on the way. `EqJson` wrote every `ColorToken` with
  both More legs, equal to its Standard ones when the token states none, and the browser read a More leg's presence
  as a token that switches at More: a token a Server Action returned hydrated to a class the server never wrote.
  And a method group over a call a strategy lowers by its type argument (`Func<Inks> read = context.Theme.Value<Inks>`,
  and `context.Find<T>` on `main`) was written as the method bound to its receiver and lost the type argument, with
  no diagnostic; the group is now the arrow its call is
  ([#2464](https://github.com/eQuantic/equantic-ui/issues/2464), a Task under
  [#1040](https://github.com/eQuantic/equantic-ui/issues/1040)). Proposed and archived through OpenSpec
  (`openspec/specs/theme-values`).
- **2026-12-19 · On the web a flexible grid column holds its share, as on Photon**: a Bug under #2498
  ([#2554](https://github.com/eQuantic/equantic-ui/issues/2554)), filed from #2066's end-to-end test. Both web
  lowerings wrote `GridTrack.Flex()` as a bare `Nfr`, which CSS reads as `minmax(auto, Nfr)`, so an item wider than its
  share widened its column and shrank the others, where Photon holds every flexible column to its share. The track is
  now `minmax(0, Nfr)` in `LowerGrid` and its TS twin. `grid-tracks.spec.ts` puts an item as wide as the grid in the
  first of the dashboard's four equal flexible columns, in a browser, as the server wrote the page and hydrated: on
  main the columns went to 1016/34/34/34, and with the fix they hold 245 each. Proposed and archived through OpenSpec
  (`openspec/specs/layout`).
- **2026-12-19 · A grid is a sliver of a scroll view, and builds only the rows a person can see**: `SliverGrid(count,
  gridDelegate, itemBuilder)` lays tiles of one size in a `CustomScrollView` beside other slivers and builds only the
  whole rows in view and in the overscan, where the `Grid` node built every tile it held and `GridTrack.AutoFill`
  knew nothing of a viewport. Flutter's two delegates are C# types, `SliverGridDelegateWithFixedCrossAxisCount` and
  `SliverGridDelegateWithMaxCrossAxisExtent`, and an app derives its own. The scroll view now reports the viewport's
  `Size`, and `SliverConstraints.CrossAxisExtent` hands every sliver the width it lays across. Two breaks in preview:
  `ScrollView.OnViewportChanged` is `Action<Size>?` where it was `Action<float>?`, and `SliverConstraints` takes
  `CrossAxisExtent` as its last constructor parameter. The maximum-extent delegate counts
  `max(1, ceil((W + s) / (M + s)))` so a tile is never wider than its maximum, spacing included, where Flutter 3.50.3
  counts `max(1, ceil(W / (M + s)))`: at 630 points, a maximum of 200 and a spacing of 10 it draws four columns of 150
  where Flutter draws three of 203.33 (`docs/FLUTTER-PARITY.md`). Slice B of
  [#1557](https://github.com/eQuantic/equantic-ui/issues/1557),
  [#2066](https://github.com/eQuantic/equantic-ui/issues/2066). Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
- **2026-12-19 · A twin names only the enum unions the runtime writes**: a private enum nested in a class of the
  vocabulary was annotated and imported as `$KindValue`, a union no generator writes, since the runtime writes the
  unions of top-level enums alone (`EnumUnionsTsGenerator.UnionsIn`), and the runtime's `tsc` refused the twin with
  TS2305 while the transpilation tests and the bundle passed. `VocabularyUnionFor`, which every annotation path asks,
  now names a union only for a top-level, non-`file` enum, and a nested or `file` enum crosses as its member string.
  The issue's other shape, an array of a public enum, is already annotated with its union and imported, and the same
  test pins it. [#2203](https://github.com/eQuantic/equantic-ui/issues/2203)
- **2026-12-19 · What answers an anonymous request leaves compressed**: a page's document and an action's JSON went out
  uncompressed for everyone, since a compressed answer that holds a secret beside text another site chose gives the secret
  away through its length (BREACH). The SDK now decides per request: an answer is compressed when the request carries none
  of what a browser attaches on its own (an `Authorization` header, a client certificate, a signed-in identity, a cookie
  not known to hold no secret), which makes it a request anyone could send and read. The SDK's own cookies and Google
  Analytics' (`UseGtm`) hold no secret, an app declares its own with `ConfigureCompression(c => c.AllowCookies(…))`, and
  `AssetsOnly()` keeps every answer as it is for an app that admits by network address. The decision is a subclass of
  ASP.NET Core's `ResponseCompressionProvider` that replaces ASP.NET's own wherever it was registered, so an app that
  widened the media types itself no longer compresses a signed-in visitor's page. Brotli moved from its quality 1 to 4:
  fed the 4 KB pieces ASP.NET writes, quality 1 left the benchmark's `/` in 21,147 bytes, larger than gzip's 15,759; it
  now leaves in 10,866 from 111,514, and `/grid` in 57,444 from 1,311,582. `AnonymousCompressionTests` holds the rule on
  Kestrel, failing with ASP.NET's own provider and without the change, and `DocumentCompressionTests` holds Brotli under
  gzip on every route of the dashboard. [#2333](https://github.com/eQuantic/equantic-ui/issues/2333)
- **2026-12-19 · Every style member reaches every realizer, or stands in a baseline that says why not**:
  `StyleCoverageTests` reads the style vocabulary from the assembly (471 member paths: `BoxStyle` and every value it
  holds to any depth, each value of an enum, each kind of `Pattern`, and the members of the nodes with no child), draws
  each one twice on one stage, as the stage has it and at a sample, and fails when the web, Photon's Reference backend
  or an email hands its target the same for both. A member a realizer does not draw is a line of that realizer's
  baseline, which only shrinks: a `fence` with the issue that closes it, a `ladder` with its evidence, or `unprobed`.
  The twin is held to the server for every probe through `style-coverage.fixture.json`. The measured start of #2451:
  the web leaves 19 paths undrawn, Photon 46 (`BoxStyle.Blur`, a gradient's third stop on the box, its four states and
  a text, tabular figures, a text's transition), an email 301 (mostly ladders), and five nodes are unprobed. Slice 1 of
  [#2451](https://github.com/eQuantic/equantic-ui/issues/2451), issue
  [#2527](https://github.com/eQuantic/equantic-ui/issues/2527). Proposed through OpenSpec
  (`style-coverage`).
- **2026-12-19 · A change to the framework reads what the company site says of it**: the company's site,
  equantic.tech, built from the private `eQuantic/equantic-web`, describes eQuantic.UI on its `/ui` page, its menu,
  products and search, its install page, its tutorials, its code samples and its Auth product's screens, in five
  languages, and shows code that nothing compiles: its counter still builds its tree with `new`. No release here moved
  it. The Workflow's "Documentation and the ledger", in `CLAUDE.md` and `AGENTS.md` alike, now says a pull request
  that changes what the framework does or what an app writes searches that site for it, and its body names the
  site's pull request that corrects it, or says the site says nothing it changes. A sentence made false is corrected
  at once, and what the site can show only from nuget.org waits for its bump to the release, which Version Management
  now names. The pull request template carries the search
  ([#2539](https://github.com/eQuantic/equantic-ui/issues/2539)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
- **2026-12-19 · The runtime's linear-time guards assert no time of their own**: a Bug under #2498
  ([#2545](https://github.com/eQuantic/equantic-ui/issues/2545)). The trim of white space and the date reader proved
  they read in linear time with a stopwatch, under 500 ms and 200 ms, which a loaded runner can miss with nothing
  wrong. Each now asserts only its answer, over a line sized so that the one clock left, vitest's limit of 10 s, stands
  far from both: a loop and a pattern that reads once take about a millisecond, and the quadratic readers the guards
  stand against took 117 s (`/^\s+|\s+$/g` over a run of white space before a character) and 88 s (two runs of white
  space either side of an optional zone), each failing on the limit. The date guard also reads the wire's text: since
  #850 `parse` reads by hand, and the pattern CodeQL flagged is `fromJson`'s, which the guard no longer reached. The
  trim's line now holds a run of white space before a character, which is where the quadratic pattern backtracks.
- **2026-12-19 · The runtime's perf specs carry no clock, the limit a test runs under included**: a Bug under #2498
  ([#2544](https://github.com/eQuantic/equantic-ui/issues/2544)). #2513 counted the spreadsheet's gates, but each of its
  tests still ran under vitest's default limit of 5 s, which is a clock: a merge queue's run that took 9.3 s over the
  file's work, about 2 s on a quiet machine, failed the typed entry with every count in bounds and ejected #2503. And
  `table-viewport-perf.spec.ts`, the web twin of the Photon tests #2512 counted, still bound a scroll step under 5 ms and a
  rebuild under 150 ms. Both specs now run under a limit of 120 s that says it is no gate and only ends a hang, and the
  table's step and rebuild are held by counts as the sheet's are: the cells they built, the nodes they added or removed,
  the attributes and texts they wrote, the frame and the microtask a step leaves behind included, and the questions they
  ask the table's spans, under 10,000. With six seconds spent in every setup, main's specs fail five tests on the 5 s
  limit and these pass. A step that leaves the built cells fails the build count, and with that count set aside, 1,447
  nodes against none. A table that sums its rows' extents each time it finds its window asks 1,048,583 questions a step
  and fails both of the table's tests and three of the sheet's.
- **2026-12-19 · The person's settings reach every frame, on every Photon shell and on the web**: a person tells
  their system four things an app must honour (light or dark, more contrast, less motion and larger text), and each
  had been wired into Photon shell by shell, most of them not: only iOS read Reduce Motion, once and never followed;
  no shell read the text size, which the engine has grown every role by since its first day; Windows read no
  contrast; and the runtime asked the browser for reduced motion in five private places while a component could not
  ask at all. `SystemSettings` is now one record in the vocabulary, every member `required`, and a host is built with
  it, so a shell that leaves one out does not compile; `PhotonHost.Settings` replaces the host's `Mode`, `Contrast`
  and `ReducedMotion`, and `SystemSettingsFollower` lays over it only what the system changed. Every shell states all
  four at start and follows what its platform announces (macOS follows in #1382). A component reads
  `context.ReducedMotion` where it reads the density, and the web asks the browser once. On Android the generated
  launcher now handles a change of the font scale itself, which fixes a defect: changing the system's font size
  rebuilt the activity, and the app's screen and state with it (measured on an emulator, with and without
  `FontScale` among the declared changes). The testers state the settings too (`PhotonTester`'s `contrast` and
  `reducedMotion`, `ComponentTester`'s `reducedMotion`, `HydrationOptions.ReducedMotion`) and a host built by hand
  changes shape ([#499](https://github.com/eQuantic/equantic-ui/issues/499), slice 2 of
  [#2450](https://github.com/eQuantic/equantic-ui/issues/2450)). Proposed and archived through OpenSpec
  (`openspec/specs/system-settings`).
- **2026-12-19 · The SDK's shared libraries bind the same in an app with implicit usings off**: a Bug under #2498
  ([#2520](https://github.com/eQuantic/equantic-ui/issues/2520)), found while proving #2519. A web app with
  `ImplicitUsings` off failed its build with EQ2004 in `eQuantic.UI.Spreadsheets`: the SDK hands eqc the shared
  libraries' sources beside the app's own, eqc binds them in the app's compilation with the app's global usings, and
  `Math` and `CultureInfo` did not bind there. 101 files of Components, Charts and Spreadsheets leaned on their own
  project's implicit usings. Each now states its usings, and the three projects and the twelve icon packs, whose
  catalogs also join the compilation, turn implicit usings off, so their own build fails on a file that forgets one.
  `TheSharedLibrariesBindWithoutAnAppsUsingsTests` compiles every such source together with no global using, as eqc
  does: it fails on main's sources and passes, and the app with implicit usings off builds through the SDK. Proposed and
  archived through OpenSpec (`openspec/specs/referenced-projects`).
- **2026-12-19 · What a realizer draws is planned before its code: the style primitives a design system needs**:
  feature [#2451](https://github.com/eQuantic/equantic-ui/issues/2451) of epic
  [#1035](https://github.com/eQuantic/equantic-ui/issues/1035) gains its plan under `docs/design-systems/`. The plan
  measures the start (a hover's foreground was already delivered by #614 while #498 stayed open, Photon draws neither
  a box's own blur nor a gradient's third stop, a shadow has no horizontal offset and cannot be drawn inside its box,
  and nothing fails when a realizer skips a style member), reads each author's shadows, borders, materials and states
  in its own token files, lists twenty gaps with the structural change that closes each, and slices the feature into
  eighteen issues. The first is the instrument the rest are measured by, proposed as the OpenSpec change
  `every-style-member-reaches-every-realizer`: a suite that enumerates the style vocabulary by reflection and fails
  when a realizer draws a member no differently from its default ([#2538](https://github.com/eQuantic/equantic-ui/issues/2538)).
- **2026-12-20 · A census names every look the catalog writes that no theme slot moves**: `CatalogLookTests` (#2567, slice 1 of #2452) draws every one of the catalog's 69 controls, in every cell of its variant matrix and in 793 forms that give it something to show (a collection of one, a word where it may go without, a builder, each switch thrown, each state it holds turned on), under a probe theme and under the same theme with every member of its 20 slot records (591 leaves) moved, walks the two built trees side by side before any realizer, and lists every look that does not move, every slot member that moves nothing and every component that draws no look, in a file per family under `Coverage/catalog-look/`. The baselines hold 751 entries: 567 looks (a `DataTable`'s header in `TypeRole.Caption`, a `TextInput`'s label in `TextSecondary` and its focused border in the primary colour, what a `Button` draws for each variant), 178 slot members that move nothing in any cell (28 of `IconButtonTheme`'s 46, 36 of `ChipTheme`'s 50) and 6 components, each with the slice of the plan that moves it or `kept:` and why. A value a component refuses (an icon is on a whitelist of four sizes) is found by halving the leaves moved and dropped for that member alone, and a component that throws is built outside the contained boundary, whose failure surface compared as every look moved. The census says when it is blind, a node a slot value removes hides none of its looks, and what the data decides is layout and no look. No product code moved, and the variant matrix's pins did not. Proposed through OpenSpec (`openspec/specs/catalog-look`); the plan's own row of `docs/design-systems/README.md` waits for the plan's branch.
- **2026-12-20 · Every factory takes a key, and a keyed element the reconciler moves keeps its focus**: no factory took
  a node's key, so an app could keep a node's identity across a rebuild only with `new X(...) { Key = id }`, which the
  authoring rules forbid. Every factory that builds a node, the SDK's and the ones the generator writes for an app's
  components, now takes `string? key = null` as its last tail, before a container's `children`, and sets
  `VisualNode.Key`; the generator and the server-value analysis place it by one rule (`FactorySurface.KeyAt`). Both
  targets already matched a list's children by key, and measuring the web's whole path found that the reconciler
  moved a kept element with `insertBefore`, which drops its focus (Chromium and happy-dom): it now moves it with
  `moveBefore` where the browser has it, and gives the focus back otherwise. A keyed list rotated by a rebuild keeps
  each item's element on both targets and the focus on the web (`keyed-factories.spec.ts`,
  `KeyedPositionTests.AListKeyedThroughItsFactories_KeepsEachItemsElement_WhenItReorders`). A preview break: a
  `children` passed positionally now reaches `key`, which the compiler refuses.
  [#2500](https://github.com/eQuantic/equantic-ui/issues/2500)
- **2026-12-20 · Every look a component draws is planned before its code**: feature
  [#2452](https://github.com/eQuantic/equantic-ui/issues/2452) of epic
  [#1035](https://github.com/eQuantic/equantic-ui/issues/1035) gains its plan under `docs/design-systems/`. A component
  keeps its anatomy and behaviour and writes no look: every look is read from its theme slot, part by part and state
  by state, and a design language's recipe is that slot filled from its author's specification. The plan measures the
  start (20 slot records hold 368 members, none a type style, a state or a per-corner shape) and slices the feature into
  fifteen issues, the first a census that draws the catalog under two themes differing in slot values alone
  ([#2578](https://github.com/eQuantic/equantic-ui/issues/2578)).
- **2026-12-20 · The style coverage fixture follows how a ColorToken crosses**: `main` went red when #2562 and #2564 met:
  #2562 pinned the twin's probes while every `ColorToken` still crossed with its More legs and `differsAtMore`, and
  #2564 makes `EqJson` write them only for a token that steps up at more contrast. The fixture is regenerated, and its
  diff is exactly those legs of tokens that do not step up
  ([#2580](https://github.com/eQuantic/equantic-ui/issues/2580)).
- **2026-12-21 · A colour token states a pair at each contrast level its language defines**: `ContrastLevel.Medium`
  is appended (value 2, never an order) and `ColorToken.WithMedium` states the middle pair beside `WithMore`, in either
  order. A level a token does not state answers the nearest one it does (Medium its More pair, More its Medium pair,
  then Standard), a pair is kept as stated, and two tokens are equal when they paint the same at every level.
  `WithOpacity`, `MidpointWith` and `ReferenceTones` derive all six legs through one constructor, and a token crosses
  with the fewest legs that say it, in the serializer, the theme's JSON and the generated design system, so PhotonTheme's
  JSON and the generated file are byte for byte what they were. Android maps its contrast setting as Material
  Components does, `More` from 2/3 and `Medium` from 1/3; an emulator on Android 16 read `Medium`, `More` and
  `Standard` at 0.5, 1 and 0, and with `> 0` kept it read `More` at 0.5. Photon paints the level's own pair through
  the one `Resolve`, and the web, where no browser reports a middle level, writes Standard and More only. The
  samples' brand inks state a Medium pair. Each guard failed on the wrong code it names. Proposed and archived through
  OpenSpec (`openspec/specs/design-system`, `openspec/specs/system-settings`), under
  [#2480](https://github.com/eQuantic/equantic-ui/issues/2480); Material's own medium and high schemes are
  [#2582](https://github.com/eQuantic/equantic-ui/issues/2582) and the person's own palette
  [#2583](https://github.com/eQuantic/equantic-ui/issues/2583).
- **2026-12-21 · On Photon a pressable around a control runs as that control**: two Bugs under #2498
  ([#2494](https://github.com/eQuantic/equantic-ui/issues/2494),
  [#2492](https://github.com/eQuantic/equantic-ui/issues/2492)). A `Menu` around an `IconButton` with a press of its
  own is one control since #2487: one stop, the button's role, the menu's name and state. On Photon the pair still ran
  as two. Enter on the focused stop ran the menu's press alone, and the icon button's never ran; a tap landed on the
  icon button and ran its press alone, and the menu never opened. On the web the button's click does both, as it
  bubbles. The rule for which control a pressable lends itself to is now one class, `LentControl`, read by the
  semantics walk and by the emit walk, which keeps the control on the wrapper's hit region. The host runs a press as
  the web's click bubbles: a key and a reader's activation run the control's press and go on out, and a pointer starts
  from what it lands on, so a card's padding around its one control runs the card's press alone. The pair holds the
  keyboard at its one stop: a click on the control left the focus on it, which is no stop, so Tab began at the page's
  first one again, and a pressable with no press of its own around a button that has one was no stop at all. A pair
  whose control may not take the keyboard is no stop. Two such pressables around one button all run, and are named by
  the outer one, as on the web, where Photon kept the inner one's name and id. The Tab stops, which #2494 first named,
  were measured to be one already. Proposed and archived through OpenSpec (`openspec/specs/screen-reader-parity`).
- **2026-12-21 · A glyph a class library names is inlined as the app's own are**: a library's component that returned
  `Icon(LucideIcons.Hand)` built with nothing reported, and the page that placed it failed in the browser with
  `ReferenceError: LucideIcons is not defined`. eqc writes a pack's glyph from the initializer in the pack's source, and
  that source is in the app's compilation alone, while each referenced project is a compilation of its own that reads the
  pack from its assembly. The glyph's initializer is read from the app's compilation now. A first fix put the packs'
  sources in every project's compilation, and its review found what that cost: a type declared in a compilation's source is
  one eqc writes a module for, so a pack's helper method passed the fence that refuses it (EQ2004). A second review found
  the same silence one step in: a glyph made of a constant of its pack, `new("nod", NodPath)`, was written with the name of
  the pack's class. A constant is its value there now, and a glyph a pack computes is refused. A test bundles the page and
  compares the paths it draws with the pack's ([#2594](https://github.com/eQuantic/equantic-ui/issues/2594)).
- **2026-12-21 · A loop scales, fades and runs in turn, on the web and on Photon**: a block of the 1.0 catalog under
  #193 ([#713](https://github.com/eQuantic/equantic-ui/issues/713)). `LoopEffect` gains `Scale` and `Fade` beside
  `SlideX`, and `LoopMotion` takes `from` and `to` in the effect's unit, a `curve`, a `repeat` (`Restart` or
  `Reverse`, `None` refused) and a `phase` that puts siblings in turn, all constructor arguments with the factory
  mirroring them, so `fromX`, `toX` and the `HideAtRest` initializer go. Two effects compose by nesting: a pulse ring is
  a `Scale` loop inside a `Fade` loop. Photon reads the loop's value from #1559's `CurveSimulation`, which replaced its
  own linear offset, and applies it as a translate, a scale about the centre or a group-opacity layer. The scale is
  a transform of the paint (`DisplayListBuilder.PushPaintTransform`): a box lands on whole device pixels (#1344) before it
  and not after it, as Chrome was measured to do, where a pulsing dot grew in jumps, oval and off its centre. The web keeps the
  browser's clock: the generated stylesheet gains `eq-scale` and `eq-fade`, and the shorthand carries the curve as
  `cubic-bezier()`, the phase as a negative delay and `Reverse` as `alternate`. The web's wrapper takes its child's
  bounds, read off what the child lowered to: it spanned the column, so a dot in one would have pulsed about the column's
  centre. `OpacityMask` shares the helper, so a text it wraps keeps the column's width in the browser, as on Photon. Reduce Motion
  stills a loop in the browser again: the rule that does it had lost to the atomic class that declares the animation, so an
  indeterminate bar kept sweeping, and `tests/e2e/tests/loop-motion.spec.ts` reads the cascade now. A pin on `Curve`'s shape and a test
  that evaluates every curve the vocabulary exposes on both targets hold the two equal. The parity table gains the row
  of Flutter's `ScaleTransition`, `FadeTransition` and `Interval`, DIFFERENT. Proposed and archived through OpenSpec.
- **2026-12-21 · Two hot reload tests stop reading a stalled runner as a held gate**: a Bug under #2498
  ([#2618](https://github.com/eQuantic/equantic-ui/issues/2618)). The two tests that hold a dead eqc's lock and ask for
  the compiler's gate (#1496, #1578) asked on a thread pool thread and gave it 5 s, so a Windows runner that stalled for
  7 s read as a held gate, and ejected a pull request that changes no server code from the merge queue. They also gave
  the save 500 ms to reach the dead process, and passed with the defect in place when it had not got there. The save and
  the question now run on threads of their own, the gate is asked for once the save's thread is known to be waiting, and
  the process's lock stays held until the answer comes. The one limit left, two minutes, says that something hung. A
  test decides on what happened, never on the clock (#2085).
- **2026-12-21 · A list-detail's titles take the developer's own content**: `ListDetail.Title` and `ListTitle` were
  strings, so a pane's bar could show only words, while the same app put a glyph, a count or a logo in every `AppBar`
  it built itself. Both titles are now builders, `Func<VisualNode?>?`, which each pane calls and hands to its bar as the
  title, so the bar draws any node in its title type and makes it the screen's heading. They are builders and not nodes
  for the panes' own reason (#366): each title is drawn in both shapes of the `AdaptiveNode`, and one node handed to
  both is one instance mounted twice on the web, which `NoNodeIsReachableByTwoPaths` refuses, unchanged. They are
  constructor parameters, `listTitle` and `title` after `onBack`, so the factory reaches them as it reaches the
  content of every component of the catalog. A string still reads through the lambda, `listTitle: () => "Inbox"`, and
  crosses to the twin's `VisualNode.fromString` ([#2086](https://github.com/eQuantic/equantic-ui/issues/2086), of
  #1551). The lists-and-tables baseline of the catalog guard loses its two `ListDetail` entries. Proposed and archived
  through OpenSpec (`openspec/specs/catalog-customization`).
- **2026-12-21 · `public-api.sh update` builds the projects a change touched, once a round**: it rebuilt all 45 projects
  that declare an API, twice a round, and `-t:Rebuild` rebuilds a project's references too, so a change to one project
  cost at least 836 project builds with the host's build lock held all along. It now reads the projects whose files the
  change touched, or that link one it touched, in one build of a solution filter that gives RS0016 and RS0017 together,
  as warnings, so a project whose surface moved no longer hides the ones that reference it. A run that stops marks its
  projects as changed, so their next build still fails. A file every project imports widens it to every project, and so
  does `--all`. Closes [#2615](https://github.com/eQuantic/equantic-ui/issues/2615).
- **2026-12-21 · The design engine is a library an editor or a server composes**: `eQuantic.UI.Design`, which the VS
  Code visual editor stands on, was an executable reached only through newline-delimited JSON on stdin. It is now a
  library of surface class `tool`, published as its own package. A host composes it with `AddDesignEngine()`, and
  `DesignEngine.Handle` is the one door. Each method of the protocol is an `IDesignOperation` found by its name. A
  host registers its own operations beside the engine's, and two operations for one method stop the engine from being
  built, naming both. A host can also add `IPaletteSource`s and `IPropertyOptions`. `eqdesign` is now
  `eQuantic.UI.Design.Host`, a stdio host of the library, and the extension starts it as before. The engine runs
  inside an ASP.NET Core server, measured through a real pipeline. A host names the directories a request may reach
  (`DesignEngineOptions.Roots`), or allows any path, which only the stdio host does, and an engine given neither is
  not built: CodeQL showed paths from a request reaching the file system once the engine sat behind an endpoint. A
  page's `Build()` still runs in a child process per frame, which isolates crashes and is not a sandbox. That process
  is handed none of the server's variables. `eqphoton` travels inside the package and is copied beside a consuming app's output. Two guards
  keep the engine out of an app: no file of either SDK names it, and eqc's build loop writes no `$eq.origin` into an
  app's modules or a referenced project's. A page of an app whose `Program.cs` is top-level statements, as
  the web template writes it, is drawn natively, where the engine refused the project (#2621). Closes
  [#2587](https://github.com/eQuantic/equantic-ui/issues/2587).
  Proposed and archived through OpenSpec (`openspec/specs/design-engine`).
- **2026-12-21 · The macOS window follows the system's appearance, contrast and Reduce Motion while it runs**:
  it read light or dark, Increase Contrast and Reduce Motion once, when it opened, where the other three
  Photon shells had followed them since #499. It now reads them again when AppKit tells its content view that
  the effective appearance changed, and when the workspace posts that its accessibility display options
  changed, on the workspace's own notification center, and a `SystemSettingsFollower` lays the change over the
  host, keeping a mode the app fixed. `PhotonWindow.Run` takes `ThemeMode? mode` with no default, null
  following the system, as on Windows. The text size was settled with its evidence: macOS has the setting and
  applies it to the apps System Settings lists, and gives any other app no public read of it, so the shell
  states 1; with the slider at its largest, the public Body text style still answered 13 points. Checked at
  System Settings on macOS 27.3: each switch wrote its line, and the text size wrote none
  ([#1382](https://github.com/eQuantic/equantic-ui/issues/1382), slice 3 of
  [#2450](https://github.com/eQuantic/equantic-ui/issues/2450)). Proposed through OpenSpec
  (`openspec/specs/system-settings`).
- **2026-12-22 · On Photon a child between two anchors stops at the far one, whatever it is**: a Bug under #2498
  ([#2595](https://github.com/eQuantic/equantic-ui/issues/2595)). A child anchored at both edges of an axis of a
  `Stack` was given the room between them only when it read as filling where it is written, which a box does and a
  component that builds one, a scroller, a canvas, a theme, an animated builder and an adaptive node do not: each took
  the whole stack's height from its top anchor and ran past the bottom, 721 tall where a box was 637, and was 0 tall
  in a stack that sizes from its content. The room is now the anchors' to decide, as the web's absolute box is: what
  fills stops at the far anchor, a hugging scroller is capped there, and what hugs or has a size of its own keeps it.
  What the child is comes from what was built, before anything is measured, so it is measured once and a `LayoutBuilder`
  inside a component there is told that room and no other.
  A theme or a direction around a child takes the size the child declares, in a line that stretches too.
  Measured in Chrome beside Photon for a box, a component, a scroller, a canvas and a theme. Proposed and archived
  through OpenSpec (`openspec/specs/layout`).
- **2026-12-22 · A design test no longer passes by the order the tests run in.** The palette's test failed on Windows in a
  merge group: its fixture wrote the references a session compiles against from what the test host had loaded, and the
  component library was there only when another test had reached it first. Nine fixtures wrote that list and two lacked the
  line that named the library. It is written once now, from the list .NET starts the test host with
  ([#2717](https://github.com/eQuantic/equantic-ui/issues/2717)).
- **2026-12-22 · On the web a line that overflows starts at its start, as on Photon**: a Bug under #2498
  ([#2596](https://github.com/eQuantic/equantic-ui/issues/2596)). A centred row whose child is wider than it was
  centred past both edges on the web, so the child's start stood where no scroller goes, and one that stands at the end
  lost all of its overflow there; Photon starts both at the line's start, as Flutter and .NET MAUI do. Both lowerings now
  write CSS's `safe center` and `safe flex-end`, `MainAlign` says what each member does with children that overflow, and
  what fits stands where it stood. Measured in Chrome 159 and Firefox 146: 500 in a line of 300 started at -100 and -210,
  and starts at the line's padding. The review drew the whole catalogue both ways and found one component that leaned on
  the old place: on the web, an avatar's letters wider than its circle now end in an ellipsis, as on Photon, instead of
  passing its edges. Proposed and archived through OpenSpec (`openspec/specs/flex-layout`).
- **2026-12-22 · A push to main repeats nothing the merge queue passed.** The queue runs the whole CI on the commit main
  then fast-forwards to, and main's push ran it all again. From 2026-12-19 to 2026-12-22, 22 of main's 25 push runs were of
  a commit a green queue run had proved, and the 25 took 81 macOS jobs and 456 others, while the next groups waited for the
  same machines. Its one output, the packages for GitHub Packages, had been refused as already there. Main now reads the
  queue's run by commit and by required check, back to the last commit whose run skipped none, and runs everything only for a commit nothing proved, or once when the
  declared packages or the pipeline change, since the caches pull requests read are the ones main saves
  ([#2679](https://github.com/eQuantic/equantic-ui/issues/2679)).
- **2026-12-22 · A slow machine is not a slow save.** The merge queue holds the fastest of three warm saves of the
  dashboard to 1500ms, and those three span about ten seconds. A runner that was slow for longer took 2472, 2004 and
  1872ms over a pull request that changes one Windows test, where the same tree had taken 507ms that morning, and the
  pull request left the queue. While no warm save is under the budget's time, the measurement now makes one more, up to
  twelve over about two minutes, and fails when none is. A save that became slow is slow every time, so it still fails.
  No ceiling moved ([#2710](https://github.com/eQuantic/equantic-ui/issues/2710)).
- **2026-12-22 · A Windows test asks the screen only with its window on top, and the contrast test ends when Windows
  has**: the accessibility test that asks UI Automation what stands under a button failed once in the merge queue,
  saying only "found False". The failure names what answered now, by its element, its window, its class and its
  process, and on a runner it named `sethc`: the program Windows changes the contrast theme with, which covers the
  whole screen for about half a second after the call that asked for the change returned. The test of the contrast
  setting ended inside that half second, so 46 of 48 point tests run right after it failed. It waits for the program
  to finish, the point tests put their window on top first, and a window of the test's own over the button proves both
  halves. Closes [#2628](https://github.com/eQuantic/equantic-ui/issues/2628).
- **2026-12-22 · The build lock keeps a record of what it was waited for.** `scripts/one-build-at-a-time.py` ran one
  command at a time for every session of a machine and left nothing behind, so what the waiting cost was an estimate read
  out of the sessions' transcripts. The process that holds the lock now writes a line per run beside it: the command, the
  folder, when it was asked for, had and gave back the lock, its exit code, and how many waited before it, whatever became
  of the process that asked. `--summary 24` reads the last day and shares each wait among the runs that held the lock while
  it lasted, saying what was behind a run the record does not hold. The order of arrival and one build at a time stay as
  they were ([#2616](https://github.com/eQuantic/equantic-ui/issues/2616)).
- **2026-12-22 · The merge queue asks macOS for less.** From 2026-12-19 to 2026-12-22, 17 of the 20 merge-group runs
  that failed did so for the Mac they ran on. Nine lost the runner of `samples` in the cross-target goldens step, about
  50 minutes in and with no log, and nine had a macOS job no runner took. The goldens step now runs on Linux, in
  `test (ubuntu-latest, rest)`, where a pull request's own run holds it too. Its first Linux run drew six scenes of
  eleven past their bounds, for a runner has no mouse, which sets the page's density, and no GPU, which sets Chrome's
  rasterizer: the check states both to Chrome now, and no bound moved. The macOS runtime packages, which are committed
  zips, pack on Linux under the check's name. A group asks for three macOS jobs rather than four
  ([#2412](https://github.com/eQuantic/equantic-ui/issues/2412)).
- **2026-12-22 · A component moves the focus in a direction**: nothing moved the keyboard by direction, so a keypad,
  a board of cards or a toolbar beside a list could only be walked in Tab's order. `FocusNode.FocusInDirection`, with
  Flutter's `TraversalDirection` (`Up`, `Right`, `Down`, `Left`), moves it to the nearest stop that way, decided by the
  one `FocusManager` as Flutter's directional policy decides it: a candidate's centre past the focused stop's edge,
  the stops in its band first, then the nearest edge across, every order stable on both targets. A scope's
  `DirectionalTraversalEdgeBehavior` (`Stop` by default, as Flutter's) says what a move does where no stop lies that
  way, and the `FocusScope` node takes it beside its Tab edge. Up after Down takes the same path back, with two rules
  Flutter does not have: the history holds only while the keyboard stays where the last move put it, and a move past
  a scope's edge starts it again. The manager is made with a function that measures a stop: Photon answers from the
  box its frame drew the stop in, and the web reads an element's box only while such a move is decided, so Tab still
  reads no geometry. `KeyChord` names all four arrows, so a component binds them without typing a key's string. The
  dashboard's Focus screen gains a keypad whose arrows move the keyboard by direction, driven
  in Chromium and through the Photon host ([#1898](https://github.com/eQuantic/equantic-ui/issues/1898), slice 2 of
  [#1565](https://github.com/eQuantic/equantic-ui/issues/1565)). Proposed and archived through OpenSpec
  (`openspec/specs/focus-traversal`).
- **2026-12-22 · A view opened at an offset scrolls from there, not from the top**: a Bug under #2498
  ([#2631](https://github.com/eQuantic/equantic-ui/issues/2631)). On Photon the first wheel notch, or line or page by
  the keyboard, of a `ScrollView` built with an `Offset` of its own jumped to the top of the content and glided down:
  the clock took the target from the view's offset and the start from what its position kept, which is nothing until
  the view has been moved. The glide writes where it starts. Proposed and archived through OpenSpec (`openspec/specs/scrolling`).
- **2026-12-22 · A code line wider than its view keeps every run whole on Photon**: `CodeBlock` sized its code to the
  widest line without the 12 dp of padding the line's row gives it on either side, so that line was about 17 dp short
  of room, and the row took it back from its texts, an ellipsis in each run (`priva… readon… Li…`), before the view
  scrolled over what was left. The code is as wide as its widest line and the padding now, a folded header and its
  marker included. The web drew the same tree whole, and scrolls 24 px further. Proposed and archived through
  OpenSpec (`openspec/specs/code-editor`), [#2589](https://github.com/eQuantic/equantic-ui/issues/2589).
- **2026-12-22 · The axe pass names a route that does not come up.** The pass over the dashboard sample visits every route in
  one case of ten minutes, and waited for each page to hydrate with no limit of its own. A route the runtime never ran on
  held the case for the ten minutes, the failure named neither the route nor what it waited for, and the routes after it went
  unread. One whose module did not load was worse: the runtime says so at once and leaves the server's markup on screen, which
  axe read as if the page had come up. A page now has 15 seconds to load and 15 to hydrate, one that says it did not load is
  not read, and the pass goes on to the next route and fails at its end naming each one it could not read. `every-route.spec.ts`
  takes the same waits, and both cases take their limit from the number of routes, so a runtime broken for every page still names
  them. The waits are written once in `tests/e2e/support/pages.ts`, and a permanent case takes the runtime from one route and the
  page's module from another ([#2495](https://github.com/eQuantic/equantic-ui/issues/2495)).

## Retired documents

| document | what it was | where its substance lives now |
|---|---|---|
| `COMPILE-TIME-EVALUATION-INDEX.md`, `COMPILE-TIME-EVALUATION-SUMMARY.md`, `COMPILER-COMPILE-TIME-EVALUATION.md`, `COMPILER-IMPLEMENTATION-GUIDE.md` | 1,561 lines around a compile-time class evaluator for a Tailwind adapter removed on 2026-08-08; `[CompileTimeEvaluate]` is applied to zero types | [#214](https://github.com/eQuantic/equantic-ui/issues/214) deletes the evaluator; the audit's §9 records the measurement |
| `IMPLEMENTATION-PLAN.md` | Phase 1 — transpiler correctness and the conformance harness; complete 2026-06-10 | `tests/eQuantic.UI.Conformance.Tests`; [`DOTNET-COVERAGE-PROGRAM.md`](DOTNET-COVERAGE-PROGRAM.md); the compiler section of `CLAUDE.md` |
| `PHASE-2-CLIENT-ROUTER-PLAN.md` | Phase 2 — the client router; all exit criteria met 2026-06-10 | `src/eQuantic.UI.Runtime/src/router`, and `boot.ts` importing the page's module on navigation |
| `DEVICE-CAPABILITIES-PLAN.md` | Track D — typed device capabilities instead of method channels; D1–D7 closed 2026-08-04 | the capability interfaces in `Primitives/Contracts`; the wiki's Capabilities page; the `MethodChannel` row of [`FLUTTER-PARITY.md`](FLUTTER-PARITY.md) |
| `DATE-PICKER-PLAN.md` | the date and time pickers; slices 1, 2 and 4 delivered | what is owed is [#202](https://github.com/eQuantic/equantic-ui/issues/202); the C15 spec stays in [`design/`](design/README.md) |
| `VSCODE-VISUAL-EDITOR-PLAN.md` | Track E — the visual editor in VS Code; phases 0–18 done, the decision of 2026-08-14 | the tiers are [#215](https://github.com/eQuantic/equantic-ui/issues/215); the design host is `src/eQuantic.UI.Design*`, the extension `extensions/vscode` |

Still standing, on purpose: [`NATIVE-GPU-ENGINE-PLAN.md`](NATIVE-GPU-ENGINE-PLAN.md) and
[`HANDOFF-FIDELITY-AUDIT.md`](HANDOFF-FIDELITY-AUDIT.md) hold design and open items that have not
yet become wiki pages or stories ([#204](https://github.com/eQuantic/equantic-ui/issues/204),
[#207](https://github.com/eQuantic/equantic-ui/issues/207)); the four track plans in flight are
cited by code comments and by each other.

## The board, as of 2026-09-22

Every issue on [project #11](https://github.com/orgs/eQuantic/projects/11), by parent. The board
is the live view; this snapshot is regenerated when the hierarchy changes shape. Closed items are
struck through. Nine epics now: the audit's four, the parity gaps, the tracks in flight, the audit
that continues, since 2026-09-22 the roadmap ahead, and since 2026-10-11 a phone's capabilities,
whose subtree is as of that day.

- [#157](https://github.com/eQuantic/equantic-ui/issues/157) One vocabulary, one door per node *(Epic)*
  - ~~[#161](https://github.com/eQuantic/equantic-ui/issues/161) A visitor per dispatch over the vocabulary~~ *(Feature)*
    - ~~[#177](https://github.com/eQuantic/equantic-ui/issues/177) S2 · Semantics.Walk becomes SemanticsVisitor~~ *(User Story)*
    - ~~[#178](https://github.com/eQuantic/equantic-ui/issues/178) S3 · EmailRealizer and WalkText become two visitors with one refusal set~~ *(User Story)*
    - ~~[#179](https://github.com/eQuantic/equantic-ui/issues/179) S7 · NodeKind generated for TypeScript, assertNever in the browser's switch~~ *(User Story)*
    - ~~[#180](https://github.com/eQuantic/equantic-ui/issues/180) S4 · WebRealizer.LowerNodeKind becomes WebLoweringVisitor~~ *(User Story)*
    - ~~[#181](https://github.com/eQuantic/equantic-ui/issues/181) S5 · LayoutEngine.MeasureCore becomes MeasureVisitor with MeasureState~~ *(User Story)*
    - ~~[#182](https://github.com/eQuantic/equantic-ui/issues/182) S6 · PhotonRealizer.EmitNode becomes EmitVisitor~~ *(User Story)*
    - ~~[#183](https://github.com/eQuantic/equantic-ui/issues/183) S8 · VocabularyCoverageTests is deleted~~ *(User Story)*
  - ~~[#162](https://github.com/eQuantic/equantic-ui/issues/162) Node shapes: SingleChildNode, the intrinsic questions, VisualNode.cs split~~ *(Feature)*
  - [#132](https://github.com/eQuantic/equantic-ui/issues/132) One transpiled set in the runtime, not two *(Feature)*
    - ~~[#184](https://github.com/eQuantic/equantic-ui/issues/184) Fold ButtonStyles into Button over Sizing; no generator entry, no runtime export~~ *(User Story)*
  - [#163](https://github.com/eQuantic/equantic-ui/issues/163) The vocabulary's TypeScript twins are emitted by eqc *(Feature)*
  - [#164](https://github.com/eQuantic/equantic-ui/issues/164) The transpiler's fences hold on every path *(Feature)*
    - [#146](https://github.com/eQuantic/equantic-ui/issues/146) 🐛 fix: a float that leaves a method is not rounded, so the twin keeps a double *(Bug)*
    - [#150](https://github.com/eQuantic/equantic-ui/issues/150) The no-model fallback has no route for [RuntimeProvided] types outside Primitives *(Task)*
    - [#253](https://github.com/eQuantic/equantic-ui/issues/253) ✅ test: eqc's own module list is unguarded, and a generator's stale output survives its configuration *(Bug)*
    - [#281](https://github.com/eQuantic/equantic-ui/issues/281) ♻️ refactor: a vocabulary type's implicit conversion should cross the seam *(Task)*
- [#158](https://github.com/eQuantic/equantic-ui/issues/158) Primitives carries only the vocabulary *(Epic)*
  - [#165](https://github.com/eQuantic/equantic-ui/issues/165) The Primitives diet *(Feature)*
    - [#185](https://github.com/eQuantic/equantic-ui/issues/185) Decide where the Code and Sheet editor models live *(User Story)*
    - [#186](https://github.com/eQuantic/equantic-ui/issues/186) Decide per-component theme slots on IAppTheme *(User Story)*
    - [#128](https://github.com/eQuantic/equantic-ui/issues/128) PaletteAudit ships in every bundle and every AOT image; it belongs in tests or an analyzer *(Task)*
    - [#129](https://github.com/eQuantic/equantic-ui/issues/129) The Photon* declaration attributes live in the neutral assembly; move them to Native.Hosting *(Task)*
    - ~~[#130](https://github.com/eQuantic/equantic-ui/issues/130) Two web words in the vocabulary's public API: Navigator.Go(href) and CookieConsent.PolicyHref~~ *(Task)*
    - ~~[#131](https://github.com/eQuantic/equantic-ui/issues/131) Primitives/Nodes holds nine files that are not nodes~~ *(Task)*
    - [#133](https://github.com/eQuantic/equantic-ui/issues/133) ImageOptimizationState is written by UseImageOptimization and read by nothing *(Bug)*
  - [#166](https://github.com/eQuantic/equantic-ui/issues/166) Geometry and semantics live in the vocabulary *(Feature)*
    - ~~[#187](https://github.com/eQuantic/equantic-ui/issues/187) A container semantic role unmutes Navigable and Overlay on Photon~~ *(User Story)*
  - [#167](https://github.com/eQuantic/equantic-ui/issues/167) The adapter's shadow leaves the tree *(Feature)*
    - [#214](https://github.com/eQuantic/equantic-ui/issues/214) Delete the compile-time evaluator and the documents that describe it, and the two plans that cite a roadmap that is not in docs/ *(User Story)*
- [#159](https://github.com/eQuantic/equantic-ui/issues/159) Hosts and realizers hold what Flutter splits *(Epic)*
  - [#168](https://github.com/eQuantic/equantic-ui/issues/168) PhotonHost split into its bindings *(Feature)*
  - [#169](https://github.com/eQuantic/equantic-ui/issues/169) The Element decision *(Feature)*
  - [#170](https://github.com/eQuantic/equantic-ui/issues/170) The truncation mark on DirectWrite *(Feature)*
  - [#171](https://github.com/eQuantic/equantic-ui/issues/171) The server writes CodeSurface *(Feature)*
  - [#172](https://github.com/eQuantic/equantic-ui/issues/172) A write-once page reaches data on both targets *(Feature)*
  - [#282](https://github.com/eQuantic/equantic-ui/issues/282) The SSR-to-client seam: one identity, one payload, one mount *(Feature)*
    - [#278](https://github.com/eQuantic/equantic-ui/issues/278) 🐛 fix: the hydration key names a component by its SIMPLE name, so two `Row`s share a net *(Bug)*
    - [#279](https://github.com/eQuantic/equantic-ui/issues/279) 🐛 fix: an escape-hatch page is served but never mounted — it has no client half *(Bug)*
- [#160](https://github.com/eQuantic/equantic-ui/issues/160) Instruments that fail, not warn *(Epic)*
  - ~~[#173](https://github.com/eQuantic/equantic-ui/issues/173) A public-surface baseline per shipped assembly~~ *(Feature)*
  - [#174](https://github.com/eQuantic/equantic-ui/issues/174) Culture fixtures assert the mapping, never the host *(Feature)*
    - [#147](https://github.com/eQuantic/equantic-ui/issues/147) 🐛 fix: two pins compare the host's ICU, not this repository's code *(Task)*
    - ~~[#188](https://github.com/eQuantic/equantic-ui/issues/188) Delete the unused CultureDataFactAttribute~~ *(Task)*
  - [#175](https://github.com/eQuantic/equantic-ui/issues/175) Sizing generated from the handoff's tokens.json *(Feature)*
  - ~~[#176](https://github.com/eQuantic/equantic-ui/issues/176) Release notes are written from the public-surface diff~~ *(Feature)*
  - [#217](https://github.com/eQuantic/equantic-ui/issues/217) The wiki's Diagnostics page is held to docs/DIAGNOSTICS.md by a test *(Task)*
  - ~~[#220](https://github.com/eQuantic/equantic-ui/issues/220) One type per file, with the exceptions named rather than assumed~~ *(-)*
  - [#273](https://github.com/eQuantic/equantic-ui/issues/273) ✅ test: nothing compares the Server's committed bundle against a fresh one, so it drifts silently *(Bug)*
  - [#277](https://github.com/eQuantic/equantic-ui/issues/277) ✅ test: boot.ts has no navigation harness, so the SPA path's state and metadata are unpinned *(Task)*
  - [#283](https://github.com/eQuantic/equantic-ui/issues/283) Wiki backfill: EQ2010, EQ2011, EQ2012 and EQ2111 rows, and the component-over-your-own-base section (EN + pt-BR) *(Task)*
  - [#285](https://github.com/eQuantic/equantic-ui/issues/285) The stand-in text measurer gives every inter-word space zero width in a rich paragraph, so its goldens are narrower than any shell draws *(Bug)*
  - [#286](https://github.com/eQuantic/equantic-ui/issues/286) Decide the headless-browser instrument: geometry and hit-testing measured in a real browser, not inferred from markup *(User Story)*
  - [#287](https://github.com/eQuantic/equantic-ui/issues/287) Require the CI status checks in the ruleset on main *(Task)*
- [#190](https://github.com/eQuantic/equantic-ui/issues/190) Flutter parity: the gaps that are work *(Epic)*
  - [#191](https://github.com/eQuantic/equantic-ui/issues/191) Layout protocol: LayoutBuilder, authorable constraints, custom layout delegates, a sliver contract *(Feature)*
  - [#192](https://github.com/eQuantic/equantic-ui/issues/192) State primitives: what stands where Flutter has ValueNotifier, ChangeNotifier and ListenableBuilder *(Feature)*
  - [#193](https://github.com/eQuantic/equantic-ui/issues/193) Motion: Hero, simulations beyond the spring, and what AnimatedBuilder means in a declarative model *(Feature)*
  - [#194](https://github.com/eQuantic/equantic-ui/issues/194) Pointer, gestures and focus: a raw-pointer wrapper, HitTestBehavior, custom recognizers, a focus object *(Feature)*
  - [#195](https://github.com/eQuantic/equantic-ui/issues/195) One text-editing protocol across hosts *(Feature)*
  - [#196](https://github.com/eQuantic/equantic-ui/issues/196) Platform and lifecycle: app-state observers, a single media query, multiple windows, embedded views, work hand-off *(Feature)*
  - [#197](https://github.com/eQuantic/equantic-ui/issues/197) Semantics and text direction: MergeSemantics, ExcludeSemantics, RTL *(Feature)*
- [#198](https://github.com/eQuantic/equantic-ui/issues/198) The tracks in flight *(Epic)*
  - [#199](https://github.com/eQuantic/equantic-ui/issues/199) Charts: slices 2–5 of the chart library *(Feature)*
    - [#200](https://github.com/eQuantic/equantic-ui/issues/200) Decide whether eQuantic.UI.Charts is implicit in the SDK or an opt-in package *(User Story)*
    - [#201](https://github.com/eQuantic/equantic-ui/issues/201) Decide when the chart wrappers go: at slice 5, or as slices 1–3 land *(User Story)*
  - [#202](https://github.com/eQuantic/equantic-ui/issues/202) Date pickers: the calendar's range mode, year grid, mobile tier, and a date-shaped FieldRule *(Feature)*
  - [#203](https://github.com/eQuantic/equantic-ui/issues/203) Style semantics: the fences to revisit when a screen demands them *(Feature)*
  - [#204](https://github.com/eQuantic/equantic-ui/issues/204) Photon engine: the open questions the plan still lists *(Feature)*
    - [#205](https://github.com/eQuantic/equantic-ui/issues/205) Strike the codename question in NATIVE-GPU-ENGINE-PLAN.md: Photon shipped under that name *(Task)*
    - [#284](https://github.com/eQuantic/equantic-ui/issues/284) Decide the Photon frame allocation budget: an eight-layer overlay frame allocates 78.1 KB against the 74 KB ceiling *(User Story)*
  - [#206](https://github.com/eQuantic/equantic-ui/issues/206) i18n: the fences of v1 to revisit — RTL and script coverage, three-form plurals, per-page catalogs *(Feature)*
  - [#207](https://github.com/eQuantic/equantic-ui/issues/207) Handoff fidelity: verify and fix the visible deviations *(Feature)*
  - [#215](https://github.com/eQuantic/equantic-ui/issues/215) Visual editor: the click-to-select tiers (Literal, Derived, Foreign) *(Feature)*
  - [#307](https://github.com/eQuantic/equantic-ui/issues/307) Desktop (Track W): the workstreams the plan still owes *(Feature)*
    - [#308](https://github.com/eQuantic/equantic-ui/issues/308) W4 · The macOS desktop surface: menus, tray, notifications, and every seam behind a capability *(User Story)*
    - [#309](https://github.com/eQuantic/equantic-ui/issues/309) W5 · The one proof packaging still owes: a notarized, stapled bundle from dotnet publish in CI, installed and relaunched by the updater *(User Story)*
    - [#310](https://github.com/eQuantic/equantic-ui/issues/310) W6 · Windows: UI Automation over the one semantics tree *(User Story)*
    - [#311](https://github.com/eQuantic/equantic-ui/issues/311) W6 · Linux shell — after M5, by decision *(User Story)*
    - [#312](https://github.com/eQuantic/equantic-ui/issues/312) W7 · The developer loop on simulators and emulators: one command per target, profiles the IDEs run, redeploy-on-save *(User Story)*
  - [#313](https://github.com/eQuantic/equantic-ui/issues/313) Email (Track M): the real-client matrix and HTML pins *(Feature)*
- [#208](https://github.com/eQuantic/equantic-ui/issues/208) The audit continues *(Epic)*
  - [#209](https://github.com/eQuantic/equantic-ui/issues/209) Measure the compiler's internals beyond file sizes *(Task)*
  - [#210](https://github.com/eQuantic/equantic-ui/issues/210) Measure the shells' own platform code *(Task)*
  - [#211](https://github.com/eQuantic/equantic-ui/issues/211) Measure the design host's DesignSession *(Task)*
  - [#212](https://github.com/eQuantic/equantic-ui/issues/212) Measure the Server's endpoint surface *(Task)*
  - [#213](https://github.com/eQuantic/equantic-ui/issues/213) Measure the TypeScript runtime's core/ and dom/ beyond the twins *(Task)*
- [#288](https://github.com/eQuantic/equantic-ui/issues/288) The roadmap ahead: phases and tracks not yet on the board *(Epic)*
  - [#289](https://github.com/eQuantic/equantic-ui/issues/289) Phase 7 · Global state: signals and context beyond component-local SetState *(Feature)*
  - [#290](https://github.com/eQuantic/equantic-ui/issues/290) Performance budgets enforced in CI: the web bundle and the Photon frame *(Feature)*
  - [#291](https://github.com/eQuantic/equantic-ui/issues/291) Real-time server push: [ServerEvent] over SignalR *(Feature)*
  - [#292](https://github.com/eQuantic/equantic-ui/issues/292) A typed programmatic Navigator: routes as types, not strings *(Feature)*
  - [#293](https://github.com/eQuantic/equantic-ui/issues/293) Debugging C# in the browser: statement-level source maps and a stack-trace smoke test *(Feature)*
  - [#294](https://github.com/eQuantic/equantic-ui/issues/294) A component test harness for app authors, and the variant matrix for every shipped component *(Feature)*
  - [#295](https://github.com/eQuantic/equantic-ui/issues/295) Track I · CodeEditor intelligence: completions, signature help and live diagnostics *(Feature)*
    - [#296](https://github.com/eQuantic/equantic-ui/issues/296) I1 · The completion model in Primitives: items, selection, the span a commit replaces *(User Story)*
    - [#297](https://github.com/eQuantic/equantic-ui/issues/297) I2 · Keys and the list in Components, placed at the caret from the editor's own metrics *(User Story)*
    - [#298](https://github.com/eQuantic/equantic-ui/issues/298) I3 · Signature help on `(`: the parameter panel over I1's plumbing and I2's placement *(User Story)*
    - [#299](https://github.com/eQuantic/equantic-ui/issues/299) Live diagnostics: squiggles as you type, without pressing Run *(User Story)*
  - [#300](https://github.com/eQuantic/equantic-ui/issues/300) Track F · F2 Wear OS: a round safe area, a size class below Compact, rotary input, swipe-to-dismiss *(Feature)*
  - [#301](https://github.com/eQuantic/equantic-ui/issues/301) Track F · F3 Android TV: the leanback manifest, an overscan-safe area, the 10-foot type scale, a focus ring readable from three metres *(Feature)*
  - [#302](https://github.com/eQuantic/equantic-ui/issues/302) Image decoding on the Android shell *(Feature)*
  - [#303](https://github.com/eQuantic/equantic-ui/issues/303) ListView with variable item extents: incremental measurement beyond the fixed-extent v1 *(Feature)*
  - [#304](https://github.com/eQuantic/equantic-ui/issues/304) Spreadsheet beyond v1: two-dimensional scroll, a formula engine, per-cell formatting, merges, frozen panes *(Feature)*
  - [#305](https://github.com/eQuantic/equantic-ui/issues/305) Inline marked-text rendering in code surfaces during IME composition *(Feature)*
  - [#306](https://github.com/eQuantic/equantic-ui/issues/306) A formal security hardening review, and CSP guidance the SDK writes for the developer *(Feature)*
- [#774](https://github.com/eQuantic/equantic-ui/issues/774) Device capabilities on the phones: one C# contract per capability, realized on Android and iOS *(Epic)*
  - [#775](https://github.com/eQuantic/equantic-ui/issues/775) D8 · ICamera on Android: a CameraPreview starts nothing on the one phone that lacks it *(Feature)*
  - [#776](https://github.com/eQuantic/equantic-ui/issues/776) D9 · ITextClipboard on the phones: a Copy button does nothing on Android and iOS *(Feature)*
  - [#777](https://github.com/eQuantic/equantic-ui/issues/777) D10 · Deep links on the phones: IDeepLinks and the app's URL scheme on Android and iOS *(Feature)*
  - [#778](https://github.com/eQuantic/equantic-ui/issues/778) D11 · Opening a link, a mail, a call or a map from a phone *(Feature)*
  - [#779](https://github.com/eQuantic/equantic-ui/issues/779) D12 · Four capabilities write a permission that no API uses: Contacts, Notifications, Microphone, PhotoLibraryAdd *(Bug)*
  - [#780](https://github.com/eQuantic/equantic-ui/issues/780) D13 · Sharing to other apps: a text, a link, an image or a file *(Feature)*
  - [#345](https://github.com/eQuantic/equantic-ui/issues/345) ✨ feat: haptic roles, fired by components on the moments they already have *(Feature)*
  - [#781](https://github.com/eQuantic/equantic-ui/issues/781) D14 · Notifications on the phones: local, scheduled and push *(Feature)*
  - [#782](https://github.com/eQuantic/equantic-ui/issues/782) D15 · Picking a document on a phone *(Feature)*
  - [#783](https://github.com/eQuantic/equantic-ui/issues/783) D16 · Device, app and power information at run time *(Feature)*
  - [#784](https://github.com/eQuantic/equantic-ui/issues/784) D17 · The camera grows up: front and back, torch, zoom, and video recording *(Feature)*
  - [#785](https://github.com/eQuantic/equantic-ui/issues/785) D18 · Reading QR codes and barcodes from the camera or a picture *(Feature)*
  - [#786](https://github.com/eQuantic/equantic-ui/issues/786) D19 · Finding faces and reading text in a picture or the live camera *(Feature)*
  - [#787](https://github.com/eQuantic/equantic-ui/issues/787) D20 · Saving a picture or a video into the person's library *(Feature)*
  - [#788](https://github.com/eQuantic/equantic-ui/issues/788) D21 · Choosing a contact, and reading the contact list when an app truly needs it *(Feature)*
  - [#789](https://github.com/eQuantic/equantic-ui/issues/789) D22 · Recording and playing sound *(Feature)*
  - [#790](https://github.com/eQuantic/equantic-ui/issues/790) D23 · The compass, the barometer and the other sensors beside IMotionSensor *(Feature)*
  - [#791](https://github.com/eQuantic/equantic-ui/issues/791) D24 · Decide augmented reality: what a 2D engine owes ARKit and ARCore *(Task)*
  - [#792](https://github.com/eQuantic/equantic-ui/issues/792) D25 · Every phone capability run on physical devices: an iPhone and two Android GPUs *(Task)*
  - [#795](https://github.com/eQuantic/equantic-ui/issues/795) On a physical iPhone, five capabilities hand Objective-C a callback the AOT compiler never prepared *(Bug)*
  - [#796](https://github.com/eQuantic/equantic-ui/issues/796) Built with the iOS 27 SDK, a Photon app does not launch: the iOS shell has no scene life cycle *(Bug)*
  - [#798](https://github.com/eQuantic/equantic-ui/issues/798) D26 · The Apple bridge: Swift connectors the SDK compiles and ships inside its own package *(Feature)*
  - [#799](https://github.com/eQuantic/equantic-ui/issues/799) D27 · The Android bridge: Kotlin connectors the SDK compiles and ships as an .aar *(Feature)*
  - [#800](https://github.com/eQuantic/equantic-ui/issues/800) D28 · An on-device language model in one C# contract, over Apple's Foundation Models and Gemini Nano *(Feature)*
  - [#801](https://github.com/eQuantic/equantic-ui/issues/801) D29 · Speech, translation and text tools on the device *(Feature)*
  - [#802](https://github.com/eQuantic/equantic-ui/issues/802) D30 · Assistants and agents can call the app: App Intents and AppFunctions from one C# declaration *(Feature)*
  - [#803](https://github.com/eQuantic/equantic-ui/issues/803) D31 · Home Screen surfaces, Live Activities and Live Updates fed from C# *(Feature)*
  - [#804](https://github.com/eQuantic/equantic-ui/issues/804) D32 · Android 17 from .NET 10: decide how the SDK reaches API 37, and measure what targeting it changes *(Task)*
  - [#805](https://github.com/eQuantic/equantic-ui/issues/805) D33 · Keep the platform catalog in the repository and refresh it after each WWDC and Google I/O *(Task)*
  - [#809](https://github.com/eQuantic/equantic-ui/issues/809) D34 · Track D on the roadmap: the phones, the native bridge and on-device AI *(Task)*

## How to add an entry

One file under [`ledger/`](ledger/README.md), named for the change and holding one list item: the
day and what happened, then the link that holds the evidence — a pull request, a release tag, an
issue, a document section. That folder's README has the shape. Never a line written into the
chronology above: every pull request used to add one at its end, so any two open ones conflicted
there on every merge (#892). A release folds the files in, oldest first
(`./scripts/fold-ledger.sh`), and `LedgerTests` compares the chronology with what the last fold
left.

When a plan's last slice lands, its dated lines go into the chronology at their dates, condensed,
and the plan is retired in the same pull request — unless code or another document cites it, in
which case the citation moves first. That is a deliberate change to the chronology itself, recorded
with `EQ_UPDATE_LEDGER=1` on `LedgerTests`. The board snapshot is regenerated when the hierarchy
changes shape, not on every issue.
