# Proposal

Closes #2300, a Bug under #2069 (the sixth part of the bug sweep).

## Why

A developer wraps part of a screen in another theme, `new Theme(brand, child)`, and that theme names its
own faces (`TextFamily`, `MonoFamily`). Today the faces never reach the text under it:

- **On the web**, a role's face rides the `.eq-type-*` classes and the `--eq-font-family` and
  `--eq-font-mono` variables the APP theme's stylesheet declares on `:root`. `Visit(InheritedComponent)`
  in `WebLoweringVisitor.cs` swaps only the component context (`LowerUnder`, and only for a tree drawn
  without a frame), and the runtime's `lowerInherited` (`shared/lowering/tree.ts`) writes `dir` and nothing
  else. Nothing writes the subtree's faces, so its text is drawn in the app's.
- **On Photon, read from the code and to be proved by the first failing test**: the issue says Photon already
  draws the subtree's face. The code says it does not. `MeasureVisitor.Text.cs` resolves every `Text`
  against `LayoutContext.Theme` and `EmitVisitor.Text.cs` against `EmitState.Theme`. Both are the host's
  theme, and both `Visit(InheritedComponent)` arms only descend (`MeasureVisitor.cs:404`,
  `EmitVisitor.cs:537`). What reaches the subtree on Photon is what a component reads from
  `context.Theme` itself, such as a colour or an explicit style.
- **Measurement disagrees with drawing on both targets.** A component that measures (a code block's
  gutter, a completion list's documentation, a spreadsheet's cells and formula bar, a note's card) calls
  `context.MeasureText(text, style)` with a style that names no family. The web measures that in the app's
  `:root` stack. Photon measures it in the PLATFORM face (`LayoutContext` hands the raw `ITextMeasurer`,
  and `CoreTextService.FontFor` falls to `PlatformFace` for a null family), while it draws the same text in
  the theme's face (`EffectiveTypeStyle.WithThemeFace`). So on Photon a code editor under an app theme with a
  `MonoFamily` measures SF Mono and draws the brand face, with or without a subtree. That was read, not run;
  the Photon test in tasks 1.6 settles it.

The general capability: **the theme in effect at a text's position decides the faces it is set and measured
in, on every target**, as Flutter's `Theme.of(context)` decides a role's style at the position that asks.

## What Changes

For a developer, the C# does not change: `new Theme(brand, child)` with a `brand` whose `TextFamily` or
`MonoFamily` differs from the app's now sets the subtree's text in those faces. That covers the subtree's own
`Text`, its code and the components the SDK builds from roles (a sheet's cells and editor, a completion
list's rows, a hint's card), on the web, on Photon and in an email. A family the subtree's theme ships is
declared in the head of the page that renders it, and in the browser the first time the runtime lowers it.

What each target does differently:

- **The web, both producers.** When the faces of a `Theme` differ from the faces in effect above it, the
  `Theme` writes a face scope on its child's own element, as a `Directionality` writes `dir` there. The scope
  is a semantic class `eq-face-scope`, whose rule in the theme's stylesheet is
  `:where(.eq-face-scope) { font-family: var(--eq-font-family, …) }`, and two atomic classes that redeclare
  `--eq-font-family` and `--eq-font-mono`. Mono role classes, mono runs and node-named faces already read
  those variables where they are used, so the scope reaches them, and it adds no element. When the faces are
  equal it writes nothing, so no page that exists today changes by a byte. The server collects a shipped
  family of the scope into the head (`FaceSink`), and the runtime declares it (`declareFamily`).
- **The atomizer, both twins.** The two face variables become declarations like any other, so they are atomic
  classes rather than an inline tail. Every other custom property stays inline.
- **Measurement, both twins of `ComponentContext`.** `MeasureText` and `MonoAdvance` resolve the face against
  the context's own theme, the nearest `Theme` above the position, before they hand the style to the owner's
  measurer. On the web the measurer's stack for a scoped theme is the scope's own value. Photon's measurer then
  measures the face it draws.
- **Photon.** The measure and emit walks carry the theme whose faces are in effect, set by a `Theme` and
  restored after it. `Text`, `TextRun` and `TextEntry` resolve their face against it. `PhotonHost` resolves a
  field's face for its caret and hit test the same way.
- **Email.** Its walk already carries the nearest theme (`EmailWalk.Under`), so a subtree's faces already reach
  the inline `font-family` it writes, with its role and colour; this change pins that with a test and changes no
  email code.

A role's size, weight and line height, and the colour of a text that names none, still follow the app's theme on
every target. Each is a gap of its own (design.md, "What else a subtree theme does not reach"), and this change
leaves them out so that the targets keep agreeing.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `typography`: adds the requirement that the nearest theme decides the faces of the text below it, and the one
  that a component measures in the face its text is drawn in.

## Impact

- **eQuantic.UI.Primitives**: `EffectiveTypeStyle.Resolve(Text, …)` and `Resolve(TextEntry, …)` take the theme
  whose faces are in effect as a parameter of its own, beside the theme that cuts the role.
  `ComponentContext.MeasureText` and `MonoAdvance` resolve the face. `PublicAPI.Unshipped.txt` moves: two
  `*REMOVED*` lines and two new signatures.
- **eQuantic.UI.Web** (`WebLoweringVisitor.cs`, `.Text.cs`, `StyleAtomizer.cs`, `ThemeStylesheet.cs`,
  `TokenCss.cs`): internal changes only. `TokenCss.FaceVariable` is internal. No `PublicAPI` line moves.
- **The runtime** (`shared/lowering/tree.ts`, `registry.ts` for `LoweringContext.faces`, `style-atomizer.ts`,
  `photon-context.ts`, `lowering/text.ts`): the twins.
- **Photon** (`Native.Framework` `MeasureVisitor`, `ElementThemes`, `Native.Components` `EmitVisitor`, `EmitState`,
  `PhotonHost`, `PhotonRealizer`): experimental. One member is added to its surface, the public extension
  `ElementThemes.ThemeAbove(this Element)` in `Native.Framework`, declared under `[EQX0001]` in its per-branch
  `PublicAPI.Unshipped` file: a layer laid out on its own and a field the host measures read the nearest `Theme`
  above their position through it.
- **eQuantic.UI.Email**: no code change; a test pins the faces it already writes.
- **eqc, the SDKs, the templates**: untouched. `developer-surface.baseline.txt` does not move.
- **Break, preview**: `EffectiveTypeStyle.Resolve` gains a required parameter. Only realizers call it: no app in
  the repository does. Migration line: "a realizer passes the theme whose faces are in effect, the nearest
  `Theme`'s, as `faces`".

## Principles

- **1, the product principle**: the developer writes `new Theme(brand, child)` and nothing else. No CSS, and
  the wiki's advice to override `--eq-font-mono` in CSS (Styling, "The code face") is replaced by `MonoFamily`.
- **4, written once**: one rule, the nearest theme's faces, read by three realizers and both measurers.
  The change leaves roles and ink alone so that the targets agree. It does not fix one target ahead of
  the other.
- **6, Flutter**: `Theme.of(context)` is answered by the ELEMENT tree, at the position that asks. design.md says
  which tree each half reads.
- **9, the structural fix**: the face is resolved where the theme in effect is known (the walk, the context),
  not patched per component. It bends one rule on purpose: custom properties stay inline "by design", and the
  two theme-wide face variables become atomic, because an inline tail a parent writes on its child's root
  cannot be replayed safely when the child is lowered alone (design.md, D3).
- **13, preview**: `Resolve` breaks, with no overload kept.
- **15, composed**: the scope is a property of the existing `Theme` node, which wraps any child. No component
  gains a face parameter.

## Delivery

One pull request on `fix/a-subtree-theme-names-its-own-faces`, with a wiki branch of the same name for
`WriteOnceComponents` and `Styling` in five languages, and a ledger entry citing #2300.
