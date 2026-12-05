Estimate: 8 points against #1607's 3 (#2076: five components, no realizer change). This slice converts eight
components and one item record, adds one vocabulary member read by the three naming funnels (the web's, its
TypeScript twin and Photon's), and changes the web's tooltip id in C# with its twin. One pull request; under 13, no
split. The board's Estimate (5) moves to 8.

Order: the vocabulary's flag and the three funnels first (decision 4), then the components on #2071's constructors
(decisions 1 to 7), then the web's tooltip id in C# with its twin in the same step (decision 8), then the tree, the
guard, the docs and the proof. Every test below fails without its
change, and the one named for the most plausible wrong change fails with it too (docs/PROVING.md). The Photon and
web cases live in `tests/eQuantic.UI.Native.Engine.Tests/DialogsAndNoticesTakeTheDevelopersContentTests.cs` (both
targets, as `ControlsTakeTheDevelopersContentTests` does) and the markup cases in
`tests/eQuantic.UI.Web.Tests/DialogsAndNoticesTakeTheDevelopersContentRealizerTests.cs`; an app's own component that
draws words only once built is the content of every naming case.

## 0. A part that names only its container (the vocabulary, then the realizers with their twins)

- [x] 0.1 `LabelPart.NamesContainer` (`bool`, `init`, default `false`) in `src/eQuantic.UI.Primitives/Nodes/LabelPart.cs`, documented with Flutter's `namesRoute`; Primitives' `PublicAPI.Unshipped`; `namesContainer` on `LabelPart` in `vocabulary.ts` and on `LabelPartNode` in `nodes.ts`, and the vocabulary twin's coverage test updated
- [x] 0.2 The web: `NamingParts.Part(…, containerOnly)` births the pending part container-only, passed from `WebLoweringVisitor.cs` where a `LabelPart` is lowered; its twin `partLowered(…, containerOnly)` in `naming-parts.ts`, from `lowering.ts`
- [x] 0.3 Photon: `NamedByParts.Part(…, containerOnly)`, from `Settle`'s `LabelPart` case
- [x] 0.4 Prove the flag in each funnel, a case per target and the TS twin (`naming-parts.spec.ts`): a modal overlay holding a column with a flagged part "Rename file" and an unlabelled entry is named "Rename file" and the entry takes nothing, failing with the flag ignored; the same with two unlabelled entries names the overlay and refuses nothing, failing with the flag ignored (the refusal is thrown); and the same tree with the part unflagged names the entry as today. Every existing naming case runs unchanged

## 1. The dialog and its actions

- [x] 1.1 `Dialog(VisualNode title, VisualNode content, DialogAction[] actions, bool dismissible, Action? onDismiss, ModalTheme? style)`, replacing `body:` with `content:`; the members `Title` and `Content`; the factory in `UI.cs` mirrors it
- [x] 1.2 `record DialogAction(VisualNode Child, Action? OnPressed = null, Variant Variant = Variant.Primary)`, replacing `Label`; the dialog builds `new Button(action.Child, …)` as today
- [x] 1.3 The title and the content are drawn in boxes stating decision 3's look (`Title`; `BodyM`, six lines, `TextSecondary`)
- [x] 1.4 Where the dialog is a layer, the title is wrapped in `new LabelPart(…) { NamesContainer = true }` and the `Overlay` states no `Label`; in the flow (`context.InFlow`) the title is no part
- [x] 1.5 Prove the dialog's naming both ways: `ATitleThatIsAComponentNamesTheDialog` (web: the dialog's `aria-labelledby` resolves to "Delete card?"; Photon: the layer's stop is labelled "Delete card?"), failing with no part and with a title read by a helper over the node's `Text`s; `ADialogInTheFlowNamesNothingAroundIt` (a `Group` with a heading part "Settings" and an `InFlow` dialog titled "Delete?" is named "Settings" alone), failing with the part kept in the flow
- [x] 1.6 Prove the content never takes the title, on both targets: `AnUnlabelledFieldInTheContentDoesNotTakeTheTitle` (a dialog titled "Rename file" whose content is a bare `TextEntry`: the dialog is "Rename file", the entry unnamed), failing with the title's part unflagged; `TwoUnlabelledFieldsInAComponentsContentRefuseNothing` (content an app's own component holding two bare entries: the dialog is "Sign in" and nothing throws), failing with the part unflagged; `ALabelledFieldInTheContentKeepsItsOwnName` (a `TextInput` labelled "Name": the dialog "Rename file", the field "Name")
- [x] 1.7 Prove `AnActionThatIsAComponentNamesItsButton` on both targets, and that the `Ghost` action still takes the initial focus and a `Destructive` one still makes the layer an alert, each failing with the marker or the alert flag removed
- [x] 1.8 Prove a string title, content and actions draw the pinned output unchanged: the variant matrix's Photon boxes and semantics do not move, and the web markup moves only from the layer's `aria-label` to its `aria-labelledby` and the title's id

## 2. The notices: toast, banner and consent card

- [x] 2.1 `Toast(VisualNode content, Variant status, VisualNode? action, Action? onAction, NoticeTheme? style)`, replacing `message:` and `actionLabel:`; the members `Content` and `Action`; the content and the action in boxes stating their look, and the action's `Pressable` states no `Label`
- [x] 2.2 `Banner(Variant status, VisualNode title, VisualNode? content, NoticeTheme? style)`, replacing `body:`; the title and the content in boxes stating the banner's type style, line limits and `tint.OnSubtle`
- [x] 2.3 `CookieConsent(string? policyHref, VisualNode? title, VisualNode? content, VisualNode? accept, VisualNode? reject, VisualNode? policy, NoticeTheme? style)`, the five `init` texts moved into the constructor and the factory; each left null draws its `SdkStrings` default; the title, the content and the policy link's content in boxes stating their look
- [x] 2.4 Prove the consent card's defaults: `TheConsentCardKeepsItsLocalizedDefaults` (no text named, `pt-BR` culture: the SDK's `pt-BR` strings on both targets; `accept: "Allow all"` replaces only the accept button's words), and a conformance case in `tests/eQuantic.UI.Conformance.Tests` executing `VisualNode? x = null; x ?? "default"` and the same with `x` given on both sides, which fails if eqc drops the conversion on the right of `??`
- [x] 2.5 Prove `AToastsContentKeepsItsStyledParts` (a row with a `Label` amount: "Sent " in `BodyM` and the amount in `Label`, both in the inverse colour) and `AToastActionThatIsAComponentNamesItsButton`, on both targets, failing with the content's box dropped and with the action's name read by a helper over the node's `Text`s
- [x] 2.6 Prove a banner's and a consent card's node with a `Link` inside keeps the link's own look and the rest takes the component's, on both targets; strings draw the pinned output unchanged

## 3. The empty state, the avatar and the tooltip's drawing

- [x] 3.1 `EmptyState(VisualNode icon, VisualNode title, VisualNode? body, BadgeTheme? style)`; the icon centred in the well under a box stating `IconSize` and `Foreground` from the slot; the title and the body in boxes stating their look
- [x] 3.2 `Avatar(VisualNode? child = null, SizeVariant size, string? name, BadgeTheme? style)`, replacing `initials:`; the member `Child`; no two-character clip; the tint seeded by `Name`, then by a `Text` child's `PlainContent`, then `""`; the photo named by `Name ?? ""`; no child draws the person glyph
- [x] 3.3 `Tooltip(VisualNode child, VisualNode message, MenuTheme? style)`, replacing `text:`; the member `Message`; the pill states `Caption`, one line, `TooltipText ?? TextInverse`
- [x] 3.4 Prove `AnEmptyStatesIconTakesTheWellsLook` (`Icon(Icons.Search)` at the well's size and colour, as pinned; `Icon(Icons.Search, IconSize.Sm)` at `Sm`) on Photon (the laid glyph's size) and on the web (the icon's classes), failing with the component re-creating the `Icon` from its glyph
- [x] 3.5 Prove `AnAvatarDrawsItsChildWhole` ("ABC" drawn as one line, not "AB"; no child: the person glyph on the neutral fill; two avatars named alike and given "A" and "ABC" share a tint) on both targets, failing with the clip put back and with the child's words seeding ahead of the name; and `AnAvatarKeepsTodaysTint` (unnamed `"AB"` takes today's tint, pinned from the current `TintPalette[2 % 5]`; an unnamed component child takes the first), failing with the seed from `Name` alone
- [x] 3.6 Prove a tooltip whose message is a component draws its words in the pill when hovered on Photon and in the hover panel's markup on the web

## 4. The tooltip's description (C# with its TypeScript twin)

- [x] 4.1 `WebLoweringVisitor.LowerAnchored`: lower the panel before the anchor and hash the lowered panel's words for `eq-tip-…`, retiring `TextContentOf`'s use for the tooltip (the menu's panel id keeps its own rule)
- [x] 4.2 Its twin in `src/eQuantic.UI.Runtime/src/shared/lowering.ts`: the same order, the id from the built panel's words instead of `visualTextOf(node.panel)`
- [x] 4.3 Prove `TwoTooltipsWhoseMessagesAreComponentsDescribeTheirOwnAnchors` in C# (`DialogsAndNoticesTakeTheDevelopersContentRealizerTests`: two distinct ids, each `aria-describedby` naming the panel holding its own words) and in TypeScript (`src/eQuantic.UI.Runtime/src/shared/tooltip-description.spec.ts`), each failing with the id hashed from the node tree as today
- [x] 4.4 Prove the ids agree across the seam: a hydration case where the server's id is the one the client writes, and the existing `RichTextPlainContentTests` and `AnchoredRealizerTests` cases unchanged (a plain, rich or grouped message keeps today's id)

## 5. The tree follows

- [x] 5.1 Every call site that named a renamed parameter or read a renamed member: the components, the samples (`WalletMobile`'s `ActionLabel = "Undo"`, `PhotonDesktop`'s gallery, `DefaultUIDashboard`), the templates, the tests and `WikiClaimsCompile`
- [x] 5.2 The family's seventeen content entries leave `dialogs-menus-and-notices.baseline.txt` (regenerated with `EQ_UPDATE_CATALOG_CUSTOMIZATION=1` after the removal); the six kept entries stay with their reasons
- [x] 5.3 The public API declared in `src/eQuantic.UI.Components/PublicAPI.Unshipped.feat-dialogs-and-notices-take-the-developers-content.txt`, read before committing; `developer-surface.baseline.txt` unchanged
- [x] 5.4 The transpiled pins (`EQ_UPDATE_TRANSPILED=1`) and the component parity fixture regenerated, and the diff read: the Photon boxes and semantics unchanged for strings, the web markup moving only by decision 4's `aria-labelledby` and decision 5's dropped `aria-label` on the toast's action

## 6. Documentation

- [x] 6.0 `docs/FLUTTER-PARITY.md`'s `LabelPart` row: `NamesContainer` is `Semantics(namesRoute: true)`
- [x] 6.1 The wiki's Components and Analytics pages in the five languages (the consent card's texts as constructor nodes, a dialog's title naming it, a tooltip's message as a node), on the wiki branch named like this one
- [x] 6.2 The Upgrading page's "To 0.2.0-preview.77" migration lines, one per renamed parameter or member, in English and pt-BR
- [x] 6.3 One ledger entry under `docs/ledger/`, citing #1613

## 7. Proof against the real thing

- [ ] 7.1 The full local suites through the build lock (Web, Server, Native.Engine, Email, Compiler, Conformance), the runtime's `TestRuntime`, and the `DefaultUIDashboard`, `WalletMobile` and `PhotonDesktop` samples built
- [ ] 7.2 In a browser, `DefaultUIDashboard`'s dialog with a component title and a tooltip with a component message read by the accessibility tree (the dialog's name, the anchor's description); on Photon, `PhotonDesktop`'s gallery dialog announced by its title
- [ ] 7.3 Archive with `openspec archive dialogs-and-notices-take-the-developers-content --yes` before the merge
