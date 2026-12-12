# Tasks

The order is the dependency order: the failing tests on every side first, then the vocabulary's merge, then
the web's two producers together (the C# and its TypeScript twin in the same group), then measurement, then
Photon and the email, then the documentation. Each group ends with the check that proves it against the real
thing. Every fix is proved as docs/PROVING.md says: the test fails without the fix, and with the most plausible
wrong one (named in each task).

The shared fixture theme for every test below is `SubtreeFacesTheme`, in `tests/Shared/`. It is the app's theme
with `TextFamily => new("Fraunces")` and `MonoFamily => new("Victor Mono")`, plus a shipping variant whose text
family carries one `FontFile` from the test assets. The app's theme names neither face, or names others, per
case.

## 1. The failing tests, before any fix

- [x] 1.1 C# web (`tests/eQuantic.UI.Web.Tests/SubtreeThemeFacesTests.cs`): `WebRealizer.Lower` of
  `new Theme(subtree, Column(Text("a"), Text("b", mono: true)))` under an app theme with other faces. Assert that
  the column's own element carries `eq-face-scope` and the two atomic classes, whose rules in the render's atomic
  sheet are `--eq-font-family:"Fraunces", system-ui, -apple-system, sans-serif` and
  `--eq-font-mono:"Victor Mono", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace`. Assert that no
  wrapper element was added. Each case below runs both with a frame (`LowerFrame`) and without one, since
  `LowerUnder` today runs only without a frame.
  Cases: equal faces write nothing (the whole tree equals the same tree without the `Theme`); a theme naming no
  text face under an app that names one writes `--eq-font-family` with the fallback alone; nested themes on the
  same element let the nearest win, with one class per variable; a child that is a mono `Text` keeps its own
  `font-family` class; a `Theme` whose child lowers to nothing writes nothing.
- [x] 1.2 C# head (`SubtreeThemeFacesTests`, through the served document as `ShippedFamilyBridgeTests` does): a
  page whose only use of a shipped family is a subtree theme declares its `@font-face` in the page's head. The
  same page with the `Theme` removed declares nothing extra.
- [x] 1.3 The parity fixture (`ComponentParityFixtureTests`): add the cases `theme-faces-differ`,
  `theme-faces-equal`, `theme-faces-nested` and `theme-faces-mono-child`. Regenerate with
  `EQ_UPDATE_PARITY_FIXTURE=1`, and read the diff: only the new cases may appear.
- [x] 1.4 Vitest replay (`component-parity.spec.ts`): build the same four trees with
  `new Theme({ ...photonTheme-derived theme, textFamily, monoFamily }, …)` and replay them. They fail against the
  fixture until group 3 lands.
- [x] 1.5 Vitest, the client alone (`shared/subtree-theme-faces.spec.ts`):
  - a component under the `Theme` that rebuilds (a `setState`) and is lowered again alone (`relowerBuilt`) keeps
    the scope on its root;
  - a component under the `Theme` whose child later gains a nested `Theme` with other faces is not patched
    alone (`reachedInto`), and the whole render carries one class per variable;
  - `declareFamily` runs for the subtree's shipped family the first time the `Theme` lowers.
  Wrong fix to refute: the scope written as an inline `style` tail. The rebuild case must fail with it.
- [x] 1.6 Photon (`tests/eQuantic.UI.Native.Engine.Tests` or `Native.Testing.Tests`, with a recording
  measurer): a `Text` and a mono `Text` under `new Theme(subtree, …)` are measured and painted with
  `Family = "Fraunces"` and `"Victor Mono"`. Record the answer today first: if Photon already honours them, as
  #2300 says, write it in design.md and drop group 5. The reading in design.md says it does not.
- [x] 1.7 Measurement, both twins: `CodeBlock.MetricsFor(context, …)` for a position under the `Theme` hands the
  measurer a style whose family is "Victor Mono". In C#, use a recording measurer on a live owner. In vitest,
  spy on `measurePhotonText`'s canvas `font`. Add one case with NO subtree, an app theme with a `MonoFamily`, on
  Photon: today it measures the platform face (design.md, D5).
  Wrong fix to refute: resolving the face in the owner's context, which answers the app's theme. The subtree
  case must fail with it.

## 2. The vocabulary's merge

- [x] 2.1 `EffectiveTypeStyle.Resolve(Text, IAppTheme theme, IAppTheme faces, ContentStyle? around)` and
  `Resolve(TextEntry, IAppTheme theme, IAppTheme faces)`: the role from `theme`, the face from `faces`.
  `Resolve(TextRun, TypeStyle, IAppTheme)` keeps its shape, and its callers pass the faces theme. No overload
  keeps the old shape. Update every caller: Photon's measure and emit, `PhotonHost`, the email, and the tests.
- [x] 2.2 `ComponentContext.MeasureText` and `MonoAdvance` (C#, `UiComponent.cs`): resolve
  `style.WithThemeFace(Theme)` once, in the context that asks. Then hand the resolved style to the owner's
  measurer through a member that does not resolve again, so the owner cannot apply the app's face to a style
  the subtree left unnamed.
- [x] 2.3 `./scripts/public-api.sh update` for Primitives, then read the diff: two `*REMOVED*` lines and two new
  signatures, nothing else.
- [x] 2.4 Check: `dotnet build` of the solution through the wrapper, with zero warnings, and the Primitives tests.

## 3. The web: the C# producer and its TypeScript twin

- [x] 3.1 `TokenCss.FaceVariable(string? usableName, bool mono)` (internal): `"name", <fallback>` or the fallback
  alone. `ThemeStylesheet` writes its two `:root` declarations through it, so a `:root` line and a scope's class
  share one writer. The TS twin is `faceVariable` in `lowering/text.ts`, character for character.
- [x] 3.2 `StyleAtomizer` (C#) and `style-atomizer.ts`: `--eq-font-family` and `--eq-font-mono` atomize as
  declarations, from one named list on each side (`ThemeFaceVariables`). Every other `--*` stays inline. Update
  the summary that says custom properties are tier 3.
- [x] 3.3 `ThemeStylesheet`: write `:where(.eq-face-scope) { font-family: var(--eq-font-family, <SansFallback>) }`,
  so it has zero specificity and every class that names a face wins over it.
- [x] 3.4 `WebLoweringVisitor`: a field holding the faces in effect (usable text and mono names), initialised from
  the context's theme, then set and restored around a `Theme`'s child, as `ReadAs` does for the direction. Do it
  with a frame and without one. When the `Theme`'s faces differ from those in effect, and the child's element
  does not already carry `eq-face-scope`, write the whole scope (the class and both variables) and add every
  shipped family of the theme to `_channels.Faces`. Update `LowerText`'s comment, which says the client cannot
  read the theme.
- [x] 3.5 `lowerInherited` (TS): the same decision, with `LoweringContext.faces` (the theme whose faces are in
  effect, absent meaning the active theme) set for the child and recorded in the lowering's inputs. Write with
  `prependClass` and `mergeAtomicDeclaration`, call `reachedInto(child)` whenever the decision read the child,
  and call `declareFamily` for each shipped family.
- [x] 3.6 Check: tests 1.1 to 1.5 pass. The whole parity fixture replays in vitest
  (`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`). The Web tests pass, and no other pin moved.
  Then the real thing, twice:
  - SSR, hydration and a re-render on a served page: add a page with a subtree theme that names a shipped family
    to `tests/HydrationSite`, and a `HydrationAssertTests` case that serves it, hydrates it, re-renders it and
    finds no diverged subtree, the scope on the same element and the family in the head.
  - A real browser: a Playwright spec in `tests/e2e` (`subtree-faces.spec.ts`), on a route of the dashboard
    sample made for the suite (as `/i18n` serves `direction.spec.ts`). It reads the computed `font-family` of a
    text and of a code run inside the section after load and after an interaction that re-renders, and checks
    that `document.fonts.check` holds the shipped family.
  The served page is `tests/HydrationSite`'s `/branded` (`HydrationAssertTests.APageWithASectionThatNamesItsFaces_Hydrates_WithTheScopeAndItsFaceDeclared`).
  The real browser is covered by the real-browser check in the PR and by #2210's cross-target goldens; no
  Playwright spec, since CI does not run `tests/e2e`.

## 4. Measurement on the web

- [x] 4.1 `ComponentContext.measureText` and `monoAdvance` (`photon-context.ts`): the twin of 2.2. Resolve
  against `this.theme`, then measure through the owner's measurer without resolving again.
- [x] 4.2 `measurePhotonText(text, style, typeScale, faces)`: the stack behind a named family, and the whole
  stack when none is named, is the `:root` value the document declares when `faces` is the active theme (as
  today, so an app's own `:root` override is still measured), and `faceVariable(faces…)` otherwise.
  `dependOnFamily` follows `faces`. The plain-literal context in `core/component.ts` passes the active theme.
- [x] 4.3 Check: 1.7 passes in vitest. In the e2e route from 3.6, a `CodeEditor` under the subtree theme
  places its caret at the column a click lands on. Playwright reads it in a real browser: the caret's left edge
  equals the measured advance times the column, within a pixel, with the subtree's mono face loaded.
  Covered by the real-browser check in the PR and by #2210's cross-target goldens; no Playwright spec, since CI
  does not run `tests/e2e`.

## 5. Photon

- [x] 5.1 `MeasureVisitor`: a `_faces` field (the theme whose faces are in effect, the host's at the root), set
  around a `Theme`'s child in `Visit(InheritedComponent)` and restored after it. `MeasureVisitor.Text.cs` and
  `.Intrinsics.cs` pass it to `Resolve`.
- [x] 5.2 `EmitState` gains `Faces`. `EmitVisitor.Visit(InheritedComponent)` descends with
  `s with { Faces = theme.Value }` for a `Theme`, and `EmitText`, `EmitEntry` and the runs pass it.
- [x] 5.3 `PhotonHost` (the field's caret and hit test, lines near 1102 and 1759): resolve the field's face
  against the nearest `Theme` of the field's element, through its position's context.
- [x] 5.4 Check: 1.6 and the Photon half of 1.7 pass. Then the real thing: a golden of the PhotonDesktop sample
  (or the `Native.Testing` harness on the Metal backend) with a subtree theme naming a shipped family. Look at it,
  and run it on a macOS shell where the family is not installed, so the face is the shipped one.
  Done as `MetalParityTests.ASectionsShippedFace_IsPaintedByMetal_AsTheReferencePaintsIt`: CoreText registers the
  test face (installed nowhere) from the test assembly, Metal paints the frame within the Reference's tolerance,
  and the line's ink is the section's face (71 ink columns when the face is taken back to the host theme's).

## 6. The email

- [x] 6.1 `EmailWalk` carries the faces theme across `Visit(InheritedComponent)`, and `EmailVisitor` passes it to
  `Resolve`. Already honoured; no change: the walk hands a `Theme`'s child to `Under(theme.Value)` (design.md, D6).
- [x] 6.2 Check: an `EmailRealizerTests` case where a text under a subtree theme is written with the subtree's
  `font-family` inline. Then render the email sample and read the HTML.
  The pin is `EmailRendererTests.ATextUnderASectionThatNamesItsFaces_IsWrittenInThem`, through `EmailRenderer.Render`;
  `samples/` holds no email sample.

## 7. Documentation, ledger, archive

- [x] 7.1 The wiki, on a wiki branch named `fix/a-subtree-theme-names-its-own-faces`, in five languages
  (`WriteOnceComponents.md` and `locale/{pt-BR,es,fr,de}/WriteOnceComponents-<culture>.md`). The bullet on
  `new Theme(value, child)` says that the faces of the text below follow the subtree's theme on every target,
  and that a role's size and a text's default colour still follow the app's. Use the version mark of the
  release it ships in.
- [x] 7.2 Same branch, `Styling.md` and its four translations, "The code face": `MonoFamily` on the theme (the
  app's, or a subtree's) is the way to name a code face. The `:root { --eq-font-mono }` CSS goes from the page,
  since a developer writes no CSS, and the measurer note follows the nearest theme.
- [x] 7.3 A ledger entry, `docs/ledger/a-subtree-theme-names-its-own-faces.md`, one dated entry citing #2300. It
  says what changed for an app, that Photon did not draw the subtree's face either (once 1.6 has measured it),
  and the Photon measure fix of D5.
- [x] 7.4 Open the follow-up issues named in design.md ("What else a subtree theme does not reach") under #2069
  with `scripts/new-issue.py`: roles and ink from the nearest theme on every target, and the Directionality
  replay question (design.md, "Open questions"). Cite them in the pull request. (filed: #2310 roles and default ink, #2311 focus ring, scrollbars, selection, elevation and radii; the direction replay is #2309)
- [x] 7.5 Check: the docs guards with `EQ_WIKI_DIR` pointed at a worktree of the wiki branch,
  `LedgerTests`, and `./scripts/check-openspec.sh`.
- [x] 7.6 `openspec archive a-subtree-theme-names-its-own-faces --yes` inside the pull request, before it merges.
  Then `./scripts/check-openspec.sh` again.
