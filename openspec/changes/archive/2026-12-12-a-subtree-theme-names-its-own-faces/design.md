# Design

## Context

`Theme` (`Primitives/Nodes/Theme.cs`, TS twin in `shared/vocabulary.ts`) is an `InheritedComponent` that holds an
`IAppTheme` for its subtree. A component below reads it from `context.Theme`. On both sides that getter walks the
position to the nearest `Theme` (`UiComponent.cs:69`, `photon-context.ts:129`), so what a COMPONENT reads is
already right. What a REALIZER reads is not. Every realizer resolves a text's role, face and default ink against
the theme it was handed at the root:

| Where | What it reads | Evidence |
|---|---|---|
| Web, server | role classes and face variables from the app theme's stylesheet. Inline, only the face a node names | `ThemeStylesheet.cs:112-121, 196-227`; `WebLoweringVisitor.Text.cs:418-430, 475` |
| Web, server, `Theme` | swaps `_context` only, and only without a frame | `WebLoweringVisitor.cs:417-450` |
| Web, runtime, `Theme` | writes `dir` for a `Directionality`, nothing for a `Theme` | `lowering/tree.ts:19-31` |
| Web, measurer | `--eq-font-family` / `--eq-font-mono` as declared on `:root` | `photon-context.ts:234-270, 356-371` |
| Photon, layout | `text.Resolve(ctx.Theme, _content)`, the host's theme | `MeasureVisitor.Text.cs:22, 120, 334`; `MeasureVisitor.cs:404` |
| Photon, paint | `EmitState.Theme`, the host's theme | `EmitVisitor.Text.cs:17, 39`; `EmitVisitor.cs:537` |
| Photon, component measure | the raw `ITextMeasurer`, with no face resolved | `LayoutEngine.cs:104-105`; `CoreTextService.cs:271-279` |
| Email | the NEAREST `Theme`: its walk hands a `Theme`'s child to `Under(theme.Value)`, a visitor whose context holds that theme, so a text's role, face and ink are the section's | `EmailWalk.cs:55-59`; `EmailVisitor.cs:33-35, 122-124` |

So the issue's premise about Photon does not hold when the code is read. Photon resolves a subtree's `Text` against
the host's theme, as the web does. This was read and not run, and test 1.6 settles it before any fix. The
comment in `LowerText` ("the client's lowering cannot read the theme's type scale") is also narrower than it
sounds. The `LoweringContext`'s component context is opaque, but the `Theme` node the runtime lowers carries its
whole `AppTheme` (`vocabulary.ts:947-958`), faces and `type(role)` included.

## Flutter's answer, and which tree

`Theme.of(context)` is answered by the ELEMENT tree (the `BuildContext`): an `InheritedWidget` found from the
position that asks. A `Text` whose style is `Theme.of(context).textTheme.bodyMedium` is resolved at BUILD time,
against the nearest theme, and the RENDER tree (`RenderParagraph`) receives a resolved `TextStyle`. Flutter's
`Theme` does not reset `DefaultTextStyle` by itself. The ambient default text style is reset by a `Material`
below it, which is why a bare `Text` under a nested `Theme` keeps the outer font in Flutter. eQuantic's `Text`
names a ROLE, a theme-relative token, so it is the `textTheme.bodyMedium` case and not the `DefaultTextStyle`
case: the role and its face belong to the nearest theme. `docs/FLUTTER-PARITY.md` row 80 maps `DefaultTextStyle`
to `BoxStyle.Content` (the look the boxes above hand down), and row 44 records the element tree and
`Theme.of(context)` as inherited values (#1395). This change completes that row for faces.

Our realizers are the render tree, and they do not consult the element tree per text. So the walk of each
realizer carries the theme in effect, which the element tree already knows, and the face is resolved where the
text is lowered, measured or painted.

On the web the mirror of "the nearest theme" is CSS's own scoping: a custom property inherits, and is evaluated
where a declaration reads it. `.eq-type-*` mono classes, mono runs and node-named faces read
`var(--eq-font-mono, …)` or `var(--eq-font-family, …)` on the element that uses them, so redeclaring the
variables on an element reaches every one of them below. One property needs more. `font-family` itself is
INHERITED AS A COMPUTED VALUE: `body { font-family: var(--eq-font-family, …) }` resolves the variable at `body`,
and a descendant inherits the resolved list, not the `var()`. So a scope must also redeclare `font-family`. These
are CSS facts that were not measured here. The e2e check in task 3.6 reads the computed value in a real browser.

## Goals and non-goals

- Goal: one rule on every target. The nearest `Theme` gives the faces of the text below it. Measurement uses the
  same face as drawing. SSR, hydration and a browser re-render agree byte for byte.
- Non-goal: a role's size, weight, line height and tracking, the default ink, the document colours. They are
  listed below with evidence, and none of them comes free with this mechanism.
- Non-goal: two families of one name with different files. Faces compare by the name a page spells, so a section
  that names an app's family over other files writes no scope and declares none of them: a family name names one
  family.

## Decisions

### D1. Where the web writes the face: on the `Theme`'s child's own element

The `Theme` writes on its child's element, as `Directionality` writes `dir` there (`WebLoweringVisitor.cs:406-416`
gives the reason: a host element would take what a parent writes on its child, such as an `align-self`, a grid
span, a stretched height or a drag). A `display: contents` host was considered and refused for the same reason:
the parent's placement would land on a box that does not exist.

### D2. What the web writes: a zero-specificity marker class and two atomic face variables

Three designs were weighed.

**A. The issue's shape, an inline tail.** `font-family` plus `style="--eq-font-family:…; --eq-font-mono:…"` on the
child's root.
- Cost 1: the runtime lowers a rebuilt component ALONE (`relowerBuilt`, `lowered-records.ts`) and replays what its
  parents did to its root as an attribute difference. A `style` attribute is replayed whole, so when the child's
  own inline tail changes (a loop motion's `--eq-loop-from`, any per-element variable), the replay writes the old
  tail back. That is a defect that passes quietly.
- Cost 2: a `font-family` the parent adds as an atomic class can meet the child's own (a mono `Text` root). Two
  atomic classes for one property are then decided by where each rule was inserted, which differs between the
  server's sheet and the browser's.

**B. Chosen: a marker class plus atomized variables.**
- `eq-face-scope`, a semantic class, whose one rule lives in the theme's stylesheet as
  `:where(.eq-face-scope) { font-family: var(--eq-font-family, system-ui, -apple-system, sans-serif); }`. With zero
  specificity it beats only inheritance. A mono `Text`'s own class, a role's face (`.eq-type-*`) and an entry's
  `font-family: inherit` all win over it, whatever the order of the sheets.
- `--eq-font-family` and `--eq-font-mono`, each as an ATOMIC class (`--eq-font-mono:"Victor Mono", ui-monospace, …`).
- Classes replay safely: the semantic class by its place and the atomic ones as a sorted set (`mergeClasses`,
  `bySet`). They hydrate by name, because both sides hash the same declaration text.
- Cost: an exception in the atomizer's policy (D3), and the marker's rule in the stylesheet.

**C. Every type class reads variables.** `.eq-type-body { font-size: var(--eq-type-body-size, …) … }`, so that a
subtree redeclares the whole type scale by scope. This would fix sizes along with faces, but it rewrites every
`.eq-type-*` rule, puts up to fifteen roles times five properties on a scope's root, and needs fluid sizes and
`maxScale` expressed through variables. It is the follow-up's design question, not this bug's.

B is written as the change.

The scope is written WHOLE (the marker and both variables) whenever either face differs from the faces in effect,
and NOT AT ALL when both are equal. "Whole" is what makes nesting correct. When an inner `Theme` already wrote a
scope on the same element, the outer one skips, and the inner scope states both faces. "Not at all" keeps every
page that exists today byte-identical: a `List`'s `Theme` over its rows (`ListItem.cs:237`, `ListDetail.cs:149`)
keeps the app's faces. Faces compare by their usable NAME (`FaceName.Usable`), which is what CSS sees. A theme
that names no face writes the fallback alone (`TokenCss.SansFallback` / `MonoFallback`), so a section can ask for
the platform face under a branded app.

One writer, `TokenCss.FaceVariable(name, mono)` (internal), produces both the `:root` declarations of
`ThemeStylesheet` and a scope's variable values. Its TS twin, `faceVariable`, is character-identical, as
`SansStack` and `MonoStack` already are.

### D3. The atomizer atomizes the two face variables

`StyleAtomizer.cs:14` says custom properties are "per-element inputs that stay inline by design". The face
variables are not per-element inputs: a theme has two, a page has a handful, and they carry no per-instance
value. They join the atomized declarations through one named list on each side (`ThemeFaceVariables`), and every
other `--*` stays inline. Principle 9 is bent knowingly here, and the reason is D2's cost 1.

### D4. How the client learns the subtree's faces, without the type scale

It reads two members of the theme the `Theme` node already carries, `value.textFamily` and `value.monoFamily`. It
needs no type scale and no data from the server: the component that built the `Theme` ran in the browser and
built the same `AppTheme`. `LoweringContext` gains `faces` (the theme whose faces are in effect, absent meaning the
active theme). It is part of what a lowered record keeps (`inputs.context`), so a component lowered again alone is
lowered under the faces it first was, which is how `content` already behaves. The server mirrors this with a
visitor field initialised from the context's theme, set and restored around a `Theme`'s child as `ReadAs`
restores the direction. The server sets it whether or not a frame is in hand. Today `LowerUnder` runs only
without a frame.

The decision reads the child's lowered root (does it already carry the marker?). The runtime therefore calls
`reachedInto(child)` whenever a differing `Theme` decides. The child is then never patched alone past a decision
its own lowering fed, and the patch climbs to the component above the `Theme`. The price is that the direct child
of a branded section re-lowers with its parent, and only where the faces differ.

### D5. Measurement: resolve the face in the context that asks

`ComponentContext.MeasureText` / `MonoAdvance` (C# and TS) resolve `style.WithThemeFace(this.Theme)` BEFORE they
delegate to the owner. The owner's context answers the frame's theme (the app's), and resolving there would apply
the app's face to a style the subtree left unnamed, which is the wrong fix test 1.7 refutes. The resolved style
goes to the owner's measurer through a member that does not resolve again.

- Photon: the measurer is handed a named family and measures the face it paints. This also fixes the case with NO
  subtree: an app `MonoFamily` today is painted (`WithThemeFace` in `Text.Resolve`) and measured in the platform
  face (`CoreTextService.FontFor` → `PlatformFace`). That was read and not run, and test 1.7 states it.
- Web: `measurePhotonText` takes the faces theme. The stack it measures is the `:root` value the document
  declares when that theme is the active one, as today, and `faceVariable(…)` of the scope otherwise. The first
  keeps an app's own `:root` override measured. `declareFamily` already runs for a named family, so a shipped
  family the section names is declared before it is measured.
- Every runtime measurement goes through these two members (`Spreadsheet`, `FormulaBar`, `NameBox`, `CodeBlock`,
  `CodeNoteBuilder`, `CodeSignatureCard`, `CodeCompletionView`), except the plain-literal context of a Core page
  (`core/component.ts:308`), which has no `Theme` above it and passes the active theme.

### D6. Photon carries the faces theme in its walks; the email already follows the nearest theme

`MeasureVisitor` keeps a `_faces` field beside `_content`, and `EmitState` gains `Faces`. Each is set by a `Theme`
and restored after it. `EffectiveTypeStyle.Resolve(Text, theme, faces, around)` and
`Resolve(TextEntry, theme, faces)` take the role from `theme` and the face from `faces`. The parameter is
required: a default is how a producer forgets it, as the method's own summary says of `around`. `PhotonHost`
resolves a field's face against its position's nearest `Theme`. When the follow-up makes the nearest theme cut the
roles too, `theme` and `faces` become one argument again, as a break in preview.

The email needs none of it, and this design first said otherwise. Its walk already answers the nearest theme:
`EmailWalk.Visit(InheritedComponent)` hands a `Theme`'s child to `Under(theme.Value)`, a visitor whose
`ComponentContext` holds the section's theme (`EmailWalk.cs:55-59`, `EmailVisitor.cs:33-35`), and a text resolves
against `context.Theme` for its role, its face and its ink (`EmailVisitor.cs:122-124`). So a section's faces, roles
and colours reach a message today, and the email is the one target where the gaps below are already closed. It
passes the same theme as both `theme` and `faces`; `EmailRendererTests.ATextUnderASectionThatNamesItsFaces_IsWrittenInThem`
pins the faces, and it passed before this change.

## What else a subtree theme does not reach

Each item below holds on the web and on Photon; the email already follows the nearest theme for all of them (D6).
This change scopes to faces because none of them comes free with D2.

1. **A role's size, weight, line height, tracking, slant and own face.** Web: `.eq-type-*` is written once from the
   app theme. Photon: `Text.Resolve(ctx.Theme, …)` cuts the role from the host. A component that measures with
   the subtree's role and draws the host's on both targets: `Spreadsheet.ts:71` measures `theme.type('caption')`
   from `context.theme`, while its `Text(…, caption)` is drawn by the app's role. Design C above is the web's path.
2. **The colour of a text or an icon that names none.** Web: `body { color: var(--eq-color-text-primary) }` from
   the app's `:root`, and the TS `LoweringContext.textPrimary`. Photon: `EmitState.Ink` falls to `Theme.TextPrimary`
   of the host (`EmitState.cs:65`). Scoping `--eq-color-*` does NOT come free. The atomizer rewrites a literal
   colour to `var(--eq-color-<name>, …)` when its value equals an ACTIVE-theme token
   (`StyleAtomizer.cs:493-617`). Under a scope that redeclares that variable, a subtree component's literal colour
   that happens to equal an app token would be repainted in the subtree's token. A colour scope first needs the
   reverse map to know the scope.
3. **The document's colours a target picks itself**: the focus ring (`EmitVisitor.Chrome.cs:171` on Photon, the
   `--eq-color-focus` ring rule on the web), the scrollbars (`EmitVisitor.Table.cs:107-108`), the selection, the
   placeholder, and the elevation a box names by level (`EmitVisitor.Chrome.cs:49, 65`). The wiki already says so
   for a field's text, a caret and an elevation's shadow (WriteOnceComponents, the `new Theme(value, child)`
   bullet).
4. **Shape radii by token** (`--eq-radius-*` on the web's `:root`). This was not traced on Photon.

Task 7.4 files 1 and 2 as one issue (the nearest theme cuts the role and the ink) and 3 and 4 as another.

## Risks and trade-offs

- A `Theme` whose child lowers to a text node or to nothing writes nothing, as `Directionality` does. Its faces are
  then lost for that child. This is the same edge as `dir`, and test 1.1 pins the behaviour.
- A `TextEntry` that is itself the scope's root: `.eq-entry.eq-type-* { font-family: inherit }` (0,2,0) wins over
  the marker, so the entry inherits from the section's parent, which is the app's face. Its own variables still
  reach a mono entry. Test 1.1 should add the case. If it fails, the entry's rule reads
  `var(--eq-font-family, …)` instead of `inherit`.
- `reachedInto` costs partial re-lowering at the scope's root (D4). It is bounded to branded sections.
- The atomic sheet gains one rule per distinct face value on a page, a handful at most.

## Open questions, for the engineer

- **Directionality's replay.** `lowerInherited` decides `dir` after reading the child's
  attributes and never calls `reachedInto`. A child lowered alone that loses an inner `Directionality` would
  replay no `dir`, and the outer one's would not be written. This was read and not run. Settle it with a vitest
  case while writing 1.5. If it fails, it is its own issue (task 7.4), not this change.
  Settled: it fails. The patched DOM keeps no `dir` where the whole lowering writes `dir="rtl"`. Filed as Bug #2309;
  the case is `subtree-theme-faces.spec.ts`, recorded as `it.fails` under #2309's number, so it fails the day the
  bug is fixed and comes out then.
- **The e2e route.** Task 3.6 adds a route to the dashboard sample for Playwright, as `/i18n` serves
  `direction.spec.ts`. If the sample should not grow, the browser half moves to the HydrationSite, which is served
  by Kestrel but runs happy-dom and does not compute fonts. In that case the computed-font check needs another
  browser host.
- **Photon's premise.** If 1.6 shows that Photon already paints the subtree's face through a path not traced here,
  group 5 shrinks to what 1.6 still fails, and the proposal's Photon paragraph is corrected.
- **The wiki's CSS hook.** `Styling.md` "The code face" tells an app to write `:root { --eq-font-mono }`, which
  principle 1 rules out now that `MonoFamily` exists. Task 7.2 removes it. The measurer keeps reading the
  declared `:root` value for the active theme (D5), so a page that still carries such CSS is measured as it draws.
