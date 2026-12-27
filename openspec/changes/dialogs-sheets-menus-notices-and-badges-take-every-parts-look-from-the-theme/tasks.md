# Tasks

Five slices, each a pull request with a change of its own that takes over its group here and its requirements
(`design.md`, "The slices"). Inside a group the order is the engineers': the vocabulary before a realizer, a realizer's
C# with its TypeScript twin in the same commit, the components after both, the documents last.

## 1. Measure what the design rests on (before the first edit of each slice)

- [ ] 1.1 What each of the thirteen components says (role, name, description, live region), where the focus goes when
      a dialog, a sheet, a drawer and a menu open and close, and what Escape and the arrow keys do, on the web and in
      Photon's semantics, pinned as they are; the variant matrix, the transpiled pins, `ThemeBridgeTests` and the
      family's census file as cut.
- [ ] 1.2 The theme's JSON in bytes under `PhotonTheme` and `MaterialTheme`, and the served runtime's size, as cut.
- [ ] 1.3 What exists, pinned on both targets before the first edit: a dialog and a sheet that close are drawn, inert and
      out of the accessibility tree, until their exit ends (`removeChildWithExit`, `PresenceClock`); a `Presence` in
      flow that leaves, on the web (gone at once) and on Photon (fades); a layer opened again half way (two copies).
- [ ] 1.4 In Chromium, Firefox and WebKit: an element in flow that a patch removes, lifted over the page at the
      rectangle it had, leaves its siblings where the patch puts them and turns round when the patch is undone half way.
- [ ] 1.5 Every use of `Overlay(open:, motion:)`, `Anchored(motion:)` and `PresenceMotion` in `src`, `samples`, the
      templates and the five apps, listed with the line each becomes.
- [ ] 1.6 Whether `EnumValueAbiTests` lets an enum leave whole, and what its failure says if it does not.
- [ ] 1.7 The same screens in Compose's Material 3 (a dialog, a modal bottom sheet half way in, a drawer, a menu under
      each corner of a button, a plain tooltip, a snackbar with an action, a badge of each size over an icon, in light
      and in dark), captured once and kept beside the goldens: what `MaterialTheme` is compared with.

## 2. O1: a part states how it enters and how it leaves (#2451) (#3122)

- [ ] 2.1 `PresenceLook`, `PresenceEdge`, `Presence(enter:, exit:)`, `Overlay(enter:, exit:)`, `Anchored(enter:, exit:)`
      in the vocabulary, their factories and twins; `PresenceMotion`, `Presence.SlideDistance`, `Overlay.Open`,
      `Overlay.Motion` and `Anchored.Motion` go, and every call site 1.5 listed is rewritten in the same commit.
- [ ] 2.2 The web: the lowering of the two looks, C# and TypeScript, where two class names are written;
      `removeChildWithExit` for any part that states an exit, as 1.4 found; the mark #1561's Hero reads
      (`data-eq-exiting`) on each; Reduce Motion; a part put back half way.
- [ ] 2.3 Photon: `PresenceClock` replays its snapshot by the look and on the motion stated; a scale about an origin; a
      part that returns takes over from where its copy is; Reduce Motion. The email realizer draws what is present.
      `Presence.cs`'s summary says what both targets do.
- [ ] 2.4 `Anchored` hands its panel the corner nearest its anchor for each placement; the components that slide hand
      their edge.
- [ ] 2.5 `PublicAPI.Unshipped.<branch>.txt` in each project, `EnumValueAbiTests`' baseline, the served runtime's delta;
      read each diff.
- [ ] 2.6 Proof, on both targets and in a browser: a sheet's rectangle and opacity at the start, the middle and the end,
      in and out; a dialog that closes is inert and silent while it leaves and gone after; the focus is back on what
      opened it at the first frame of the exit; a menu's first frame under four placements; a part put back half way
      turns round; a part in flow leaves by its exit on both targets; a Hero that flies out of a sheet that leaves is
      drawn once; scripts off. Each assertion seen failing first without the fix and with the most plausible wrong
      one (the node removed at once, and the node kept and still focusable).
- [ ] 2.7 The wiki's Layout, Links and Overlays page in five languages under the release's mark, the Upgrading entry
      for the three lines an app meets, the ledger entry, the company site's `Drawer(` and `Overlay(` calls read.

## 3. O2: dialogs, sheets and the drawer (#3130)

- [ ] 3.1 `ModalTheme`'s three records and their parts with their `Merge`, and its `Default`; its 17 members go.
      Twins and the bridge's pin, read line by line. `Drawer(width:)` optional.
- [ ] 3.2 The one order the family lays a part's layers and its conditions in, written once, and the rule for a part
      that states no size.
- [ ] 3.3 `Dialog.Build`, `BottomSheet.Build`, `Drawer.Build`: every part from the slot, the scrim on its own
      `Presence`, the entrance and the exit the slot states, the drawer's edge and the sheet's handed to it.
- [ ] 3.4 `PhotonTheme` answers the default; `MaterialTheme` states the three surfaces and its scrim from the files
      `design.md` D7 names, and `MaterialColors`' dark scrim becomes 0.32.
- [ ] 3.5 Proof: the matrix's three files byte for byte under `PhotonTheme` but for the exit's attributes, read in the
      diff; under `MaterialTheme` on both targets the dialog's fill and headline, the scrim's colour in light and in
      dark, the sheet 28 at its top corners with a handle of 32 by 4, the drawer's end corners right to left; what
      each says and where the focus goes unchanged against 1.1; goldens with an assertion beside each, compared with 1.7.
- [ ] 3.6 The census, a source test per file, the wiki in five languages, the ledger entry, the company site searched.

## 4. O3: popovers, menus and tooltips (#3133)

- [ ] 4.1 `MenuTheme`'s three records and their parts with their `Merge`, and its `Default`; its 12 members go. Twins
      and the bridge's pin.
- [ ] 4.2 `Popover.Build`, `MenuPanel`, `Menu.Build`, `ContextMenu.Build`, `Tooltip.Build`: every part from the slot;
      `Highlighted` and `Destructive` laid over an item's parts; the gap to the anchor from the slot.
- [ ] 4.3 `PhotonTheme` answers the default; `MaterialTheme` states the menu and the plain tooltip, and
      `MaterialTooltips.Rich`.
- [ ] 4.4 Proof: the matrix's files byte for byte under `PhotonTheme` but for the exit's attributes; under
      `MaterialTheme` a hovered, a highlighted, a destructive and a disabled item, each ink and fill asserted, in a
      browser and on Photon; the arrows, typeahead and Escape unchanged against 1.1; compared with 1.7.
- [ ] 4.5 The census, source tests, the wiki, the ledger entry, the company site searched.

## 5. O4: toasts, banners and the consent card (#3134)

- [ ] 5.1 `NoticeTheme`'s three records and their parts with their `Merge`, and its `Default`; its 21 members go.
- [ ] 5.2 `Toast.Build`, `Banner.Build`, `CookieConsent.Build`: every part from the slot; a banner's parts by status;
      a mark that states no size is not built. The census draws the consent card in every form its four dead lines
      name.
- [ ] 5.3 `PhotonTheme` answers the default; `MaterialTheme` states the snackbar and the banner.
- [ ] 5.4 Proof: the matrix's files byte for byte under `PhotonTheme` but for the exit's attributes; under
      `MaterialTheme` a toast with no mark and no gap where it stood, its action in the inverse primary; a banner of
      each status under a theme that states one status another way; a toast's live region unchanged against 1.1.
- [ ] 5.5 The census, source tests, the wiki, the ledger entry, the company site's notices read.

## 6. O5: badges, avatars and the empty state (#3135)

- [ ] 6.1 `BadgeTheme`'s three records and their parts with their `Merge`, and its `Default`; its 32 members go.
- [ ] 6.2 `Badge.Build` and `Badge.Over`, `Avatar.Build`, `EmptyState.Build`: every part from the slot; the census draws
      the cells its eight dead lines name (an avatar with a glyph, one offline, an empty state with two actions).
- [ ] 6.3 `PhotonTheme` answers the default; `MaterialTheme` states the badge.
- [ ] 6.4 Proof: the matrix's files byte for byte under `PhotonTheme`; under `MaterialTheme` a small and a large badge
      over a navigation destination's icon, where Compose puts each; an avatar at each size under a theme that states
      a rung; what each says unchanged against 1.1.
- [ ] 6.5 The family's census file holds only `kept:`; the plan's row for slice 11 says what was delivered; the wiki,
      the ledger entry; `./scripts/check-openspec.sh`.
