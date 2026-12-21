## 1. The failing proofs, on both producers

- [ ] 1.1 Add to `StyleAtomizerTests` the declarations measured in design.md (M3): the two
      `background-image:url("https://cdn.example.com/avatars/112789.png")` / `…/349192.png")` that both hash to
      `1atoroj`, and `…/u/77774366.png")`, which hashes to `display:none`'s `uydnfn`. Through one `StyleSink`, in both
      orders, assert that each element's class names a rule whose declaration is its own (read back from `Css` and
      `HidesAt`). Watch it fail on `main`.
- [ ] 1.2 Add the same cases to `style-atomizer.spec.ts` through `atomizeEntries`, reading each class's rule back from
      the CSSOM the registry wrote AND from `atomicDeclaration`: on `main` the two disagree (M4), and a test that read
      only `ruleTexts` would pass. Watch it fail.
- [ ] 1.3 Add a hydration case to the runtime suite: a served `eq-atomic` sheet in which the server named
      `display:none` first and the avatar took its probe; the runtime lowers the avatar first, then `display:none`;
      both must take the served names and insert no rule. Watch it fail.
- [ ] 1.4 Check: `dotnet test tests/eQuantic.UI.Web.Tests --filter StyleAtomizer` and
      `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`, each through `scripts/one-build-at-a-time.py`; record the
      three failures and their messages in the pull request.

## 2. The server's sink owns its names (C#)

- [ ] 2.1 `StyleAtomizer.AtomicClass(key, probe)`: probe 0 is today's name; probe n hashes `key + '\u0004' + n`,
      through the same `eq-_` escape.
- [ ] 2.2 `StyleSink` names every family (`ClassFor` with and without a state, `ClassForScrolled`) through one method
      that walks the probes and returns the first name that is free or owned by the key; `_rules` already holds the
      owner, so the comparison replaces `TryAdd`.
- [ ] 2.3 Prove 2.2 against the most plausible wrong fix: a sink that compares only the declaration and drops the
      family, which 1.1 must refuse with a `:hover|…` key colliding with a resting one (find the pair as M3 did).
- [ ] 2.4 Check: 1.1 passes, and every pin of the web suite (the component pins, `ComponentParityFixtureTests`, the
      atomic fixture) is unchanged byte for byte: no page of the suite collides, so no name moves.

## 3. The runtime's registry owns its names (TypeScript twin of 2)

- [ ] 3.1 `atomicRuleText(className, family, declaration)`: the one writer of a hashed rule's text, used by
      `ensureRule`, `atomizePseudo` and `atomizeScrolled` to insert, byte-identical per rule to `StyleSink.Css`.
      Extend the cross-pin fixture (`StyleAtomizerTests` writes it with `EQ_UPDATE_ATOMIC_FIXTURE=1`) with each
      family's rule text and with the colliding pair's probed names, and replay both in `style-atomizer.spec.ts`.
- [ ] 3.2 Adoption: read the served `eq-atomic` text once, before the first name is decided (today `registry()` is
      reached lazily, after `known` is consulted), into the set of its top-level rules. A served name is a key's when
      `atomicRuleText(name, …)` with `</` written `\3c /` (the twin of `StyleElementText.Of`) is in the set, and
      another key's for good otherwise.
- [ ] 3.3 One mint function with the probe walk of 2.2, used by `atomizeEntries`, `atomizePseudo` and
      `atomizeScrolled`; `ruleTexts` is written by the owner only; `atomizedByTheme` caches the owned answer.
- [ ] 3.4 `focusables.ts` asks the registry for the class of each scroller declaration when it queries, instead of
      hashing at module load.
- [ ] 3.5 Check: 1.2 and 1.3 pass, the whole runtime suite passes, and the conformance suite runs on both sides
      unchanged.

## 4. A gradient's id names one run (C# and its twin)

- [ ] 4.1 Find two gradient runs whose `GradientId` texts hash alike (as M3 found the avatars) and add a failing test
      on each producer: one page painting both must declare two definitions, each shape naming its own.
- [ ] 4.2 C#: `GradientSink` owns its ids by the run's text: `Add(VectorPaint) -> string` answers the owned id and
      replaces `Add(string, VectorPaint)`; `WebRealizer.GradientId` becomes internal. Where a drawing has no sink, its
      own run map (`WebRealizer.Gradients`) owns the ids, for the inline defs and the tile's standalone document.
      Record both moves in `eQuantic.UI.Web/PublicAPI.Unshipped.txt` with `./scripts/public-api.sh update` and read
      the diff; fix `UIExtensions` and `VectorGradientTests`.
- [ ] 4.3 TypeScript: `knownGradients` owns its ids the same way and adopts the served definitions' owners by
      comparing each with `gradientElement(id, run)` (design.md, Open questions 2: fall back to a served `data-` key
      only if the comparison fails against `vector-gradient.txt`); `drawingRuns` and `paintCss` take the owned id.
- [ ] 4.4 Check: 4.1 passes on both sides, the gradient fixture and the drawing pins are unchanged, and a sample page
      with gradients (`/charts`) hydrates without repainting a path.

## 5. The guard that keeps the rule

- [ ] 5.1 A test reads `src/eQuantic.UI.Web` and `src/eQuantic.UI.Runtime/src` and fails on a call to
      `StyleAtomizer.Hash`, `StyleAtomizer.AtomicClass`, `hashDeclaration` or `atomicClass` outside the registries,
      against a baseline that may only shrink, each entry with its reason (the element ids of design.md M1, citing
      their follow-up issue), regenerated only for a removal.
- [ ] 5.2 File the follow-up for the element ids under #1042 with `scripts/new-issue.py` (design.md, Open
      questions 1), and cite it in the baseline.
- [ ] 5.3 Check: the guard fails when a scratch call to `hashDeclaration` is added to a lowering, naming the file and
      line, and passes on the tree.

## 6. The cost, measured against the real thing

- [ ] 6.1 Measure the served runtime with `EQ_UPDATE_RUNTIME_BUDGET=1` on the budget test, which writes this branch's
      delta under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`, saying what the bytes bought; compare it
      with design.md's estimate (M6, about 265 bytes) and explain a gap.
- [ ] 6.2 Time a re-render of the benchmark's grid (`BenchBoard`, #2284) before and after: the probe runs only on a
      miss of the per-theme cache, so the steady state must not move.
- [ ] 6.3 Check: build and serve `samples/DefaultUIDashboard`; fetch its 35 pages and compare each served
      `eq-atomic` sheet and its markup with `main`'s (the same bytes, design.md M5); open `/`, `/table`, `/sheet` and
      `/charts` in a browser and confirm each hydrates without a repaint.

## 7. Documentation

- [ ] 7.1 The wiki's styling page, in every language it is written in: one paragraph saying that a class names one
      declaration and a source from data cannot take another's rule, under the version mark of the release this
      ships in, on a wiki branch named like this pull request's.
- [ ] 7.2 A ledger entry under `docs/ledger/`, citing #1947.
- [ ] 7.3 Search `../equantic-web` for a sentence about class names or hashing, and open its pull request where one no
      longer holds.
- [ ] 7.4 Archive the change with `openspec archive a-class-is-owned-by-its-declaration --yes` before the merge.
