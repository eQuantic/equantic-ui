## 1. The vocabulary and the manager's decision

- [ ] 1.1 `TraversalDirection` (`Up`, `Right`, `Down`, `Left`), its value pinned by `EnumValueAbiTests` and its union
      written by the enum generator
- [ ] 1.2 `FocusNode.FocusInDirection`, `FocusScopeNode.DirectionalTraversalEdgeBehavior` (`Stop` by default), and
      the request a move by direction asks, chained as `NextFocus` chains
- [ ] 1.3 `new FocusManager(leavesViewAtRoot, boundsOf)` and the decision: candidates, band, distances, stable order,
      entry, the three edges, the modal scope, and the history with its two rules
- [ ] 1.4 Cases of `focus-traversal.fixture.json` for each direction, the band, the out-of-band pick, entry, each
      edge, the modal scope, the history (undone, crossed axis, a press between, a wrap, a stop gone) and four arrows
      before one write, run by `FocusTraversalFixtureTests` on the C# manager and by `focus-traversal.spec.ts` on its
      transpiled twin, each failing with the decision taken out

## 2. The scope's knob and the realizers

- [ ] 2.1 `FocusScope(directionalTraversalEdgeBehavior:)` and `UI.FocusScope`, written onto the scope by Photon's
      `EmitVisitor.Focus` and the web's `shared/lowering/focus.ts`, with its entry in the component parity fixture
- [ ] 2.2 Photon: the host's `FocusPlace` keeps the stop's box, and the manager is made with it; `FocusNodeHostTests`
      moves the focus by direction through a real host
- [ ] 2.3 Web: the driver makes the manager with a function that reads an element's box; `focus-manager.spec.ts`
      holds that Tab and a report read no box, and that an arrow reads only its scope's

- [ ] 2.4 `KeyChord.ArrowRight` and `KeyChord.ArrowLeft`, on the C# record and its twin, pressed by the keypad on both
      targets

## 3. The sample

- [ ] 3.1 The dashboard's Focus screen gains a keypad whose arrows call `FocusInDirection`
- [ ] 3.2 `tests/e2e/tests/focus.spec.ts` drives the keypad in Chromium, and `FocusNodeHostTests` drives the same
      screen through the Photon host, with the same keys and the same landings

## 4. Documentation and records

- [ ] 4.1 `docs/FLUTTER-PARITY.md` §5: the `FocusNode` row names `FocusInDirection` and the history's two differences
- [ ] 4.2 The wiki's `Interaction` page in its five languages, and the focus line of `Upgrading` (en, pt-BR) under
      0.3.0-preview.2
- [ ] 4.3 A ledger entry under `docs/ledger/` citing #1898
- [ ] 4.4 The public surface (`PublicAPI.Unshipped.txt`), the transpiled pins, the served runtime's budget and the
      documents' records, regenerated and read
- [ ] 4.5 Every suite, the conformance suite whole, and the e2e specs, on the branch merged with main
