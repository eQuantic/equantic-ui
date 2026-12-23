## 1. The failing proofs, on both producers

- [x] 1.1 Add to `StyleAtomizerTests` the declarations measured in design.md (M3): two image sources that share a
      name, and one that takes the name of `display:none` (the concrete cases are handed to the implementer with the
      issue, and live only in the tests). Through one `StyleSink`, in both
      orders, assert that each element's class names a rule whose declaration is its own (read back from `Css` and
      `HidesAt`). Watch it fail on `main`.
- [x] 1.2 Add the same cases to `style-atomizer.spec.ts` through `atomizeEntries`, reading each class's rule back from
      the CSSOM the registry wrote AND from `atomicDeclaration`: on `main` the two disagree (M4), and a test that read
      only `ruleTexts` would pass. Watch it fail.
- [x] 1.3 Add a hydration case to the runtime suite: a served `eq-atomic` sheet in which the server named
      `display:none` first and the avatar took its probe; the runtime lowers the avatar first, then `display:none`;
      both must take the served names and insert no rule. Watch it fail.
- [x] 1.4 Check: `dotnet test tests/eQuantic.UI.Web.Tests --filter StyleAtomizer` and
      `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`, each through `scripts/one-build-at-a-time.py`; record the
      three failures and their messages in the pull request.

## 2. The server's sink owns its names (C#)

- [x] 2.1 `StyleAtomizer.AtomicClass(key, probe)`: probe 0 is today's name; probe n hashes `key + '\u0004' + n`,
      through the same `eq-_` escape.
- [x] 2.2 `StyleSink` names every family (`ClassFor` with and without a state, `ClassForScrolled`) through one method
      that walks the probes and returns the first name that is free or owned by the key; `_rules` already holds the
      owner, so the comparison replaces `TryAdd`.
- [x] 2.3 Prove 2.2 against the most plausible wrong fix: a sink that compares only the declaration and drops the
      family, which 1.1 must refuse with a `:hover|…` key colliding with a resting one (find the pair as M3 did).
- [x] 2.4 Check: 1.1 passes, and every pin of the web suite (the component pins, `ComponentParityFixtureTests`, the
      atomic fixture) is unchanged byte for byte: no page of the suite collides, so no name moves.

- [x] 2.5 A key is read once however many names it walks (`HashState`, `HashName`, in both twins): keys that share a
      hash share every probe, since FNV goes on from the same 32 bits, so a walk that hashed its key again at every step
      cost the square of their number times their length. Measured in a script of the two walks: 1,000 keys of 2,048
      characters took 9,039 ms hashing whole and 92 ms going on from the state, with the same names. Each registry also
      keeps the name it gave a rule, so a rule met before walks nothing, and the runtime finds a served name by its
      rule's content instead of comparing the key under every name. The runtime's test fails with the key hashed again
      (7,510 ms against its bound); the C# one is run against the same wrong version by the pull request's proof.
- [x] 2.6 A hash's walk goes on from where its last key stopped (`NameProbes`, in both twins, the one walk of the class
      and the gradient registries), so n keys that share a hash take n steps between them. The runtime's test counts
      them: 10,003 names offered for 10,000 keys, and 50,034,962 with every walk from probe 0.
- [x] 2.7 The classes written by hand that a hash can spell are owned before anything is named (`HandWrittenClasses`,
      `HAND_WRITTEN_CLASSES`), with a guard that reads the sources for one the list lacks. The runtime's nine cases, one
      a class, fail with the list left out.

## 3. The runtime's registry owns its names (TypeScript twin of 2)

- [x] 3.1 `atomicRuleText(className, family, declaration)`: the one writer of a hashed rule's text, used by
      `ensureRule`, `atomizePseudo` and `atomizeScrolled` to insert, byte-identical per rule to `StyleSink.Css`.
      Extend the cross-pin fixture (`StyleAtomizerTests` writes it with `EQ_UPDATE_ATOMIC_FIXTURE=1`) with each
      family's rule text and with the colliding pair's probed names, and replay both in `style-atomizer.spec.ts`.
- [x] 3.2 Adoption: read the served `eq-atomic` text once, before the first name is decided (today `registry()` is
      reached lazily, after `known` is consulted), into the set of its top-level rules. A served name is a key's when
      `atomicRuleText(name, …)` with `</` written `\3c /` (the twin of `StyleElementText.Of`) is in the set, and
      another key's for good otherwise.
- [x] 3.3 One mint function with the probe walk of 2.2, used by `atomizeEntries`, `atomizePseudo` and
      `atomizeScrolled`; `ruleTexts` is written by the owner only; `atomizedByTheme` caches the owned answer.
- [x] 3.4 `focusables.ts` asks the registry for the class of each scroller declaration when it queries, instead of
      hashing at module load.
- [x] 3.5 Check: 1.2 and 1.3 pass, the whole runtime suite passes, and the conformance suite runs on both sides
      unchanged.
- [x] 3.6 The served gates are known by their whole names and never adopted by content, and every served name is read
      from its rule's selector alone. The cross-pin fixture holds two sheets with gates, written by the C# sink. The
      runtime's tests fail with the gates adopted by content (`display:none` answered `eq-vx840`) and with the names
      scanned out of the whole text (the rules of a gate the text only spells were never written).

## 4. A gradient's id names one run (C# and its twin)

- [x] 4.1 Find two gradient runs whose `GradientId` texts hash alike (as M3 found the avatars) and add a failing test
      on each producer: one page painting both must declare two definitions, each shape naming its own.
- [x] 4.2 C#: `GradientSink` owns its ids by the run's text: `Add(VectorPaint) -> string` answers the owned id and
      replaces `Add(string, VectorPaint)`; `WebRealizer.GradientId` becomes internal. Where a drawing has no sink, its
      own `GradientSink` owns the ids, for the inline defs and the tile's standalone document.
      Record both moves in `eQuantic.UI.Web/PublicAPI.Unshipped.txt` with `./scripts/public-api.sh update` and read
      the diff; fix `VectorGradientTests`.
- [x] 4.3 TypeScript: `GradientRegistry` owns its ids the same way and adopts the served definitions' owners by
      comparing each with `gradientElement(id, run)` (design.md, Open questions 2: fall back to a served `data-` key
      only if the comparison fails against `vector-gradient.txt`); `drawingShapes` and `paintCss` take the owned id.
- [x] 4.4 Check: 4.1 passes on both sides, the gradient fixture and the drawing pins are unchanged, and a sample page
      with gradients (`/charts`) hydrates without repainting a path.

## 5. The guard that keeps the rule

- [x] 5.1 A test reads `src/eQuantic.UI.Web` and `src/eQuantic.UI.Runtime/src` and fails on a call to
      `StyleAtomizer.Hash`, `StyleAtomizer.AtomicClass`, `hashDeclaration` or `atomicClass` outside the registries,
      against a baseline that may only shrink, each entry with its reason (the element ids of design.md M1, citing
      their follow-up issue), regenerated only for a removal.
- [x] 5.2 The follow-up for the element ids is [#2607](https://github.com/eQuantic/equantic-ui/issues/2607), under #203 (#1042 is closed); the guard's baseline cites it.
- [x] 5.3 Check: the guard fails when a scratch call to `hashDeclaration` is added to a lowering, naming the file and
      line, and passes on the tree.

## 6. The cost, measured against the real thing

- [x] 6.1 Measure the served runtime with `EQ_UPDATE_RUNTIME_BUDGET=1` on the budget test, which writes this branch's
      delta under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`, saying what the bytes bought; compare it
      with design.md's estimate (M6, about 265 bytes) and explain a gap.
- [x] 6.2 Time a re-render of the benchmark's grid (`BenchBoard`, #2284) before and after: the probe runs only on a
      miss of the per-theme cache, so the steady state must not move. Counted instead of timed: V8's precise coverage
      reads 2,509,321 calls a click on both builds, in three rounds of 30 clicks. The clock could not answer it on the
      machine it ran on: `main` against itself differed by 2 to 3%, and the change by 3 to 4%.
- [x] 6.3 Check: build and serve `samples/DefaultUIDashboard`; fetch its 35 pages and compare each served
      `eq-atomic` sheet and its markup with `main`'s (the same bytes, design.md M5); open `/`, `/table`, `/sheet` and
      `/charts` in a browser and confirm each hydrates without a repaint.
      Measured: the 36 routes give the same bytes once what each build stamps is set aside (the nonce, the build's
      id, the commit, a chunk's hash), and eight of them hydrate with the same mutations, no warning and no error.

## 7. Documentation

- [x] 7.1 The wiki's styling page, in every language it is written in: one paragraph saying that a class names one
      declaration and a source from data cannot take another's rule, under the version mark of the release this
      ships in, on a wiki branch named like this pull request's.
- [x] 7.2 A ledger entry under `docs/ledger/`, citing #1947.
- [x] 7.3 Search `../equantic-web` for a sentence about class names or hashing, and open its pull request where one no
      longer holds.
- [x] 7.4 Archive the change with `openspec archive a-class-is-owned-by-its-declaration --yes` before the merge.
