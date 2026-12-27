# Dialogs, sheets, menus, notices and badges take every part's look from the theme

Designs #2575 (slice 11 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue of
feature #2452 of epic #1035. It is the whole family's design, as #2574's is for navigation: measured against what
fidelity to the authors needs, the family is 31 points and not the plan's 8, so it is delivered in five slices
(`design.md`, "The slices"), each with a change of its own that takes over its task group and its requirements.

## Why

Thirteen components read 82 loose members of four records (`ModalTheme` 17, `MenuTheme` 12, `NoticeTheme` 21,
`BadgeTheme` 32, in `src/eQuantic.UI.Primitives/Theme`) and write the rest themselves: 129 looks and 12 members that
move nothing in the census
(`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/dialogs-menus-and-notices.baseline.txt`). A dialog's
surface is `theme.Surface` and its scrim `theme.Scrim`, a menu item's hover is `theme.SurfaceSubtle`, a toast's status
dot is `theme.Colors(Status).Base`, and no slot reaches any of them.

So a design language cannot say its own. Read in Google's sources on 2026-12-26, Material 3's dialog stands on
`SurfaceContainerHigh` under a headline in Headline small, its bottom sheet on `SurfaceContainerLow`, its scrim is the
scrim role at 0.32 in both schemes, its menu and its tooltip grow from the side of what opened them, and its sheet
slides in from the edge it belongs to and out again. `MaterialTheme` draws the dialog on `Surface` under a Title large
headline and its scrim at 0.43 in the dark scheme. And one of those looks the SDK cannot say at all: a `Presence`
enters by one of two motions the vocabulary names (`Fade`, `SlideUp`, a rise of 16dp) and leaves by the same one
backwards over `Motion.Fast`, which no theme states (`PresenceClock.cs`, `reconciler.ts`; `Presence.cs`'s "v1 is ENTER
only" is no longer true of either target). Nothing travels from an edge by its own extent, and nothing grows from a
corner.

## What Changes

- **A part states the look it enters from and the look it leaves to.** `Presence` takes an `enter` and an `exit`
  (`PresenceLook`: an opacity, a scale about an origin, a travel from an edge by the part's own extent or by a
  distance, and a motion). The exit both targets already play, the entrance backwards, becomes the look and the motion
  the part states; the web plays it for any part, where it plays it for a layer alone and Photon for any; and a part
  that comes back while it leaves turns round. The enum `PresenceMotion` goes; `Overlay.Open`, `Overlay.Motion` and
  `Anchored.Motion`, a second shape of the same idea, go with it.
- **Each of the four slots is a record per component, and a part is a `PartStyle`**: a surface, its title, its body,
  its actions, its scrim, a sheet's handle, a menu's item with its icon and label, a tooltip, a toast with its status
  mark, a banner per status, a badge's dot and count, an avatar per size, an empty state's well. A menu item's
  hover, pressed, highlighted, destructive and disabled looks are the slot's. The 82 loose members go, and each
  record's `Default` states what the components draw today, in roles.
- **A part a theme does not draw states no size**, and takes no gap: Material's snackbar has no status dot.
- **`Drawer`'s width is its slot's** where the app states none.
- **`MaterialTheme` states Material 3's dialog, bottom sheet, drawer surface, menu, plain tooltip, snackbar and badge**
  from the token files of Compose's Material 3 at 41.1.19, the rich tooltip as a named style, and its scrim at 0.32 in
  both schemes.

## For an app

An app that states none of the four slots writes nothing, and under `PhotonTheme` is drawn as it was, the way its
layers enter and leave included. One that states a member writes the part: `new ModalTheme { DialogMaxWidth = 640 }` is
`new ModalTheme { Dialog = new() { MaxWidth = 640 } }`. `Presence(node, PresenceMotion.SlideUp)` is
`Presence(node, PresenceLook.SlideUp)`, and `Overlay(layer, open: isOpen, motion: m)` is the layer built while it is
open, inside a `Presence`. None of the five apps measured states a member of these slots (searched on 2026-12-26;
Auth forwards a theme's own).

## Capabilities

### Modified Capabilities

- `theme-slots`: the four slots' records, parts and conditions; a part that is not drawn; the slots' defaults;
  Material's overlays and badge.
- `catalog-look`: the thirteen components write no look.
- `motion`: a part enters from a look and leaves to one; a part that leaves is drawn until it has left, on both
  targets alike.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `PresenceLook`, `PresenceEdge`; `Presence`'s signature; `PresenceMotion`,
  `Overlay.Open`, `Overlay.Motion` and `Anchored.Motion` go, and `Overlay` and `Anchored` take `enter:` and `exit:`;
  `ModalTheme`, `MenuTheme`, `NoticeTheme`, `BadgeTheme` and their records; `PhotonTheme`.
- **Components**: `Dialog`, `BottomSheet`, `Drawer`, `Popover`, `Menu`, `MenuPanel`, `ContextMenu`, `Tooltip`, `Toast`,
  `Banner`, `CookieConsent`, `Badge`, `Avatar`, `EmptyState`; `Drawer(width:)` becomes optional. The focus trap, the
  roles, the keys and what a screen reader hears do not change.
- **Material**: the four slots, `MaterialOverlays`, `MaterialTooltips.Rich`, `MaterialColors`' scrim.
- **Realizers**: the web realizer and its TypeScript twin (a presence's two looks), the runtime's reconciler (the
  exit it plays for a layer, for any part and by the look it states), Photon's presence clock (the same, on the
  snapshot it already replays), the email realizer (nothing: an email draws no motion). #1561's Hero reads what marks
  a part that leaves (`data-eq-exiting`), and that mark stays.
- **Public surface**: moves in `eQuantic.UI.Primitives`, `eQuantic.UI.Components`, `eQuantic.UI.Material`,
  `eQuantic.UI.Web` and the native assemblies. **Developer surface outside C#**: does not move.
- **Principles** (`docs/PRINCIPLES.md`): 4, 5 (a part "enters" and "leaves", an edge is `Start` or `End`), 6, 13
  (three members that kept a layer mounted go with the enum), 14 (what the exit lacks is closed in the SDK: its look,
  its motion, and the web's for a part outside a layer) and 15. It bends one
  on purpose and says so: `PresenceMotion` is an enum of the vocabulary that leaves whole, which the append-only rule
  for enum VALUES does not cover (`design.md`, "Open", 2).
