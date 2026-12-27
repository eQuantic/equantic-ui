# Design: pickers, the calendar and the file upload take every part's look from the theme

Issue #2573, slice 9 of #2452's plan. Written on 2026-12-27 against the branch
`feat/tables-lists-cards-and-trees-take-every-parts-look-from-the-theme` at `35c4f3a30`, after #813's design, with
#815 (the text field, whose `Field` a picker's closed field is), #814, #3010, #3011, #2728 with #3012 and #2575's
five slices read as designed and assumed landed. Nothing was built and no suite was run: every claim about the tree
names its file, every claim about another system names its page under "Sources", each read on 2026-12-27, and what
nobody read or measured is marked so.

## Prior art

### Flutter (read: `date_picker_theme.dart`, `time_picker_theme.dart`, `dropdown_menu_theme.dart`)

- **`DatePickerThemeData`** has 43 members: the dialog's `backgroundColor`, `elevation` and `shape`; a
  header's two colours and two styles; `weekdayStyle`, `dayStyle`; `dayForegroundColor`, `dayBackgroundColor`,
  `dayOverlayColor` and `dayShape`, each a `WidgetStateProperty`; `todayForegroundColor`, `todayBackgroundColor` and
  `todayBorder`; the same four for a year; and eleven more for the range picker
  (`rangePickerBackgroundColor`, `rangeSelectionBackgroundColor`, `rangeSelectionOverlayColor`…).
- **`TimePickerThemeData`** states a dial (`dialBackgroundColor`, `dialHandColor`, `dialTextColor`), the hour and
  minute boxes and the day period: Material's own time picker, a clock face.
- **`DropdownMenuThemeData`** is three members: `textStyle`, `menuStyle` (the menu's own `MenuStyle`) and
  `disabledColor`. A dropdown's panel is a menu.

What it costs: "today" is three members beside a day's four functions, a range is a second copy of the picker's
members, and a selected day under the pointer is whatever a function answers for two states. What this design does
better: a day is one part, today and selected are sets laid over it, and a state of either is that set's own.

### Jetpack Compose's Material 3 (the author's reference; `androidx-main`, tokens `VERSION: 41.1.19`)

- A date picker is `DatePickerModalTokens` and `DatePicker.kt`: a day's container is 40 by 40 and each day stands in
  48 (`RecommendedSizeForAccessibility`), so the grid is 336 wide; a day and a weekday are in `BodyLarge`; today has
  a 1dp `Primary` outline and a `Primary` label; a selected day is `Primary` under `OnPrimary`; a disabled day uses
  `DisabledAlpha`, 0.38 (`ColorScheme.kt`), "as there are no token values for the disabled states"; a range's band is `SecondaryContainer`, 40
  tall, under `OnSecondaryContainer` labels.
- A time picker is a dial or an input (`TimePickerTokens`, `TimeInputTokens`): a clock face on
  `SurfaceContainerHighest`, a selector in `Primary`, and the hour and minute in `DisplayLarge`.
- A dropdown is a box "expected to contain a `TextField` (or `OutlinedTextField`)" and a menu
  (`ExposedDropdownMenu.kt`'s summary), and the menu is `SurfaceContainer`, extra small corners, level 2, in
  `MenuTokens` and in `OutlinedAutocompleteTokens` alike.
- **No file of it is a file upload.**
- **Google's token set also states a docked date picker and a select** (`md.comp.date-picker.docked`,
  `md.comp.outlined-select`, in Material Components Web's tokens at v0.161): a container 360 wide at the large
  corner and level 3, a date container of 48 with a state layer of 40, days outside the month in `OnSurfaceVariant`,
  and a select's menu whose selected item stands on `SurfaceVariant`.

### SwiftUI, .NET MAUI and Blazor

- **Apple** publishes no value. A date picker is compact ("a button that displays editable date and time content in
  a modal view"), inline, wheels or automatic, in four modes (`pickers.json`).
- **MAUI's `DatePicker`** "invokes the platform's date-picker control": it states `TextColor` and `FontSize` for the
  closed field and nothing of the calendar (`datepicker.md`).
- **Blazor's** and Fluent UI Blazor's pickers were not read.

### The design systems, for which parts each has and what a state changes

| System | A calendar | A picker's panel and its rows | A drop area | Read in |
|---|---|---|---|---|
| Material 3 | a day (unselected, today, selected, in a range; a state layer per condition; outside the month in the docked one), weekdays, a header, a year grid | a menu: container, an item of 48 in `LabelLarge`, a selected item's container | none | the token files |
| Fluent 2 | a day button of 24 in a cell of 28; today a filled circle of 20; a selected fill, with corner styles of its own (`useCornerBorderAndRadiusStyles`, not read through); days outside the month lightened; hover and pressed | a listbox and an option with hover, pressed, the active option's ring, disabled, a check; a time picker is a combobox of times | not read | `useCalendarDayGridStyles`, `useOptionStyles`, `useListboxStyles`, `useTimePickerStyles` |
| Carbon | a day with today, selected, today and selected, in range (`_flatpickr.scss`, read for its states only) | not read | a drop container and a row per file (`_file-uploader.scss`, read for its parts only) | the two files |
| Polaris | not read past its name | none | a dashed border; hover; a dragged file (`isDragging`, with an overlay of a solid border and another fill); an error; disabled; three sizes | `DropZone.module.css` |
| Ant Design | not read | not read | a dashed border, the primary colour on hover, disabled | `upload/style/dragger.ts` |
| Apple | no values | no values | none | the HIG's data |

## The start, measured

- **`CalendarTheme` holds 20 loose members** and `InputTheme` keeps three until this slice (`PanelElevation`,
  `PanelBorderColor`, `PanelRowHeight`, by #815's design). The census has 45 lines tagged `#2573`
  (`inputs-and-pickers.baseline.txt`): `Calendar` 7, `TimePicker` 18, `FileUpload` 10, `DateTimePicker` 1, and nine
  members of `CalendarTheme` that move nothing because no cell draws an open picker.
- **A day's three looks are written in `Calendar.Cell`**: a selected day is `Colors(Variant.Primary).Base` under
  `OnBase`, today a ring and a numeral in `Base`, and a day out of range the whole cell at
  `IAppTheme.DisabledOpacity`. The cell is the mark: one box of `CellSize`, round.
- **A range is not there**: "What C15 asks for and this does NOT do yet: range selection (endpoints plus the band
  between), the year grid a title tap opens, and swipe-to-page" (`Calendar.cs`). Days outside the month are holes.
- **A panel is written three times** (`Select.cs`, `TimePicker.cs`, `DatePicker.cs`): `theme.Surface`, a border of
  `theme.Border`, elevation 2, the field's own radius for the first two; and its rows twice: a selected row on
  `Colors(Variant.Primary).Subtle` under `OnSubtle`, the row the keys stand on and a hovered one on
  `SurfaceSubtle`, a group's heading in Caption on `TextMuted`. A time picker's panel is 260 tall, a constant.
- **A drop area is the field's container**: `FileUpload` reads `InputTheme`'s fill, border and radius, and writes the
  rest: 24 of padding, a dragged file's look (`Colors(Variant.Primary).Subtle` under a 2dp border of `Base`, on a
  rebuild from `DropTarget.OnDragOverChanged`), 0.6 of opacity while disabled, and each file's row
  (`theme.Surface`, a 1dp border, a failed status in `Colors(Variant.Destructive).Base`). Its border is solid.
- **A dashed border is already in the vocabulary**: `BorderLine.Dashed`, which `ThemeBorder` carries (#712).
- **A band that joins across days needs nothing new**: a week is a `Row` of gap 0 whose cells are `CellSize` wide,
  so a box that fills each cell of a range meets the next one's, and an end's half is a positioned box. It is
  boxes; what is missing is the selection, the keys and what is said.
- **`CultureSwitcher` writes no look**: it builds a `SegmentedControl` or a `Menu` and takes a `SegmentedTheme`
  (`CultureSwitcher.cs`). The issue lists it; there is nothing of it to move.
- **The census against the tree.** `Select`'s 21 lines are tagged `#815`, and #815's design hands its panel's rows
  here. The reason of `CalendarTheme.PanelBorderWidth` says "read by DatePicker.cs, MenuPanel.cs, Popover.cs": the
  last two read `MenuTheme`'s member of the same name, so the reason is a search by name.
- **`DatePicker` on a compact window** opens its calendar in a `BottomSheet` and hands it `CalendarTheme.PanelFill`
  through an internal `Fill`.
- No app states a member of `CalendarTheme`: the five apps were searched, and only Auth names it, to forward a
  theme's own.

## Decisions

### D1. A picker's panel and its rows are one record of the field's slot

```csharp
public sealed record InputTheme           // #815's, with one member more and three fewer
{
    public OptionsTheme? Options { get; init; }   // the panel a Select and a TimePicker open
    // PanelElevation, PanelBorderColor, PanelRowHeight go
}
public sealed record OptionsTheme
{
    public PartStyle? Container { get; init; }    // the panel: fill, border, corners, elevation, padding
    public OptionParts? Rest { get; init; }
    public OptionParts? Highlighted { get; init; }   // laid over the option the keys stand on
    public OptionParts? Selected { get; init; }      // laid over the chosen option
    public PartStyle? GroupLabel { get; init; }
    public float? Gap { get; init; }              // from the field to the panel
    public float? MaxHeight { get; init; }
    public PresenceLook? Enter { get; init; }     // #2575's
    public PresenceLook? Exit { get; init; }
}
public sealed record OptionParts { PartStyle? Row, Label, Check; }
```

- **It hangs on `InputTheme`**, which is what `Select(style:)` and `TimePicker(style:)` take, and inside #815's
  `Picker` (a whole `InputTheme` laid over for a picker's field) it is laid over in turn.
- **`Highlighted`** is the menu's word (#2575): the focus is on the field, and the highlight follows the keys.
  Hover, pressed and disabled are `Row`'s own diffs, so a disabled option is `Row.Disabled`, and a selected option
  under the pointer is `Selected.Row.Hover`.
- `Label` hands the content an option's builder draws its ink and type, as today. `Check` is the selected option's
  mark, not built where its look, after every layer, states a size of zero (#2575's rule for a part a theme does not
  draw).
- **Why not the menu's slot.** Flutter's dropdown reads its menu's style, and Material's select is a menu. Fluent's
  listbox and option have styles of their own (`react-combobox`), a `Select`'s `style:` is an `InputTheme`, and a panel that read two slots
  would have two orders. A language whose two are alike states the same values twice, which is data.

### D2. The calendar: a cell, the mark in it, and the sets laid over a day

```csharp
public sealed record CalendarTheme
{
    public CalendarParts? Rest { get; init; }
    public CalendarParts? Today { get; init; }      // laid over today's Day
    public CalendarParts? Selected { get; init; }   // laid over the chosen day's Day, after Today
    public IconButtonTheme? Step { get; init; }     // the two buttons that page the month, their `style:`
    public float? HeaderGap { get; init; }
    public float? Gap { get; init; }
    // DatePicker
    public PartStyle? Panel { get; init; }
    public PartStyle? Opener { get; init; }         // the glyph in the field: its ink and its size
    public float? PanelGap { get; init; }
    public PresenceLook? Enter { get; init; }
    public PresenceLook? Exit { get; init; }
    // DateTimePicker
    public float? FieldGap { get; init; }           // between the date's field and the time's
    public static CalendarTheme Default { get; }
}
public sealed record CalendarParts { PartStyle? Title, Weekday, Cell, Day; }
```

- **`Cell` is the place a day stands in and `Day` the mark drawn in it.** `Cell` states the grid's pitch (its width
  and height) and nothing a person sees; `Day` states the mark's size, corners, fill, border, ink and type. Where no
  layer states a size for `Day`, the cell is the mark, one box, which is the tree `Default` builds today. Where one
  does (Material: a mark of 40 in a cell of 48), the mark is a box centred in the cell, and the cell, the whole
  48, is what is pressed.
- **A day out of range is `Day.Disabled`**, laid at build since such a day is no control. `Default` states the
  cell's opacity where the component writes it today.
- **Today then selected, in that order**, so "today stays today when it is picked" is what each language's
  `Selected` says of the ring: `Default`'s removes it, as the component does.
- **The day the keys stand on** is drawn by `Navigable`'s own focus indicator, the theme's (#2531), as today. Whether
  the active cell of a `Navigable` also shows its box's `Focus` diff is task 1.2's to measure; Material states one.
- **A state layer needs no part here**: a day's layer has the day's own size and shape in every file read, so it is
  the `Hover` of `Day`, a colour over the fill (`ThemeColor.Over`).
- `Step` hands the two `IconButton`s their look, as `PaginationTheme.Step` does (#2574).
- **`DatePicker`'s sheet is the sheet's**: on a compact window the calendar rises in a `BottomSheet` drawn by
  `ModalTheme.BottomSheet`, and `Panel`'s fill no longer reaches it. `BottomSheet`'s internal `Fill` goes.
- The 20 loose members go. `Calendar(style:)`, `DatePicker(calendarStyle:)` and `DateTimePicker(calendarStyle:)`
  keep their type.

### D3. The file upload

```csharp
public sealed record InputTheme { public UploadTheme? Upload { get; init; } }
public sealed record UploadTheme
{
    public UploadParts? Rest { get; init; }
    public UploadParts? DraggedOver { get; init; }   // laid over while a file is carried over the area
    public UploadParts? Failed { get; init; }        // laid over a file's row whose upload failed
    public float? Gap { get; init; }                 // between the area, the announcement and the rows
    public float? InvitationGap { get; init; }
    public float? ItemGap { get; init; }
}
public sealed record UploadParts { PartStyle? Area, Title, Hint, Announcement, Item, Name, Status, Reason; }
```

- **`Area`** is the drop area: its padding, fill, corners and border, whose line a layer states dashed
  (`new ThemeBorder(1, ColorRole.BorderStrong, BorderLine.Dashed)`). `Area.Disabled` is the disabled area's look,
  where 0.6 is written today.
- **`DraggedOver`** is a condition the component is told of (`DropTarget.OnDragOverChanged`) and lays over on the
  rebuild it already makes. Polaris's overlay with another border and fill is this set.
- A row's progress bar and its buttons are drawn by their own slots.
- The drop area stops reading the field's container: a theme that restyles its fields no longer restyles its drop
  area with them. `FileUpload(style:)` keeps its type.

### D4. Right to left, long content, the first paint, what is heard

| Question | Answer |
|---|---|
| Right to left | the grid mirrors with its row; the two paging chevrons are drawn mirrored by the glyph's own flag; a date picker's panel hangs from the field's end (`AnchorPlacement.BottomEnd`), the other side; an option's check is at the row's end, after a flexible spacer |
| Content too long | an option's label is one line, cut, as today; a panel scrolls inside `MaxHeight`; a file's name is one line, cut; a reason wraps to three lines |
| Many options | a `Select` and a `TimePicker` build every row of an open panel, as today, with their looks resolved once per build |
| An empty list | an open panel with no option is its `Container` alone |
| The server's first paint | a closed picker is its field; an open one is drawn whole, since every look is data lowered to classes; `Calendar.Today()` is `DateTime.Now` where the tree is built, so the first paint marks the server's day, as today |
| What a screen reader hears, and the keys | unchanged: a day's full name and "today" in words, the grid's one tab stop and arrows, a listbox's options and the option the keys stand on, the upload's button and the announcements of its `LiveRegion` |

### D5. What each language states

**`PhotonTheme`** answers each `Default`: today's looks, so no pin of the variant matrix and no golden moves.

**`MaterialTheme`**, from the token files named:

| Part | Value |
|---|---|
| Calendar (`DatePickerModalTokens`, `DatePicker.kt`, 41.1.19) | a cell of 48 and a mark of 40, round; a day in `BodyLarge` on `OnSurface`; weekdays in `BodyLarge` on `OnSurface`; today a 1dp `Primary` outline and a `Primary` label; selected `Primary` under `OnPrimary`; a day out of range at 0.38; hover a layer of 0.08 of `OnSurfaceVariant`, of `Primary` on today and of `OnPrimary` on the selected day (the docked file's three colours) |
| The date picker's panel | the large corner, level 3, no outline (`md.comp.date-picker.docked`, v0.161). Its fill is a choice this design makes and marks: `SurfaceContainerHigh`, Compose's modal container at 41.1.19, where the docked file, older, states `surface` with a surface tint ("Open", 8) |
| Options (`MenuTokens` 41.1.19, `md.comp.outlined-select` v0.161) | the panel on `SurfaceContainer`, extra small corners, level 2; a row of 48 in `LabelLarge` on `OnSurface`; a selected row on `SurfaceVariant`; no check; a disabled row at 0.38, the list item's token (`ListTokens`) and the state layer's (`StateLayerTokens.DisabledOpacity`), since the select's file states none for an item |
| The upload | Material states none: `Default`'s anatomy with Material's roles and type, said so beside it |

Three values `MaterialTheme` holds today are not Material's, and are corrected: the days stand 40 apart where
Compose lays them 48 apart; a day's numeral is in the Body medium role and a weekday in Body small where the tokens
state `BodyLarge` for both; and a weekday is muted where the token states `OnSurface`.

**What Material states that the catalog has no anatomy for**, said plainly: the modal date picker (a header with a
headline in `HeadlineLarge`, a mode toggle, a text input mode), the year grid, the range picker, and the time
picker, which is a dial or an input and never a list. `MaterialTheme` draws the catalog's `TimePicker`, a list of
times, as Material's menu, which is what Fluent's own time picker is (a combobox of times). Each is weighed under
"Open".

Not stated, because not read: Material's guidance (`m3.material.io`); the expressive menus' selected item
(#2575's design names their files); Fluent UI Blazor's pickers.

### D6. Where this meets spacing as a theme token (#2448)

#2448 makes a spacing a `Space` and retypes every spacing member of the slots; its design lists `CalendarTheme`'s
`Gap`, `HeaderGap` and `PanelPadding`, and says "sizes stay `float`". Whichever lands second writes these:

| A spacing: `Space?` once #2448 is on `main` | A size: `float?` either way |
|---|---|
| `OptionsTheme.Gap` (and `Anchored.Gap`, which it feeds and #2448 retypes) | `OptionsTheme.MaxHeight` |
| `CalendarTheme.HeaderGap`, `.Gap`, `.PanelGap`, `.FieldGap` | |
| `UploadTheme.Gap`, `.InvitationGap`, `.ItemGap` | |
| every `PartStyle.Padding` (`Panel`'s, `Area`'s, `Row`'s, `Item`'s) | every `PartStyle.Width` and `.Height` (a cell, a mark, a row) |

Each `Default` states a spacing as the step the component writes today, never its number. `PanelPadding` leaves
#2448's list, folded into `Panel.Padding`. A mark is centred in its cell by layout, so no spacing is added to a
size here.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts and sets | a part look becomes a `BoxStyle` | read directly | a closed field; an email opens nothing | the census: the family's file holds only `kept:` for these components, and it draws an open `Select`, `TimePicker` and `DatePicker`, a day that is today, one selected and one out of range, an area under a carried file and a failed row, so no member moves nothing; `ThemeSlotsTests`; a source test per component |
| A mark in a cell | two boxes where a layer states the mark's size, one where none does | the same boxes | none | Material's grid 336 wide with marks of 40, on both targets; `Default`'s markup unchanged |
| A dashed area | `border-style` | the dashed stroke #712 draws | none | a golden of the area at rest and under a carried file, on both targets, an assertion beside each |
| Material's calendar and options | | | | one golden both targets are compared with per component, an assertion beside each (today's outline, the selected day, the selected row), and the same calendar in Compose beside it |
| Focus, roles, keys | | | | the accessibility tree and the keys of each component, equal on both targets and to today's, pinned before the first edit |

**What a target itself cannot do.** An email draws a picker's closed field and opens nothing. Nothing else.

## The slices

The plan gave the family 5 points. It is 11, in three slices that each hold something a person can use.

| # | What holds | Type | Points | Breaks or adds | Issue | Depends on |
|---|---|---|---|---|---|---|
| K1 | A picker's panel and its rows take their look from the theme | User Story | 3 | breaks | new, under #2573 | #815; #2575's O1 for `Enter` and `Exit` |
| K2 | A calendar's days and a date picker's panel take their look from the theme | User Story | 5 | breaks | new, under #2573 | #815; O1 |
| K3 | A file upload's drop area and its rows take their look from the theme | User Story | 3 | adds | new, under #2573 | #815, #712 |

**Breaks, so before the tag: 8** (K1: three members of `InputTheme` go; K2: the 20 of `CalendarTheme` go).
**Adds: 3** (K3: a record arrives and no member leaves; it can follow the tag with nothing broken, and the census
keeps `FileUpload`'s ten lines until it lands).

#2573 stays as the parent and closes with the last. The three touch different records and run beside each other.

## The surface that moves

Arrive: `OptionsTheme`, `OptionParts`, `InputTheme.Options`, `CalendarParts`, `CalendarTheme`'s members of D2 and
its `Default`, `UploadTheme`, `UploadParts`, `InputTheme.Upload`. Go: `InputTheme.PanelElevation`,
`.PanelBorderColor` and `.PanelRowHeight`, and the 20 members of `CalendarTheme`. The lines an app meets:

- `new CalendarTheme { CellSize = 44 }` is `new CalendarTheme { Rest = new() { Cell = new() { Width = 44, Height =
  44 } } }`.
- `TodayRingWidth = 2` is `Today = new() { Day = new() { Border = new ThemeBorder(2, ThemeColor.Of(ColorRole.Base,
  Variant.Primary)) } }`.
- `PanelRadius = 16` is `Panel = new() { CornerRadius = new CornerRadii(16) }`.
- `new InputTheme { PanelRowHeight = 40 }` is `new InputTheme { Options = new() { Rest = new() { Row = new() {
  Height = 40 } } } }`.

Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`, the bridge's pinned JSON,
`docs/design/tokens.json`, the wiki's Fields and Styles page in five languages under each release's mark, the
Upgrading entry for the lines above, and the served runtime's delta. The company site states none of these slots.

## Open, the owner's

Each recommendation first. The ones with points only add, and are in no slice.

1. **The split and its 11 points.** Recommended: as tabled, K3 after the tag if the tag is near.
2. **A range of days** (Material, Carbon, Flutter): `Calendar` chooses two ends, and a band joins the days
   between. The band is boxes the vocabulary has; the work is the selection, the keys and what is said, with
   `InRange`, `RangeStart` and `RangeEnd` as sets and a `Band` part. Adds, 8 points. Recommended: after the tag, the
   story C15 already names.
3. **Days outside the month, drawn** (Fluent, Material's docked picker): an `Outside` set, drawn only where a layer
   states it. Adds, 2 points. Recommended: #2454, with the language that needs it.
4. **The year grid, and the month and year a title opens** (Material, C15's own fence). Adds, 5 points.
   Recommended: after the tag.
5. **Material's modal date picker and its time picker's dial and input**: components the catalog does not have.
   Adds, more than 13 points together. Recommended: stories of #2454, each with its token file named here.
6. **A carried file's look with no rebuild**: a diff a box shows while its `DropTarget` is under a carried file, as
   `Hover` is. Adds, 3 points. Recommended: not now; the rebuild is one per entry and one per exit.
7. **The options in the menu's slot** (D1). Recommended: no, as written.
8. **The fill of Material's docked panel** (D5). Recommended: `SurfaceContainerHigh`, as Compose's modal picker,
   until #1045 pins one version of Google's tokens and reads the docked file at it.
9. **The names**: `OptionsTheme`, `Check`, `GroupLabel`, `Cell` and `Day`, `Step`, `Opener`, `FieldGap`,
   `DraggedOver`, `Failed`, `Reason`.

## Sources, each read on 2026-12-27

- Compose Material 3 at `androidx-main`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `tokens/DatePickerModalTokens.kt`, `TimePickerTokens.kt`, `MenuTokens.kt`, `OutlinedAutocompleteTokens.kt`,
  `ListTokens.kt`, `StateLayerTokens.kt` (each `VERSION: 41.1.19`), `DateInputModalTokens.kt` (`v0_161`),
  `TimeInputTokens.kt` (`v0_210`), `DatePicker.kt` (its defaults and constants), `ExposedDropdownMenu.kt` (its
  summary), `ColorScheme.kt` (`DisabledAlpha`); the folder's listing through GitHub's API
- Material Components Web at `master`, under
  <https://raw.githubusercontent.com/material-components/material-components-web/master/packages/mdc-tokens/v0_161/>:
  `_md-comp-date-picker-docked.scss`, `_md-comp-outlined-select.scss`
- Flutter at `master`, under <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>:
  `date_picker_theme.dart`, `time_picker_theme.dart`, `dropdown_menu_theme.dart`
- Fluent UI React v9, under <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/>:
  `react-calendar-compat/…/useCalendarDayGridStyles.styles.ts`, `react-combobox/…/useOptionStyles.styles.ts` and
  `useListboxStyles.styles.ts`, `react-timepicker-compat/…/useTimePickerStyles.styles.ts`
- Carbon at `main`: `date-picker/_flatpickr.scss` and `file-uploader/_file-uploader.scss` under
  <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/>
- Polaris: <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-react/src/components/DropZone/DropZone.module.css>
- Ant Design: <https://raw.githubusercontent.com/ant-design/ant-design/master/components/upload/style/dragger.ts>
- Apple, from the page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/pickers.json>
- .NET MAUI: <https://raw.githubusercontent.com/dotnet/docs-maui/main/docs/user-interface/controls/datepicker.md>

Not read: <https://m3.material.io>; Compose's `DateRangePicker.kt` and `TimePicker.kt` past their names, and
`ExposedDropdownMenu.kt` and `DatePicker.kt` past what is named above; Flutter's `calendar_date_picker.dart`,
`time_picker.dart` and `dropdown_menu.dart`, and whether Flutter or Fluent has a file upload; Fluent's `Dropdown`,
`Combobox` and `DatePicker` styles, and how its selected days join; Carbon's `_date-picker.scss`; Polaris's
`DatePicker`; Ant Design's date picker tokens and its upload list; Blazor's and Fluent UI Blazor's pickers; a newer
version of Google's docked date picker and select tokens than v0.161; a device or a simulator. Not measured: anything. Group 1
of the tasks is what this rests on.
