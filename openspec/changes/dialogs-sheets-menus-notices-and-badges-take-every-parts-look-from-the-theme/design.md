# Design: dialogs, sheets, menus, notices and badges take every part's look from the theme

Issue #2575, slice 11 of #2452's plan. Written on 2026-12-26 against the branch
`feat/navigation-takes-every-parts-look-from-the-theme` at `13f1b4f5b`, after #2574's design
(`navigation-takes-every-parts-look-from-the-theme`), corrected on 2026-12-27 where it said a part leaves at once
(both targets play an exit, read in `PresenceClock.cs` and `reconciler.ts`), with #815, #814, #3010, #3011 and #2728 with #3012 read as
designed and assumed landed. Nothing was built and no suite was run: every claim about the tree names its file, every
claim about another system names its page under "Sources", each read on 2026-12-26, and what nobody read or measured
is marked so.

## Prior art

### Flutter (read: `dialog_theme.dart`, `bottom_sheet_theme.dart`, `bottom_sheet.dart`, `drawer_theme.dart`, `menu_style.dart`, `popup_menu_theme.dart`, `snack_bar_theme.dart`, `tooltip_theme.dart`, `badge_theme.dart`, `banner_theme.dart`)

- **One theme per component**, every member nullable: `DialogThemeData` (`backgroundColor`, `elevation`, `shape`,
  `titleTextStyle`, `contentTextStyle`, `actionsPadding`, `insetPadding`, `barrierColor`, `iconColor`),
  `BottomSheetThemeData` (`backgroundColor`, `modalBackgroundColor`, `modalBarrierColor`, `shape`, `showDragHandle`,
  `dragHandleColor`, `dragHandleSize`, `constraints`), `DrawerThemeData` (`backgroundColor`, `scrimColor`, `shape`,
  `endShape`, `width`), `MenuStyle` (`backgroundColor`, `elevation`, `shape`, `side`, `padding`, and three sizes, most
  of them functions of the states), `SnackBarThemeData` (`backgroundColor`, `actionTextColor`,
  `disabledActionTextColor`, `contentTextStyle`, `shape`, `behavior`, `showCloseIcon`, `closeIconColor`, `insetPadding`,
  `width`), `TooltipThemeData` (`decoration`, `textStyle`, `padding`, `margin`, `constraints`, the three delays),
  `BadgeThemeData` (`backgroundColor`, `textColor`, `smallSize`, `largeSize`, `textStyle`, `padding`, `alignment`,
  `offset`). The scrim has three names in three themes (`barrierColor`, `modalBarrierColor`, `scrimColor`).
- **The way in and the way out are a route's**: `showModalBottomSheet` takes a `sheetAnimationStyle`
  (`AnimationStyle`: a duration and a curve each way; 250 ms in and 200 ms out by `bottom_sheet.dart`), and the route
  stays in the navigator until its reverse animation ends. WHAT moves is the widget's code, a slide for a sheet and
  a fade for a dialog, and no theme states it.

What this design does better: one shape for a part and its states, one name for a scrim, and the way in and the way
out as data a theme states and any part of an app can use, where Flutter's belongs to routes.

### Jetpack Compose's Material 3 (the author's reference; `androidx-main`, tokens `VERSION: 41.1.19`)

- A dialog is its token file and the paddings of `AlertDialog.kt` (24dp about it, 16dp under the title and the icon,
  24dp under the text, 8dp between the buttons, 280 to 560dp wide). A modal bottom sheet's scrim fades on
  `DefaultEffects` (`ModalBottomSheet.kt`), is `ScrimTokens.ContainerColor` at `ContainerOpacity`, 0.32 (`Scrim.kt`),
  the sheet is at most 640dp wide and its handle stands 22dp from what is above and below it (`SheetDefaults.kt`).
- **A menu, a tooltip and a snackbar enter the same way**: a scale from 0.8 to 1 on `FastSpatial` and an alpha from 0 to
  1 on `FastEffects`, and leave by the same two back (`Menu.kt`, `Tooltip.kt`, `SnackbarHost.kt`). A menu's scale is
  about a `TransformOrigin` its position provider computes from where it opened against its anchor.
- A drawer opens on `DefaultSpatial` and closes on `FastEffects` (`NavigationDrawer.kt`).
- Its general answer is `AnimatedVisibility(visible, enter, exit)`: `EnterTransition` and `ExitTransition` are values
  combined with `+` (`fadeIn() + slideInVertically { it }`, `scaleIn(initialScale = 0.8f, transformOrigin = …)`), and
  the content stays composed until its exit ends.

### SwiftUI, .NET MAUI and Blazor

- **SwiftUI** states it as one value on the view, `.transition(.move(edge: .bottom).combined(with: .opacity))`, with
  `.asymmetric(insertion:removal:)` where the two differ, and keeps a removed view until its removal has played. The
  words this design takes are its: an edge, a scale about an anchor, an opacity, an insertion and a removal. (Read as
  the reference's names; the page itself was not fetched for this design: unverified.)
- **MAUI** hands dialogs to the platform (`Page.DisplayAlert`, `DisplayActionSheet`, `DisplayPromptAsync`: no look at
  all) and states a shell's flyout by `Shell.FlyoutBackdrop` (a brush, its word for the scrim), `FlyoutWidth` and
  `FlyoutBackgroundColor`.
- **Blazor** has none of its own. Fluent UI Blazor's `FluentDialog` and `FluentToast` are parameters over a
  stylesheet.

### The design systems, for which parts each has and what a state changes

| System | A dialog and a sheet | A menu and a tooltip | A notice | A badge | Read in |
|---|---|---|---|---|---|
| Material 3 | container, icon, headline, supporting text, actions; a sheet's container and drag handle (which has a pressed and a dragged size of its own); a scrim | container, item (label, leading and trailing icon, supporting text), each by rest, hover, focus, pressed and disabled at 0.38; a selected item in the expressive menus; plain and rich tooltips | a snackbar: container, supporting text, action, close icon; one line or two | small (6dp) and large (16dp) in the error colour | the token files and Compose's source |
| Fluent 2 | surface (`colorNeutralBackground1`, `shadow64`, `borderRadiusXLarge`), a backdrop (`colorBackgroundOverlay`), title in `subtitle1`, body, actions | a popover surface (`shadow16`, `borderRadiusMedium`), an item with a hover and a pressed fill and ink, a selected ink, a disabled ink; a tooltip plain or inverted | a toast, plain or inverted, with a title whose mark takes the intent's colour; a message bar with a background, a border and an ink per intent | four appearances by eight colours, six sizes, three shapes | the `use…Styles.styles.ts` of each |
| Apple | no values published. An alert has "a title, optional informative text, and up to three buttons"; a sheet is modal or not, with standard Cancel and Done buttons | an unavailable item "appears dimmed"; icons "for all menu items in a group, or none" | none | "a red oval containing white text" | `alerts.json`, `sheets.json`, `menus.json`, `tab-bars.json` |
| Carbon | `_modal.scss` (not read past its name) | `_menu.scss`, `_tooltip.scss`, `_popover.scss` (not read) | toast and inline notifications, each kind with an accent edge (`_tokens.scss`, not read past its names) | a tag (`_tag.scss`, not read) | the directory |
| Polaris | a dialog, a backdrop, a sheet | an action list, a tooltip overlay, a popover | a toast and a banner | a badge by tone | file names only: not read |

Carbon's and Polaris's files were fetched and not read through: this design makes no claim about their values, and the
table says what was seen.

## The start, measured

- 82 loose members in four records, 129 looks no slot moves and 12 members that move nothing (the census's file of
  the family, every line tagged `#2575`).
- **A part enters by one of two motions and leaves by the same one backwards.** `PresenceMotion` is `Fade` or
  `SlideUp`, a rise of `Presence.SlideDistance` (16dp) while fading in. `Dialog` wraps its layers in a `Presence`,
  `BottomSheet` its sheet in a `SlideUp` and its scrim in a fade, `Drawer` its panel in a fade, `Toast` its pill in a
  `SlideUp` (`Dialog.cs`, `BottomSheet.cs`, `Drawer.cs`, `Toast.cs`). Nothing slides in from an edge.
- **The exit exists on both targets, and `Presence.cs` does not say so** ("v1 is ENTER only: exit (removal-deferred
  motion) stays a fence on both targets" is stale). Photon's `PresenceClock` snapshots each live presence's draw
  commands, and "when its position leaves the tree, the last snapshot … replays with falling opacity (and the SlideUp
  reverse drop) over Motion.Fast", with no hit region; "a presence that re-enters mid-exit starts a fresh entrance
  WHILE the old copy fades". The web's reconciler keeps "a departing `.eq-overlay` layer that carries presence
  subtrees", moved under the body, inert and marked `data-eq-exiting`, until its reverse animation ends, and
  "anything else removes immediately" (`reconciler.ts`, `removeChildWithExit`). So three things are missing and one
  differs: the exit's look and its motion are fixed, no theme states either, a part that returns is two copies, and a
  presence outside a layer leaves by a motion on Photon and at once on the web.
- **A layer that must leave by a motion stays mounted instead**: `Overlay(open:, motion:)` "stays MOUNTED across both
  states" and fades, with "Photon fence: the overlay animator (native snaps until it lands)", and `Anchored(motion:)`
  is its twin (`Overlay.cs`, `Anchored.cs`). It is a fade and nothing else, and the app must keep building a closed
  layer.
- **A scale is about the box's centre**: `Transform2D` has a translate, a fractional translate, a rotation and a scale,
  and no origin (`Transform2D.cs`).
- **The scrim is one colour of the theme**, `IAppTheme.Scrim`, written by three components as `theme.Scrim`.
  `PhotonTheme`'s is 40% in light and 56% in dark; `MaterialColors.ScrimToken` is black at 82 of 255 in light, 0.32,
  and at 110 in dark, 0.43, where Material's token states 0.32 for both schemes.
- `Drawer`'s width is a constructor default of 320 (`Drawer.cs`), a look the census lists.
- `MenuItem` is a label, an icon, `Destructive` and `Disabled` (`Menu.cs`); the keyboard's highlight is a fill the
  panel writes (`MenuPanel.cs`).
- A toast draws a status dot in its status's colour, and a banner takes its status's colours
  (`Toast.cs`, `Banner.cs`).
- **The plan and the issue against the tree.** The plan's slice 11 depends on slice 2 alone; it needs a new primitive
  (D2) and #2728. The issue's done-when names no motion, and every author read states one for these surfaces.
- No app states these slots: the five apps were searched for the four records, and only Auth names them, to forward
  a theme's own.

## Decisions

### D1. The slots: a record per component, parts and the conditions laid over

The four slots stay, since they are what a `style:` takes and what `IAppTheme` answers; each holds a record per
component, and each record's `Default` states today's looks in roles.

| Slot | Record | Parts (`PartStyle`) | Laid over | Numbers and sets |
|---|---|---|---|---|
| `ModalTheme` | `Dialog` | `Container`, `Title`, `Content`, `Actions`, `Scrim` | | `MaxWidth`, `MinWidth`, `TitleGap`, `ContentGap`, `ActionGap`, `Gutter`, `Enter`, `Exit` |
| | `BottomSheet` | `Container`, `Handle`, `Scrim` | | `MaxWidth`, `Gap`, `Enter`, `Exit` |
| | `Drawer` | `Container`, `Scrim` | | `Enter`, `Exit` |
| `MenuTheme` | `Popover` | `Container` | | `Gap` (to its anchor), `Enter`, `Exit` |
| | `Menu` | `Container`, `Item`, `Label`, `Icon` | `Highlighted`, `Destructive` (each an item's three parts) | `MinWidth`, `MaxWidth`, `ItemGap`, `Gap`, `Enter`, `Exit` |
| | `Tooltip` | `Container`, `Label` | | `MaxWidth`, `Gap`, `Enter`, `Exit` |
| `NoticeTheme` | `Toast` | `Container`, `Label`, `Action`, `Mark` (the status dot) | | `MaxWidth`, `Gap`, `Margin`, `Enter`, `Exit` |
| | `Banner` | `Container`, `Icon`, `Title`, `Content`, `Dismiss`, each a `VariantStyles`, by status | | `IconGap`, `Gap` |
| | `Consent` | `Container`, `Title`, `Content` | | `Gap` |
| `BadgeTheme` | `Badge` | `Dot`, `Count`, each a `VariantStyles` | `Neutral`, `Ringed` | `DotOffset`, `CountOffset` (where each stands over what it marks) |
| | `Avatar` | `Container` (a `SizeStyles`: a side, a type and an icon size per size), `Presence` | `Online`, `Away`, `Busy`, `Offline` (the presence dot's) | `Tints` (the variants a name picks its tint among) |
| | `EmptyState` | `Well`, `Title`, `Content` | | `Padding`, `WellGap`, `BodyGap`, `ActionsGap`, `ActionSpacing` |

- **The order**, the family's one line as navigation's is: layer by layer (the SDK's `Default`, the theme's slot, the
  nearest `Theme`'s, the instance's `style:`) the part at rest, then each condition the part is in, in the order its
  record declares them. Hover, focus, pressed and disabled are the part's own diffs: a menu item's are `Item.Hover`,
  `Item.Pressed` and `Item.Disabled`, and its label's and icon's follow it, since each is a box inside the item's
  `Pressable`.
- **A colour by status or by variant is a role**: a toast's mark and a banner's fill are `ColorRole.Base` and
  `ColorRole.Subtle`, resolved for the instance's status, so one recipe draws seven statuses, and a language that
  draws one status another way states it in `VariantStyles`, as a button's kinds are.
- **A scrim is a part.** `Scrim`'s fill is `ColorRole.Scrim` in `Default`, so a theme that recolours its scrim
  reaches all three surfaces, and a language whose sheet dims more than its dialog states each.
- **`Highlighted`** is the item the arrow keys stand on. It is a condition and not the item's `Focus`: the focus is on
  the panel (`aria-activedescendant`), and the highlight follows the keys and the pointer alike.
- **A part a theme does not draw states no size.** A part whose look, after every layer, states a width or a height
  of zero is not built, and the row that would hold it has no gap for it. `Default`'s toast has a mark of 8;
  Material's snackbar states one of 0. It is the general form of "drawn only where it states something" for a part the
  floor does draw.
- **`Drawer(width:)`** is optional, and a drawer that states none takes `Drawer.Container`'s. **`Dialog`'s actions**
  stay `Button`s of the variant the app gives each: a button's look is the button's slot.
- **The instance's `style:`** stays the family's record, as navigation's does.
- **A kind is a named style**: `MaterialTooltips.Rich` is a `MenuTheme` of the package.

### D2. A part states the look it enters from and the look it leaves to

The gap: a `Presence` cannot say "from the bottom edge, by my own height" or "from eight tenths of my size, about the
corner nearest what opened me", and it leaves the way it came, over a time nothing states.

```csharp
public sealed record PresenceLook
{
    public float? Opacity { get; init; }       // the opacity it comes from, or goes to
    public float? Scale { get; init; }         // the scale, about Origin
    public Alignment? Origin { get; init; }    // the box's centre where none is stated
    public float? Travel { get; init; }        // the part of its own extent it moves by, from its edge: 1 is from outside
    public float? Shift { get; init; }         // or a distance, in dp
    public PresenceEdge? Edge { get; init; }   // Top, Bottom, Start, End: which way Travel and Shift go
    public TransitionSpec? Motion { get; init; }   // a motion per channel, as #2728 states one
    public static PresenceLook Fade { get; }       // today's two, as values
    public static PresenceLook SlideUp { get; }
    public PresenceLook From(PresenceEdge edge);   // the same look, from the edge the component stands at
}

public Presence(VisualNode child, PresenceLook? enter = null, PresenceLook? exit = null);
```

- **A part enters** from `enter` to its own look, when it is first drawn; with none it appears at once.
- **A part leaves** from its own look to `exit`, and **is drawn until it has left**, which both targets do today for
  the two looks they know: a `Presence` that is no longer in the tree a build makes stays drawn where it stood, on
  `exit`'s motion, and is gone when it ends. While it leaves it takes no pointer, no key and no focus, a screen reader
  no longer finds it, a modal layer's focus has already gone back to what opened it, and it holds no layout a sibling
  can see. With no `exit` it leaves at once. Two things change in what exists: the web keeps ANY presence that states
  an exit, lifted over the page at the rectangle it had, where it keeps one inside an overlay layer alone; and a part
  that comes back while it leaves turns round from where it is, where two copies cross-fade today, since two sheets
  that travel would cross.
- **A Hero that flies out of a part that leaves** is drawn once, in flight, and the part leaves without it: #1561's
  rule ("a layer that plays its exit SHALL be drawn without the Hero that flies out of it"), which its runtime keeps
  by the mark a leaving part carries (`data-eq-exiting`, `heroes.ts`). The mark stays, on any part that leaves.
- **`Edge`** is the component's to give: a theme states `Travel = 1` and the drawer hands the edge it stands at
  (`look.From(PresenceEdge.Start)`), which is the end edge of the window right to left.
- **`Origin`** is an anchored panel's to give: `Anchored` hands the corner of the panel nearest its anchor for its
  placement, so a menu under the start of a button grows from its top start corner.
- **Under Reduce Motion** a part enters and leaves on the theme's short cross-fade, with no travel and no scale.
- **`Overlay.Open`, `Overlay.Motion` and `Anchored.Motion` go.** They keep a layer mounted so that it can fade out,
  which a `Presence` does for a layer the app stops building. `Overlay` and `Anchored` take `enter:` and `exit:`
  and are their layer's and their panel's `Presence`. `PresenceMotion` goes, its two values becoming
  `PresenceLook.Fade` and `.SlideUp`.

Why data and not a node per motion (a `SlideIn`, a `ScaleIn`): a theme states it, it crosses in the theme's JSON, an
instance lays one member over it, and a slot can say "none". Why a `Presence` that outlives its build and not a flag
the app keeps (`present: false`): the vocabulary's own idiom is "presence in the build shows it (`if (_confirming) …
new Overlay(…)`), state removes it" (`Overlay.cs`), and a flag would ask every app to keep building what it closed.

**Each target.** The web writes the two looks as the element's entrance and exit, where it writes one of two class
names today; the entrance plays where the element is first drawn, the server's first paint included, as today. The
reconciler's `removeChildWithExit` keeps an element that carries an exit as it keeps a layer's, for any part (task 1.3
measures a part in flow, and a patch that puts the same element back half way). Photon's `PresenceClock` replays the
snapshot it already takes, by the look and on the motion the part states, about the origin it states, where it drops
and fades it over `Motion.Fast`. An email draws a part that is present and nothing of one that is
not. The guard: `PresenceLook` joins the style surface `StyleCoverageTests` enumerates, so a member one realizer does
not draw fails, and a cross-pin compares a sheet's rectangle and opacity at the start, the middle and the end of both
ways on both targets.

### D3. Dialogs, sheets and the drawer

- A dialog's parts and their order do not change: a title that names the layer, a body of six lines, one or two
  actions, the safe one focused first. `Title` and `Content` are part looks where `TypeRole.Title` and
  `theme.TextSecondary` are written today.
- A sheet's `Handle` is a part with a size, a shape and a fill, and, since it stands inside the sheet's
  `DragDismiss`, a pressed look where a layer states one (Material's handle widens under a press).
- The scrim enters and leaves on its own `Presence`, apart from the surface's, as `BottomSheet` has it today, so a
  sheet travels while its scrim fades.
- Each surface's `Enter` and `Exit` are the slot's. `Default` states today's both ways: a fade for a dialog and a
  drawer, `SlideUp` for a sheet, and the same look back over `Motion.Fast`, so nothing an app sees changes under
  `PhotonTheme`. The handoff's tokens state an exit role of their own (`Motion.Exit`, `Tokens.cs`), which the exits
  do not use: whether they should is "Open", 5.

### D4. Popovers, menus and tooltips

- A menu's panel is `Container`; an item is `Item` (its height, padding, shape and its states), `Icon` and `Label`.
  `Destructive` is laid over a destructive item's three parts, `Highlighted` over the one the keys stand on. The item
  builder's content takes the label's ink and type, as today. `ContextMenu` reads the same record.
- `Gap` is the distance to the anchor, which the four components write as `Anchored.DefaultGap` today.
- A tooltip's delays, and a menu's typeahead and keys, are behaviour and stay the components'.

### D5. Toasts, banners and the consent card

- A toast's `Mark` is a part of its status's colour; its `Action` hands the action node an ink and a type. Where it
  stands on the screen, how long it stays and how several stack are behaviour.
- A banner's parts are tables by status. The dismiss control is an `IconButton`, whose look is its own slot's; the
  banner's `Dismiss` states the ink it hands it.
- The consent card's four members are read in no cell the census draws: the census draws the card with and without
  each of its nodes in this slice, and the four become `Container`'s members.

### D6. Badges, avatars and the empty state

- A badge's `Dot` and `Count` are tables by variant; `Neutral` and `Ringed` are laid over. `Badge.Over` places the
  badge by `DotOffset` and `CountOffset`, measured from the top end corner of what it marks, where the offsets are
  written today.
- An avatar's size is a rung of `SizeStyles`; its tint is one of `Tints`, picked by its name as today; its presence dot
  is a part with a look per status.
- An empty state's well, title and body are parts; its actions are `Button`s.

### D7. What each language states

**`PhotonTheme`** answers each record's `Default`. `docs/design/tokens.json` gains the recipes.

**`MaterialTheme`**, from the token files at 41.1.19 unless marked:

| Part | Value |
|---|---|
| Scrim | the `Scrim` role at 0.32 in both schemes (`ScrimTokens`), fading on `DefaultEffects` (`ModalBottomSheet.kt`); `MaterialColors`' dark leg, 0.43 today, becomes 0.32 |
| Dialog | `SurfaceContainerHigh`, `CornerExtraLarge` (28dp), `Level3`; headline `HeadlineSmall` in `OnSurface`; supporting text `BodyMedium` in `OnSurfaceVariant`; 24dp about it, 16dp under the headline, 24dp under the text, 8dp between actions, 280 to 560dp wide (`AlertDialog.kt`); its actions are text buttons in `Primary`, which is `Variant.Ghost`'s recipe |
| Bottom sheet | `SurfaceContainerLow`, the two top corners 28dp, `Level1`, at most 640dp wide; handle 32 by 4 in `OnSurfaceVariant` (the token states no opacity, where 0.4 is stated today), 22dp above and below it; it enters from the bottom edge by its own height and leaves the same way |
| Drawer | `SurfaceContainerLow`, `Level1`, the two end corners 16dp (`NavigationDrawerTokens`, a file with no version line), 360dp wide at most and 240 at least, 12dp at the sides of what it holds (`NavigationDrawer.kt`); it enters from its edge by its own width; in on `DefaultSpatial`, out on `FastEffects` |
| Menu | `SurfaceContainer`, `CornerExtraSmall`, `Level2`; 8dp above and below its items, 112 to 280dp wide; an item 48dp tall with 12dp at each side; label `LabelLarge` in `OnSurface`; icons 24dp in `OnSurfaceVariant`; disabled at 0.38 (`Menu.kt`, `ListTokens`); it enters from a scale of 0.8 about the corner nearest its anchor with an opacity from 0, and leaves by the same |
| Tooltip, plain | `InverseSurface`, `CornerExtraSmall`; `BodySmall` in `InverseOnSurface`; 8 by 4dp of padding, at least 40 by 24, at most 320 wide (the token; `Tooltip.kt` draws 200), 4dp from its anchor; it enters and leaves as a menu does |
| `MaterialTooltips.Rich` | `SurfaceContainer`, `CornerMedium`, `Level2`, 16dp at the sides; text `BodyMedium` in `OnSurfaceVariant` |
| Snackbar | `InverseSurface`, `CornerExtraSmall`, `Level3`, at least 48dp tall and at most 600 wide; text `BodyMedium` in `InverseOnSurface`; action `LabelLarge` in `InversePrimary`; 16dp before the text and 8dp at the action's side; no status mark; it enters from a scale of 0.8 with an opacity from 0 (`SnackbarHost.kt`) |
| Banner | `SurfaceContainerLow`, `Level1`, no corner; text `BodyMedium` in `OnSurfaceVariant` (Material Web's `_md-comp-banner.scss`; Compose has no banner) |
| Badge | `Error`, `CornerFull`; small 6dp; large 16dp tall with 4dp at each side, `LabelSmall` in `OnError`; 6dp in from the corner for the small one, 12 across and 14 down for the large (`Badge.kt`) |

Every motion above is a spring in Compose (`FastSpatial`, `FastEffects`, `DefaultSpatial`, `DefaultEffects`), and a
spring waits for #341. Until then the package states Flutter's durations for the same surfaces where it has them (a
sheet, 250 ms in and 200 ms out) and the theme's own `Motion.Enter` and `Motion.Exit` elsewhere, and says so beside
each: it is the one place in this family where Material is not yet its author's.

Material states no avatar, no empty state and no consent card: those records stay `Default`'s, drawn with Material's
roles and type.

Not stated, because not read: Material's guidance for any of these (`m3.material.io`), the expressive menus' groups
and selected items ("Open", 4), the snackbar's close icon and its two-line form past their token names.

### D8. Right to left, long content, the first paint, what is heard

| Question | Answer |
|---|---|
| Right to left | a drawer at `Start` stands at the right and enters from it; its end corners are the left ones, which needs a corner stated from the start (#814's design measures whether `CornerRadii` is, its G2; this slice depends on its answer); a menu's origin mirrors with its placement |
| Content too long | a dialog's body is six lines and its title wraps, as today; a toast's is two lines; a menu item's label is one line, cut; a tooltip wraps inside `MaxWidth`; a count past its `max` reads "99+" |
| The server's first paint | a layer that is open in the first paint is drawn at its own look after its entrance plays, as today; a part that is not built is not there |
| No script | a part appears with no motion; nothing that is open can be closed, as today |
| What a screen reader hears, and the keys | unchanged: a dialog's role, name and focus trap, Escape, a menu's roles and arrows, a toast's live region. A part that is leaving is already silent |

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts and conditions | a part look becomes a `BoxStyle` | read directly | read directly | the census: the family's file holds only `kept:`; `ThemeSlotsTests`; a source test per component |
| A part enters and leaves | the two looks on the element; `removeChildWithExit`, for any part | `PresenceClock`, by the look and the motion stated | present, or not | a cross-pin of a sheet's rectangle and opacity at the start, the middle and the end, in and out, on both targets; a browser test that closes a dialog and finds its node inert and out of the accessibility tree while it leaves and gone after; the same on Photon's semantics; a part put back half way |
| A scale about an origin | `transform-origin` | a scale about a point | none | a menu's rectangle at the first frame of its entrance, under each of four placements |
| A part that is not drawn | no element | no node | no cell | a toast under `MaterialTheme` has no mark and no gap where it stood |
| Material's overlays | | | | one golden both targets are compared with per component, an assertion beside each (the dialog's fill, the scrim's 0.32 in light and in dark, the sheet's handle), and the same screens in Compose beside them |
| Focus, roles, keys | | | | the accessibility tree, the focus trap and the keys of each component, equal on both targets and to today's, pinned before the first edit |

**What a target itself cannot do.** An email draws no motion and no state. Nothing else.

## The slices

The plan gave the family 8 points. It is 31. O1 is 8 although both targets already keep a part that leaves: what it
adds is the two looks as data, a travel by a part's own extent, a scale about an origin, a part that turns round, the
web's exit for a part outside a layer, and three members folded into it.

| # | What holds | Type | Points | Issue | Depends on |
|---|---|---|---|---|---|
| O1 | A part states how it enters and how it leaves, and is drawn until it has left | User Story | 8 | new, under #2451 | #2728 |
| O2 | Dialogs, sheets and the drawer take every part's look from the theme | User Story | 8 | new, under #2575 | O1; #814's answer on a corner's side |
| O3 | Popovers, menus and tooltips take every part's look from the theme | User Story | 5 | new, under #2575 | O1 |
| O4 | Toasts, banners and the consent card take every part's look from the theme | User Story | 5 | new, under #2575 | O1 |
| O5 | Badges, avatars and the empty state take every part's look from the theme | User Story | 5 | new, under #2575 | #2570 (`SizeStyles`) |

#2575 stays as their parent and closes with the last. O2 to O5 each replace one record's members and their own lines
of the census, so they run beside each other once O1 is on `main`, and O5 waits for nothing but #2570.

## The surface that moves

Arrive: `PresenceLook`, `PresenceEdge`, `Presence(enter:, exit:)`, `Overlay(enter:, exit:)`, `Anchored(enter:, exit:)`,
the twelve records of D1 and their parts records, each slot's `Default`, `MaterialOverlays`, `MaterialTooltips`. Go:
`PresenceMotion`, `Presence.Enter` as an enum, `Presence.SlideDistance`, `Overlay.Open`, `Overlay.Motion`,
`Anchored.Motion`, the 82 members of the four slots. `Drawer(width:)` becomes `float?`. Three lines an app meets:

- `Presence(node, PresenceMotion.SlideUp)` is `Presence(node, PresenceLook.SlideUp)`.
- `Overlay(layer, open: isOpen, motion: m)` is `isOpen ? Overlay(layer, exit: PresenceLook.Fade) : Nothing()`.
- `new MenuTheme { PanelShape = ShapeScale.Large }` is `new MenuTheme { Menu = new() { Container = new() { Shape =
  ShapeScale.Large } } }`.

Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`, `shared/nodes.ts`, the reconciler, the generated enum
unions and `EnumValueAbiTests`' baseline (`PresenceEdge` arrives, `PresenceMotion`'s two lines leave), the bridge's
pinned JSON, `docs/design/tokens.json`, the wiki's Layout, Links and Overlays and Fields and Styles pages in five
languages under each release's mark, the Upgrading entry for the three lines above, and the served runtime's delta.
The company site's `Drawer(` and `Badge(` calls and its Auth screens are read in each slice.

## Open, the owner's

1. **The split and its 31 points**, and O1 under #2451. Recommended: as tabled.
2. **`PresenceMotion` leaves whole.** The vocabulary's enums are append-only so that a value is never renumbered in
   silence; a type that leaves fails a consumer loudly. Recommended: it leaves, with its two lines of the enum baseline
   read in the diff. The alternative keeps an enum beside the value that replaced it.
3. **`Overlay.Open`, `Overlay.Motion` and `Anchored.Motion` go** in O1. Recommended: yes, since two ways to leave is
   the shape principle 13 refuses; it is the one line of this family an app is likely to meet.
4. **What the catalog does not have**: a full-screen dialog, a dialog's icon, a navigation drawer's destinations, a
   menu's groups, dividers, trailing text and selected items (Material's expressive menus), a rich tooltip's actions,
   a tooltip's caret (Fluent's, Carbon's), a sheet's detents (Apple's). Recommended: stories of #2454, each with the
   token file or the page named here.
5. **The exit's motion under `PhotonTheme`.** The exits run over `Motion.Fast` (100 ms), and the handoff's tokens
   state an exit role, `Motion.Exit`. Recommended: `Default` states what is drawn today, so no app sees a change, and
   the handoff's owner says which is meant.
6. **Material's motions until springs land** (D7). Recommended: as written, with each value marked in the package.
7. **The names**: `PresenceLook`, `PresenceEdge`, `Travel`, `Shift`, `Highlighted`, `Ringed`, `Mark`, `Tints`.

## Sources, each read on 2026-12-26

- Compose Material 3 at `androidx-main`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `tokens/DialogTokens.kt`, `SheetBottomTokens.kt`, `DragHandleTokens.kt`, `ScrimTokens.kt`, `NavigationDrawerTokens.kt`,
  `MenuTokens.kt`, `ListTokens.kt`, `PlainTooltipTokens.kt`, `RichTooltipTokens.kt`, `SnackbarTokens.kt`,
  `BadgeTokens.kt`, `ElevationTokens.kt`, `ShapeTokens.kt` (each `VERSION: 41.1.19` but the drawer's, which states
  none), `StandardMenuTokens.kt`, `VibrantMenuTokens.kt`, `SegmentedMenuTokens.kt` (each `VERSION: 24.1.2`), and
  `AlertDialog.kt`, `ModalBottomSheet.kt`, `SheetDefaults.kt`, `Scrim.kt`, `NavigationDrawer.kt`, `Menu.kt`,
  `Tooltip.kt`, `Snackbar.kt`, `SnackbarHost.kt`, `Badge.kt`
- Material Web at `main`: <https://raw.githubusercontent.com/material-components/material-web/main/tokens/versions/v0_192/_md-comp-banner.scss>
- Flutter at `master`, under <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>:
  `dialog_theme.dart`, `bottom_sheet_theme.dart`, `bottom_sheet.dart`, `drawer_theme.dart`, `menu_style.dart`,
  `popup_menu_theme.dart`, `snack_bar_theme.dart`, `tooltip_theme.dart`, `badge_theme.dart`, `banner_theme.dart`
- Fluent UI React v9, under <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/>:
  the `use…Styles.styles.ts` of `DialogSurface`, `DialogTitle`, `MenuItem`, `MenuPopover`, `Toast`, `ToastTitle`,
  `Tooltip`, `MessageBar` and `Badge`
- Apple, from each page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/alerts.json>,
  `sheets.json`, `menus.json` and `tab-bars.json` beside it
- .NET MAUI at `main`: <https://raw.githubusercontent.com/dotnet/maui/main/src/Controls/src/Core/Shell/Shell.cs>,
  `Page/Page.cs`
- Fluent UI Blazor: <https://raw.githubusercontent.com/microsoft/fluentui-blazor/main/src/Core/Components/Dialog/FluentDialog.razor.cs>

Not read: <https://m3.material.io>; SwiftUI's transition pages; Compose's `AnimatedVisibility` page (its names are
quoted as the reference's, unverified); Carbon's and Polaris's files past their names; Fluent's motion for a dialog,
a menu and a toast; a device or a simulator. Not measured: anything; group 1 of the tasks is what this rests on.
