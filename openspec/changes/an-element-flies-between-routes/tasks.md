## 0. Before starting

- [ ] 0.1 #1559 / PR #2358 is on `main` (`openspec/specs/motion/spec.md`, `CurveSimulation`, `ValueAnimation`, `AnimatedBuilder`, `WebFrameTicker` subscribers); this branch is merged with that `main` before any code
- [ ] 0.2 Edgar's answers to the design's open questions 1 (the motion role) and 5 (notice or exception) are in the design; the others may stay open

## 1. The vocabulary: the rules, written once

- [ ] 1.1 `Rect.Lerp(Rect a, Rect b, float t)` on `Rect` (`Geometry/Geometry.cs`), and `Rect.lerp` on its hand-written twin (`shared/value-types.ts`), rounding each operation with `Math.fround`
- [ ] 1.2 `HeroFlight` in `eQuantic.UI.Primitives/Motion`, client code and `[TwinIsTranspiled]`: the departed box, a `CurveSimulation` from 0 to 1 over the motion, its start, the in-flight box at a time given the destination's box at that time, done, and Reduce Motion's fade
- [ ] 1.3 `HeroFlights` beside it, `[TwinIsTranspiled]`: a commit's departures and arrivals in, the flights to start and to end out, by the five rules of the design's decision 2, with the duplicate said through `DevelopmentNotices`
- [ ] 1.4 The `Hero` node (`Nodes/Hero.cs`, a `SingleChildNode`, `NodeKind` `"hero"`, the enum value appended), its factory in `UI`, its entry in the runtime's mirror of the vocabulary (`shared/nodes.ts`, the generated node kinds), and the `PublicAPI.Unshipped.txt` lines read before they are committed
- [ ] 1.5 Prove on both sides with the conformance suite executed in .NET and in the browser: `Rect.Lerp`'s measured case (`1186.7366f`), and every commit of the `motion` delta's "decided once" requirement through `HeroFlights` and `HeroFlight`; it fails with a twin that lerps in double, with a matcher that flies a Hero whose position stayed, with one that counts a Hero with an empty box, and with a divert that restarts from the departed box

## 2. Photon: the C# realizer

- [ ] 2.1 A `HeroState` on the Hero's position (`eQuantic.UI.Native.Framework/NodeState`); its disposal reports a departure with the window box the paint walk last recorded
- [ ] 2.2 The emit pass (`EmitVisitor`): a Hero is layout-transparent; it records its window box every frame; an arriving Hero of a flight paints into a builder of its own the first frame (the `RecordCopy` rule of #1537: at rest, outside every clip, nothing that remembers) and nothing into the frame's, while its input regions and semantics stay where it stands
- [ ] 2.3 The host (`PhotonHost`, `PhotonRealizer`): after the frame's build, `HeroFlights` with the frame's departures and arrivals; each live flight's picture drawn after the page and its overlay layers, scaled uniformly to cover the in-flight box and clipped to it; the frames kept coming while a flight lives; Reduce Motion read as `MotionScope.Reduced` is
- [ ] 2.4 Prove through a `PhotonHost` stepped in time (`RenderFrame(builder, timeMs)`): every scenario of the delta that names Photon, each failing with the most plausible wrong change (the destination read once at the start, the picture scaled per axis, the picture drawn under an open sheet, the arriving Hero drawn at its place during the flight, its input region dropped)
- [ ] 2.5 Check against the real thing: `PhotonDesktop`'s list-to-detail (task 4.2) run in the macOS desktop shell, the flight watched both ways and with Reduce Motion on in the system settings

## 3. The web: the server's lowering and the runtime's twin

- [ ] 3.1 The C# lowering (`WebLoweringVisitor.Interaction.cs`) and its TypeScript twin (`shared/lowering/interaction.ts`) lower a Hero to its child alone, with no wrapper and no attribute; the web realizer's parity fixture pins both
- [ ] 3.2 A `heroes` module in the runtime (`shared/heroes.ts`): the `HeroState` on the position holding the element its child lowered to; the read of every mounted Hero's box before a commit, in one read pass and only when a Hero is mounted; the departure from the state's `dispose`; the arrivals read after the commit; `HeroFlights` asked; adoption at hydration starting nothing
- [ ] 3.3 The seams, every reconcile entry the runtime has: the render flush (`core/render-scheduler.ts`), the navigation's swap (`navigateToPage` in `src/eQuantic.UI.Sdk/Resources/boot.ts`, both the `LayoutHost.show` and the `mountReconcile` branches), and the per-node commits (`animated-builders`, `layout-builders`); a runtime spec lists them and fails naming an entry that runs a reconcile without the seam
- [ ] 3.4 The flight: a clone of the arriving element (ids stripped, each `<canvas>`'s pixels copied, the destination's custom properties and inherited text properties copied onto the wrapper) in a layer at the end of the document that takes no pointer, is hidden from assistive technology and is shown above every layer the page has, the browser's top layer included; driven by `HeroFlight` on the `WebFrameTicker` with one read of the destination and one write per frame; the arriving element at opacity 0 until it lands; `prefers-reduced-motion` read on every frame, as #1559's builders read it
- [ ] 3.5 Prove on a held frame clock in the runtime's specs (a stubbed `requestAnimationFrame` and a fixed `getBoundingClientRect`): every scenario of the delta that names the browser, each failing with the most plausible wrong change (a box read after the commit for the departure, the destination read once, `visibility: hidden` on the arriving element, a flight started at hydration, a seam missing from the navigation's `LayoutHost.show` branch)
- [ ] 3.6 Check against the real thing: `DefaultUIDashboard`'s `/gallery` → `/gallery/{id}` (task 4.1) in a real browser (a Playwright test in `tests/e2e`, and Safari or Firefox by hand), forward, back, a back pressed mid-flight, a narrow window where the layout's adaptive arms both hold the page, and with Reduce Motion on; the frame cost of a flight read from the browser's performance trace and written in the pull request

## 4. The samples

- [ ] 4.1 `DefaultUIDashboard`: a `/gallery` page of pictures, each item a `Hero($"photo-{id}", …)` pressed to navigate, and a `/gallery/{id:int}` page whose header is the matching Hero; both reached from the sidebar
- [ ] 4.2 `PhotonDesktop`: the same gallery as a list-to-detail screen switch in the Studio, written with the same components as 4.1 where the samples already share screens
- [ ] 4.3 Check against the real thing: both samples built and run (`dotnet build samples/DefaultUIDashboard`, `dotnet build samples/PhotonDesktop`), the flight seen on each, and `./scripts/capture-readme.sh` run for any README picture whose screen the gallery changes

## 5. Parity, documentation and the ledger

- [ ] 5.1 `docs/FLUTTER-PARITY.md`: the `Hero` / shared element row reads SAME with the design's decision 7 text; `FlutterParityPinTests` probes `Hero` in the public surface instead of its absence
- [ ] 5.2 The wiki's `WriteOnceComponents` page (where `LoopMotion`, `Presence` and `AnimatedBuilder` are), in every language it is written in, under the version mark of the release it ships in: the node, the rules, the same-position limit and its key, Reduce Motion
- [ ] 5.3 One ledger entry citing #1561, as a file of its own under `docs/ledger/`
- [ ] 5.4 Check against the real thing: the docs guards run against the wiki's branch of the same name (`EQ_WIKI_DIR` pointed at a worktree of it), and the parity pin passes with the row read from the file

## 6. Proof and archive

- [ ] 6.1 The full local suites, `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`, the conformance suite, the served runtime's budget (`served-runtime.json`) with its growth explained, and the samples (`DefaultUIDashboard`, `PhotonDesktop`, `WalletMobile`) build and pass
- [ ] 6.2 `./scripts/check-openspec.sh`, then `openspec archive an-element-flies-between-routes --yes`
