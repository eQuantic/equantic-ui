# #2452: every component takes its look from the theme

The plan of feature [#2452](https://github.com/eQuantic/equantic-ui/issues/2452) of epic
[#1035](https://github.com/eQuantic/equantic-ui/issues/1035), written on 2026-12-20 against the tree
this branch was cut from (`cc8d74b9e`), and every claim about the tree re-read on `b760e2941`, with #2464 and #2527 merged. The epic's frame is [README.md](README.md), and the plans
before this one are [#2450's](2450-the-theme-holds-every-value-a-design-system-varies.md) and
[#2451's](2451-the-style-primitives-a-design-system-needs.md). Slices 1 (#2567), 2 (#2568),
3 (#2569, together with #2602) and 5 (#2571) are implemented, and section 6 is the order the slices land in. Two slices of those plans merged while this one was
written, and were read on `main` at `b760e2941` (section 1.3).

Every claim about the tree names the file or the command that shows it. Every claim about a design
system, a framework or a platform names the page it was read on, in section 9, with the date.
`m3.material.io` answered a fetch with its title and no content again (tried on the segmented
button's page), so Material 3 was read from the token files Compose's Material 3 is generated from,
at their version 41.1.19, and from Compose's reference. Apple publishes guidance and no component
values: the two pages of the Human Interface Guidelines read here (segmented controls, text fields)
state behaviour and no number. Carbon, Primer, Polaris, the Atlassian Design System and Lightning
were not read for this plan, and it makes no claim about them.

## 1. The start, measured

| Child | What the issue says | What the tree has on 2026-12-20 |
|---|---|---|
| #813 a DataTable's header takes its text style from the theme | the header is written in `TypeRole.Caption`, muted, in capitals | Half delivered by E6d. The slot states the header's fill, its two colours and whether it is set in capitals (`TableTheme.HeaderFill`, `.DataHeaderColor`, `.SortedHeaderColor`, `.HeaderUppercase`). Its type is still the component's: `TypeRole.Caption` is written twice in `DataTable.cs` (`Role = TypeRole.Caption` for a heading the developer builds, and the `Text` of a heading it writes). The `HeaderRole` the issue asks for would pick among the vocabulary's ten roles, and Cura's header (11.5 over 14, weight 800, tracking 0.6) is none of them. |
| #815 text inputs take their surface and their label's style from the theme | the field is painted with `theme.Surface`, the label in the Label role and `TextSecondary` | The surface is delivered: `Background = … slot?.Fill ?? theme.Surface` (`TextInput.cs`, since E6b, #1242), and `InputTheme.LabelRole` picks the label's role. What is left: the label's colour is `theme.TextSecondary`, written in the component, and its type is a role of ten or nothing. The same file writes five more looks no slot reaches: the focused border (`theme.Colors(Variant.Primary).Base`), the error's border and caption (`Colors(Variant.Destructive).Base`), the leading glyph (`theme.TextMuted`), and the placeholder (`TypeRole.BodyL` in `theme.TextMuted`, although `IAppTheme.Placeholder` exists). |
| #814 a SegmentedControl that does not fit wraps | the segments are one row | Confirmed: `new Row(gap: 0)` inside a box of one fixed height (`SegmentedControl.cs`), and nothing states what happens when the segments are wider than the box. A row can wrap already (`FlexNode.Wrap`). |
| #1383 a code block's inverse slab keeps its colours' More legs | the slab builds half tokens, and the fix waits for the runtime's `ColorToken` twin | Unblocked, not done. The twin carries `moreLight`, `moreDark` and `withMore` now (`shared/css-values.ts`, `design-system.generated.ts`). `CodeBlock.cs` still builds a token from another's dark leg in six places (`new ColorToken(x.Dark, x.Dark)`), and the slab itself is four colours written in the component (`CodeSlab`, `CodeInk`, `CodeInkMuted`, `CodeSlabActive`), one leg each. |

What else the catalog keeps out of the theme's reach, which is the feature's done-when:

- **The slots hold loose numbers and single colours.** Twenty slot records hold 368 members (counted
  from `src/eQuantic.UI.Primitives/Theme/*Theme.cs`, the members with `{ get; init; }`): 185
  `float?`, 99 `ColorToken?`, 14 `int?`, 13 `FontWeight?`, 11 `ShapeScale?`, 11 `EdgeInsets?`, 10
  `TypeRole?`, 21 ladders and nested slots, 3 `bool?` and one list of colours. None is a type style,
  a corner per side, a shadow, a state or a motion. A text's type is spread over as many as four
  members (`TabLabelSize`, `TabLabelLineHeight`, `TabLabelWeight`, `TabLabelTracking`), a state is a
  member of its own where it exists at all (`TableTheme.HoverFill`, `ButtonTheme.QuietFill`), and a
  radius is one number for the four corners.
- **What a kind draws is a switch in the component.** `Button.Build` decides by `Variant` whether
  there is a fill (`Variant is Variant.Outline or Variant.Ghost or Variant.Link ? null :
  colors.Base`), whether there is a border (`Variant == Variant.Outline`), and what a hover and a
  press paint. No slot states a kind, so a theme cannot draw a kind another way, and a language
  cannot add one.
- **Disabled is one opacity for the whole control**: `IAppTheme.DisabledOpacity`, read by 11
  components, each dimming the control or its colours by it.
- **A state can change ten things of a box, and neither its shape nor its size**
  (`Nodes/StyleDiff.cs`: background, foreground, border colour and width, elevation, opacity,
  gradient, backdrop blur, transform, shadows).
- **A control has four sizes** (`SizeVariant`: Small, Medium, Large, XLarge), and the ladder states
  six numbers per size (`ControlsTheme`: height, padding, label size, gap, icon, radius).
- **An icon is one of four sizes or it throws** (`src/eQuantic.UI.Primitives/Nodes/Icon.cs`: "is not on the §07 whitelist
  (16/20/24/32)"), and `eQuantic.UI.Material` says three times that it draws Material's 18dp icon
  at 20 for that reason (`MaterialTheme.cs`: the button, the segmented button and the chip).
- **Some components have no slot at all.** `CatalogCustomizationTests` lists sixteen components
  without a style of their own (the spreadsheet among them, whose slot `SheetTheme` #1545 names). Four
  have no record at all: the three code surfaces ("a code surface's look is the theme's code palette,
  which no slot record carries") and the diagram; the chart's line gives another reason, its data
  palette has no `Merge`.
- **By a count of the sources**, an estimate the census of slice 1 replaces: in the 78 files of
  `eQuantic.UI.Components` and `eQuantic.UI.Charts` that build a tree, 117 `TypeRole.X` are written
  and 7 of them behind a slot's role; 274 reads of a foundation colour (`theme.TextMuted`,
  `theme.Surface`…) and 102 of them as the fallback of a slot's member; 166 `Space.S*`, 53
  `ShapeScale.X`, 17 `FontWeight.X`, 79 `Colors(variant)`, and 60 constants of the component's own.

The consumers. #813, #814 and #815 come from Cura's backoffice, and each says what an app does today
instead: "Nothing". No CSS is removed by this feature, because CSS cannot reach these looks: they are
written by the component. Cura is on `0.2.0-preview.67` and fills no slot (`rg "new \w+Theme\b" src`
finds none), so the field's surface it asked for is adoption once it moves, and the header's type and
the label's style are gaps.

### 1.1 What #938 and #1545 settled, and this plan keeps

`docs/ELEMENT-TREE-PLAN.md` 3.10 is the slots' design, and all of it stands: one record per family,
every member optional and data, on `IAppTheme` as a default member that answers null; the order a
value is resolved in (the instance's own `style`, the family's slot in the nearest `Theme`, the
`Controls` ladder for a sized control, the component's default); `theme.With(…)` for a subtree; and
every member crossing to the browser, held by `ThemeSlotsTests`. #1545 gave every component its
`style` and the developer's own content and builders, held by `CatalogCustomizationTests` and a
baseline per family that only shrinks.

What 3.10 measured is what this plan measures again one level down. It found that "what makes each
one look like itself is written in the component, as constants and literals", and moved the numbers
into slots. The numbers moved; the SHAPE of a look did not: a slot can change how thick an outline
is and cannot say that a kind has none.

### 1.2 What this plan adds to the plans before it, and contradicts in neither

- **#2450's M8** (slice 11, #2481) lets a theme state a variant's hover, focus and dragged fills in
  `VariantColors`. That stays as written: it is the palette. This plan's part look (C1) is where a
  component's part states its own colours per state, and a part that states none reads the palette,
  as today.
- **#2451's P12** makes the focus indicator and the press effect the theme's (#2531, #2532). A part
  that needs its own (Fluent's primary button adds an inner ring in the colour of its label) gains
  the member on the part look when those slices land. Additive.
- **#2451's P8** gives a corner its profile and leaves `StyleDiff` without a corner. C6 adds it.
- **The icon's four sizes** are a paint primitive this plan found, as #2450's found the single
  shadow. It is proposed as a child of #2451 (slice 5 here), as #2482 was.

### 1.3 What merged while this was written

- **#2464, a theme carries typed records (#2564).** `IAppTheme.Values` answers a `ThemeValues`, a
  component reads a record with `context.Theme.Value<T>()` (which fails naming the record) or
  `Values.Get<T>()` (which answers null), a subtree lays its own with `theme.With(values: […])`, and
  `eQuantic.UI.Material` carries its sources, so a page that reaches `MaterialColorRoles` has its
  twin. C2 and C9 are written on it.
- **#2527, every style member is drawn by every realizer (#2562).** `tests/Shared/StyleSurface.cs`
  enumerates the style vocabulary by reflection, and `StyleSample` holds a second value for each type
  a member is set to whole. The census of C0 reads both, so what "a look" is has one definition, and
  a member C6 adds to `StyleDiff` fails that suite until both realizers draw it.

## 2. The model

### 2.1 What the authors state for a component

Read from each author's own files and pages (section 9).

| Author | What a component's specification is made of |
|---|---|
| Material 3 (the token files of Compose's Material 3, version 41.1.19) | One generated file per component, kind or scale, 132 of them. A filled button states a colour per PART and per STATE (`HoveredLabelTextColor`, `PressedIconColor`, `SelectedFocusedLabelTextColor`), an elevation per state (`HoveredContainerElevation = Level1` over a rest of `Level0`; the elevated button rests at `Level1` and hovers at `Level2`), and disabled PER PART: the container at 0.1, the label and the icon at 0.38. A filled text field states eleven parts (container, active indicator, label, input, supporting text, two icons, caret, placeholder, prefix, suffix) across rest, hover, focus, error, error with hover, error with focus and disabled; its container's shape is `CornerExtraSmallTop`, two corners of four; its indicator is 1dp and 2dp while focused; its disabled container is at 0.04. A button has FIVE sizes, each a file: the extra small is 32dp with a 20dp icon and a label in `LabelLarge`, the extra large 136dp with a 40dp icon, a label in `HeadlineLarge` and a 3dp outline. Each size states three shapes: at rest (round or square), pressed and selected. A switch's handle is 16dp unselected, 24dp selected and 28dp pressed. A segmented button's icon is 18dp. A type is always a ROLE of the scale (`LabelTextFont = TypographyKeyTokens.LabelLarge`). The state layer is hover 0.08, focus 0.1, pressed 0.1, dragged 0.16. Motion is one of six scheme tokens (default, fast and slow, each spatial or effects). |
| Compose's Material 3 | `ButtonShapes(shape, pressedShape)`: "Button will morph between these shapes depending on the interaction of the button". `TextFieldLabelPosition`: `Above` ("positioned above and outside the text field container"), `Inside`, and `Cutout` ("cuts into the border when minimized"). A segmented button's multi-select form "lets users choose between two and five items. For more complex choices, or more than five items, use chips", and each segment takes its shape from its index and the count. |
| Fluent 2 (the styles of Fluent UI React v9) | A button has five appearances (`secondary`, `primary`, `outline`, `subtle`, `transparent`), three shapes (`rounded`, `circular`, `square`) and three sizes, each size with its own type tokens (small in `fontWeightRegular`, medium and large in `fontWeightSemibold`), minimum width (64, 96, 96) and icon (20, 20, 24). A state is a token of its own (`colorBrandBackgroundHover`, `colorBrandBackgroundPressed`), and a hover can recolour the icon apart from the label (`colorNeutralForeground2BrandHover`). Disabled is three tokens (`colorNeutralBackgroundDisabled`, `colorNeutralStrokeDisabled`, `colorNeutralForegroundDisabled`), not an opacity. The transition is two tokens (`durationFaster`, `curveEasyEase`). A field's label sits above or beside its control, by orientation, and its message is in `caption1`. A table's header cell is `fontWeightRegular` with a hover and a pressed fill when it sorts. |
| Apple (SwiftUI's reference, the HIG) | A control's look is CODE: a `ButtonStyle` "applies standard interaction behavior and a custom appearance to all buttons within a view hierarchy" through `makeBody(configuration:)`, and a toggle's style is handed its label and whether it is on. Twelve button styles are listed (`automatic`, `bordered`, `borderedProminent`, `borderless`, `plain`, `glass` and a configurable form of it, `glassProminent`, `link`, `card` and two for accessory bars), nine picker styles (`segmented`, `menu`, `wheel`, `inline`, `palette`…), and five control sizes (`mini`, `small`, `regular`, `large`, `extraLarge`). A segmented control: "aim for no more than about five to seven segments in a wide interface and no more than about five segments on iPhone", and "all segments are usually equal in width". |
| Ant Design | Tokens per component: a table has 37 (`headerBg`, `headerColor`, `headerSortActiveBg`, `rowHoverBg`, `cellPaddingBlock` at three sizes, `cellFontSize` at three sizes), a segmented control eight (`trackBg`, `trackPadding`, `itemSelectedBg`…). Its segmented control never wraps: a label that does not fit is cut with an ellipsis, and there is a `block` and a `vertical` form. A button is `color` (default, primary, danger, presets) by `variant` (outlined, dashed, solid, filled, text, link), two axes since 5.21; `type` is "syntactic sugar for colors and variants". |

What the table shows, and what decides this feature:

1. **A component is parts, and each part has a whole look.** A container, a label, an icon, an
   outline, an indicator, a handle, a track. Each has a fill, an ink, a border, a shape, an
   elevation and a type, the kinds of value the two plans before this one settle.
2. **Every part's look varies by state, and states combine.** Hover, focus, pressed and dragged
   come and go under the pointer and the keyboard. Selected, error and disabled are what the
   component IS when it builds. Material states error with focus apart from error with hover.
3. **Disabled is a look, never one opacity.** Material dims the container to 0.1 (0.04 for a field)
   and the label to 0.38. Fluent names three colours.
4. **A kind is a recipe, and every author has another set**: five in Material, five in Fluent,
   twelve in SwiftUI, six variants by a colour in Ant Design, ten values of one enum here.
5. **A size is a recipe too**: its own type role, icon, outline and shapes, and Material and Apple
   have five.
6. **A type is a role of the author's scale**, and no author's scale has the vocabulary's ten.
7. **Some anatomy is the language's.** Where a field's label sits, whether segments are joined or
   slide under a thumb, whether a handle grows.

### 2.2 How the frameworks carry a component's look

- **Flutter.** A `…ThemeData` per component on `ThemeData`, every member nullable.
  `DataTableThemeData` has `headingTextStyle` (a whole `TextStyle`), `headingRowColor` and
  `dataRowColor` (each a `WidgetStateProperty<Color?>`), and the heights. `InputDecorationThemeData`
  has `fillColor`, `labelStyle`, `floatingLabelStyle` and a border per state (`enabledBorder`,
  `focusedBorder`, `errorBorder`, `focusedErrorBorder`, `disabledBorder`). `ButtonStyle` makes most
  members state properties: "Many of the ButtonStyle properties are WidgetStateProperty objects which
  resolve to different values depending on the button's state", and "All of the ButtonStyle
  properties are null by default". A `WidgetStateMapper` resolves a map from combinations of states
  (`WidgetState.hovered & WidgetState.focused`) to one value. It got there property by property, and
  it costs two shapes for one idea: a member per state in the input theme, a function of the states
  in the button's. Its `DataTable` "follows the Material 2 design specification", and its adaptation
  of a component to a platform reaches one widget ("Currently, only Switch.adaptive supports this
  class"): a second language is a second widget library.
- **Jetpack Compose.** Material's components read generated token objects that are internal, and
  offer `ButtonDefaults` functions for colours, elevation and shapes. Another design system keeps
  the components by wrapping each: "wrap them in your own composable functions… You would then
  replace usages of `Button` with `ExtendedButton`", and past a point "it may be better to implement
  components from scratch instead of wrapping them". It costs a wrapper per component per system,
  and every call site names the wrapper.
- **SwiftUI.** The component states what it is and a style draws it, chosen for a hierarchy by the
  environment (`buttonStyle(_:)`). It is the one model here where one call site is drawn by another
  recipe with no edit. It costs a recipe that is code: nothing can read it, lay one value over it,
  or check it.
- **.NET MAUI.** A style holds visual states, each a list of setters: "A .NET MAUI view such as a
  Button can have several different visual appearances depending on its underlying state", the
  common ones being `Normal`, `Disabled`, `Focused`, `Selected` and `PointerOver`, with `Pressed` on
  a button. The states of a group "are mutually exclusive", so a look for two states at once is a
  state someone names.
- **Blazor** styles with CSS and has no model of its own to read here.

Flutter's per-component theme data is what the slots already are. Two things do better than it
here: one shape for a state everywhere (a diff the realizer applies, which is what `BoxStyle`
already has, where Flutter has a member per state in one place and a function in another), and a
census, which none of the pages read describes: nothing in them fails when a widget writes a colour
its theme cannot reach.

SwiftUI's styles are the alternative this plan weighs and does not take (section 8, question 3). A
recipe that is data crosses to the browser in the theme's JSON, is laid over member by member for a
subtree or one instance, is what a token import writes (#1047) and what a contrast check walks
(#1048), and is shown and edited by the Studio (#1038). A recipe that is code is none of those. The
frame already says it: "Each language's component recipes are slots filled from the author's
specification."

### 2.3 The rule that decides every mechanism here

**A component keeps its anatomy and its behaviour, and writes no look. Every look is read from its
slot, part by part and state by state, as values of the kinds the two plans before this one settle.
A language's recipe for a component is that slot, filled from its author's specification. What a
slot cannot say is a gap of the vocabulary and is closed there, never a constant in the component.
A census holds the rule: the catalog is drawn under two themes that differ in every slot value, and
whatever is drawn the same under both is listed, in a baseline that only shrinks.**

The rule of #2450's section 2.3 holds unchanged: a slot is read at build, where the component has
its context, and what it answers is made of tokens the target resolves. The rule of #2451's section
2.3 holds too, and this is its twin one level up. There, a member no realizer draws fails. Here, a
look no slot moves fails.

Anatomy and behaviour stay the component's, as 3.10 says: thresholds, counts, windows, which part
is pressed. Where an author's anatomy is a choice among a few (where a label sits), the choice is a
closed set in the slot, drawn by the one component on every target (C7).

### 2.4 The decisions

**C0. The census.** A suite draws every component of the catalog, in every cell of the variant
matrix and with each of its switches flipped, under a probe theme and under the same theme with
every member of every slot record set to another value. It walks the two built trees, before any
realizer, and collects every look a node carries: the members #2527's `StyleSurface` enumerates (a
colour, a type, a shape, an elevation, an opacity, a motion), and the distances and sizes of the
nodes that hold children (a row's gap, a box's padding), which that surface leaves out. A look that is the same under both is one no slot reaches, and is
a line of its family's baseline, with the slice that moves it or `kept:` and why. The same suite
asks the other way round: a slot member that changes no component is dead. The baselines as first
written ARE the measured start of this feature.

**C1. A part's look is one value.** `PartStyle` states what a part of a component is drawn with,
every member optional: its fill, the ink of what it holds, its border, its shape, its elevation,
its opacity, the look of its content (the type and the icon's size, which `ContentStyle` already
is), its transition, and what each interaction state changes (`Hover`, `Focus`, `Pressed`, and
`Dragged` when #2481 lands), each a `PartDiff`: `StyleDiff`'s mirror, whose colours are `ThemeColor`s,
since a state's colours name roles of the theme as the look at rest does. It mirrors the paint members of `BoxStyle` by name
and by type, held by a test, so when #2528 makes a fill a brush or #712 a border one value the part
look follows in the same pull request. `Merge` lays one over another member by member, as every
slot does. A slot states a part by one member (`TableTheme.Header`) where it has five loose ones
today.

**C2. A text states its type whole: a role of the theme's scale, or a style of its own.** The
part's content look carries both, as `ContentStyle.Role` and `.Type` already do for a box. The
loose members go (`…Size`, `…LineHeight`, `…Weight`, `…Tracking`, `…Role`: 13 weights and 10 roles
among them). A language whose scale has other roles hands the style from its own record of #2450's
M1 (`Type = material.Type.TitleMedium`), and an app hands its own.

**C3. A condition is a look laid over, and disabled is one of them.** What a component IS when it
builds (selected, checked, in error, expanded) is a member of its slot whose type is the
part's own, laid over the part's look by the component: `Selected`, `Error`. Inside
each, the interaction states are the diffs of C1, so "error with focus" is the focus diff of the
error look. Disabled is `PartStyle.Disabled`, a `PartDiff`: a disabled control has no state inside it.
`IAppTheme.DisabledOpacity` stays, as what a recipe that states no disabled look falls
back to, which is Photon's own rule ("a 38% opacity group").

**C4. A kind is a recipe in the slot.** What a button draws for each `Variant` is a table of part
looks in `ButtonTheme`, filled by `PhotonTheme` with what the switch draws today, and the switch
leaves `Button`. So with the icon button, the chip's kinds, the card's and the badge's. A language
maps each variant to its own kind (Material: Primary to filled, Secondary to filled tonal, Outline
to outlined, Ghost to text), and a kind it has beyond those is a named style of its package, a slot
record an app hands as `style:` (`style: MaterialButtons.Elevated`), which #1545 already carries.
`IAppTheme.Colors(variant)` stays the palette a recipe reads.

**C5. The ladder states everything a size varies, and there is a fifth size.** A rung of
`ControlsTheme` gains the label's type as a style (where it has a size alone), the outline's width
and the shapes. `SizeVariant` gains `XSmall`, appended. As delivered by #2570: a rung's type, icon
and shapes are a part look (`SizeStyles`, in `ControlsTheme.Container` and `.CompactContainer`) and
no ladders of their own, so `Icon` and `Radius` leave the ladder with `LabelSize`; the outline's width
is `ControlsTheme.OutlineWidth`; and the size a control takes when none is stated is the theme's
(`ControlsTheme.DefaultSize`).

**C6. A state changes a box's shape and its own size.** `StyleDiff` gains the corner radii and the
box's width and height. The shape glides (Material's button morphs to its pressed shape), and the
size changes the box about its centre without moving its siblings (Material's switch handle). As
designed in #2569's change, against Compose's and Flutter's source: a state's size is legal on a box
that states both of its sides as numbers, and is refused on any other; both glide on the geometry channel
(`StyleChannels.Size`, which now covers the corners, since `All` is a pinned number); a corner glides
as it is DRAWN, held to half the box's shorter side first, as Compose's `lerp` of two corner sizes
does (where a state or a collapsed look names corners and the box states its width or its height); the
part's look mirrors all three (`PartDiff.CornerRadius`, `.Shape`, `.Width`, `.Height`) and
states the size a state replaces (`PartStyle.Width`, `.Height`); and a thumb that widens from an
edge (Flutter's Cupertino switch) is the same member beside a `Transform`.

**C7. An anatomy a language chooses is a closed set in the slot.** Where a field's label sits
(`Above`, `Inside`, `Cutout`, the three Compose names), and what a segmented control does when its
segments do not fit (`Clip`, today's; `Wrap`, which #814 asks for) and how it marks the selected
one (a thumb that slides under it, or the segment itself filled, joined to its neighbours). Each
is drawn by the one component, so on every target. A set gains a member when a language's
specification needs one, in that language's slice of #2454.

**C8. A subtree states its mode.** A node draws what it holds in light or in dark whatever the app
is in, and every token below resolves that leg at the contrast the person set. The code block's
inverse slab is one, and so is any surface a language keeps dark in both modes. It replaces the six
half tokens of `CodeBlock`.

**C9. Every component has a slot.** The code surfaces get theirs (`Code`, beside the palette
`IAppTheme.Code(kind)`, which stays). A component of a package beside the catalog (a chart, a
diagram's own, a language's own component, an app's) states its look in a record of its package,
read from the theme's `Values` (#2450's M1), and the census reads both. As designed on 2026-12-27
(#2576's and #2577's changes): the slot's member is `CodeSurfaces`, since a type cannot declare a
property beside a method of the same name; the diagram's is a slot of the theme too
(`IAppTheme.Diagram`), since `Mermaid` is a component of the catalog and a rendered document lays a
diagram's look over the theme's; and a package's record carries a part's look only once the values'
wire can (R31).

**C10. An icon is drawn at the size its language states.** The four sizes are Photon's own design
system's, and stay its values. They stop being the vocabulary's limit.

## 3. Where the SDK keeps a language from its author's components, and the change that closes each

Each row is a limit of ours, never of a target. None is answered by a narrower design.

| # | The gap | Evidence | The structural change | Slice |
|---|---|---|---|---|
| R1 | Nothing fails when a component writes a look no slot reaches | section 1; 3.10's own measurement, a level up | the census and its baselines (C0) | 1 |
| R2 | A part's look is loose members, one colour each, and its states are members of their own where they exist | 368 members and no state among their kinds; Material's per part, per state tokens; Fluent's state tokens; Flutter's `WidgetStateProperty` | `PartStyle` (C1) | 2 |
| R3 | A text's type is up to four numbers, or a role of ten | `NavigationTheme`'s four tab label members; Material's `LabelTextFont = LabelLarge` and an extra large button in `HeadlineLarge`; Flutter's `headingTextStyle`; #813, #815 | the part's content look (C2) | 2, then each family |
| R4 | Disabled is one opacity over the whole control | `IAppTheme.DisabledOpacity` in 11 components; Material's 0.1 and 0.38 (0.04 for a field's container); Fluent's three tokens | a condition laid over (C3) | 2, then each family |
| R5 | What a kind draws is a switch in the component, and a language cannot state a kind | `Button.Build`; Material's five, Fluent's five, SwiftUI's twelve | a table of part looks per variant, and named styles (C4) | 2, 6 |
| R6 | A state cannot change a box's shape or its size | `StyleDiff`'s ten members; `ButtonShapes(shape, pressedShape)`; `PressedHandleWidth = 28.0.dp` | `StyleDiff` gains both (C6) | 3 |
| R7 | A size states six numbers, and there are four | `ControlsTheme`, `SizeVariant`; Material's five button sizes, each with a type role, an outline and three shapes; SwiftUI's five control sizes | the rung widens, `XSmall` (C5) | 4, delivered by #2570 |
| R8 | An icon is 16, 20, 24 or 32, or it throws | `src/eQuantic.UI.Primitives/Nodes/Icon.cs`; `MaterialTheme.cs`, three times; Material's 18dp, 20dp and 40dp | the vocabulary takes any size; Photon rasterizes a glyph at the size asked, as it does a `Drawing` (C10) | 5 |
| R9 | A field's label is above it, and nowhere else | `TextInput.Build`; Compose's three label positions; Material's filled field, whose label is inside and whose container has two round corners and an indicator | the label's placement, a closed set (C7) | 7 |
| R10 | Segments that do not fit are cut, and segments are a thumb over a track and nothing else | `SegmentedControl.Build`; Material's joined segments, each shaped by its index; #814 | the control's overflow and its selection mark, closed sets (C7) | 8 |
| R11 | A subtree cannot be drawn in another mode, so a surface that is dark in both builds half tokens that lose their contrast legs | `CodeBlock.cs`, seven places (six when this was written), and four colours of one leg each; #1383 | a subtree's mode (C8), and the four colours a set of the code slot laid over inside it (`CodeTheme.Inverse`) | 13, 14 |
| R12 | The code surfaces, the diagram and the chart have a palette and no slot | `CatalogCustomizationTests`' baselines; 18, 14 and 11 `Space.S*` in `CodeBlock`, `CodeCompletionView` and `CodeGoToView` | the `Code` slot, and a package's record in `Values` (C9) | 14, 15 |
| R13 | A foundation colour, a type role, a spacing step, a shape and a constant written in a component reach no slot | the source count of section 1 | each family's slice moves its own, and its baseline goes to its kept entries | 6 to 12, 14, 15 |
| R14 | A slot states one part of a button, and only a `Pressable` is a control. (As first written, this row said a hover reaches the hovered box alone. Measured on 2026-12-22, it does not: since #1391 a box inside an enabled pressable takes that control's hover, focus and press on both targets.) | `ButtonTheme` has `Container` alone; `TextInput` keeps its focus in its own state and rebuilds; Fluent's `subtle` button recolours its icon apart from its label, and its field's wrapper takes the hover and the focus within | `ButtonTheme.Icon`; the `Control` node, a control of several nodes whose parts take its states; a disabled control shows none | #2602, under #2451, after 3 and before 6 and 7 |
| R15 | A fill that is a brush cannot name a role | Apple's prominent glass is tinted with the accent; #2451 types a fill as a brush of tokens | the part look's fill is a brush whose colours are `ThemeColor`s | #2528 |
| R16 | A focus cannot be drawn as rings inside the box | Fluent's inset `boxShadow` of `colorStrokeFocus2`, two rings for `primary` | the theme's focus indicator and inner shadows, then a member of the part look | #2531, #2482 |
| R17 | A press cannot spread from the pointer | Material's ripple | the press effect a language states; until then a press is the layer, whole | #2532 |
| R18 | A button's shape does not change when it is pressed | `ButtonSmallTokens.PressedContainerShape` | the corner joins `StyleDiff`, and the mirror brings it to `PartDiff`, with the theme's step beside it (`PartDiff.Shape`) | 3 |
| R20 | A box glides every channel on one motion | Compose glides a button's state layer in 15 ms, its shape on a spring of damping 1.0 and stiffness 1600, a switch's handle on one of 0.9 and 1400 (`Ripple.kt`, `Button.kt`, `Switch.kt`, read on 2026-12-22); `BoxStyle.Transition` was one `TransitionSpec` | closed: a transition states a motion per channel, and a state the motion into it | #2728, #3012 |
| R19 | A look cannot take a member back: a style that is a whole kind restates the padding and the outline of every recipe it lies over | `MaterialButtons.Elevated` states `Padding`, `BorderWidth` and `BorderColor` for that, and its padding ignores the ladder's density | a member of `PartStyle` that says "the box's own", as `ThemeColor.None` does for a colour | 6 to 12 |
| R21 | A mark that travels between two places of unequal width has a Hero to fly on (#1561), and that Hero matches a tag over the whole screen and draws every flight above everything | `Tabs.Build` draws an indicator per tab that does not slide, where the handoff's B5 draws it "once, translated between tabs"; `HeroFlights.Commit` counts a tag over the commit, so two strips that change together fly neither; `HeroClock.DrawFlights` draws "over all the frame drew", so an indicator in a strip that scrolls leaves it; #814's G4 | `HeroScope`, Flutter's `HeroControllerScope`: tags are matched, and flights drawn, inside it. An extension of #1561's Hero, never a second one | 10 (N1, proposed under #193, beside #1561) |
| R22 | A collapse blends every member in proportion to the scroll | `CollapsedLook.cs` writes `calc(from + (to - from) * var(--eq-collapse, 0))`; Compose's `TopTitleAlphaEasing = CubicBezierEasing(.8, 0, .8, .15)` and `FastOutLinearInEasing` for the container | `BoxStyle.CollapseCurve` | 10 (N4) |
| R23 | A bar's title is at the start, its collapse scales one title, and a destination's indicator is the box around its icon | `AppBar`'s own summary; `SliverAppBar.ExpandedTitle`; `BottomNavigation.Build`; Compose's two titles and its indicator laid out at `totalIndicatorWidth * progress` behind an icon that does not move | closed sets in the slot (`TitleAlignment`, `TitleCollapse`) and the indicator as a part of its own | 10 (N3, N4) |
| R24 | A part enters by one of two motions the vocabulary names and leaves by the same one backwards over a time nothing states; the web plays that exit for a layer alone, and a layer that must fade out another way stays mounted instead | `PresenceMotion` (`Fade`, `SlideUp`); `PresenceClock`'s exit "over Motion.Fast" and the reconciler's `removeChildWithExit`, where "anything else removes immediately" (`Presence.cs`'s "v1 is ENTER only" is stale); `Overlay(open:, motion:)`; Compose's sheet, menu, tooltip and snackbar, each with its own way in and out | `Presence(enter:, exit:)` with `PresenceLook`, on the exit both targets have, for any part; `PresenceMotion`, `Overlay.Open`, `Overlay.Motion` and `Anchored.Motion` go | 11 (O1, proposed under #2451) |
| R25 | A scale is about the box's centre, so a panel cannot grow from the side of what opened it | `Transform2D` has no origin; `Menu.kt`'s `TransformOrigin` from its position provider | `PresenceLook.Origin`, which `Anchored` hands by its placement | 11 (O1) |
| R26 | A part the floor draws cannot be left out by a theme laid over it | `Toast`'s status dot; Material's snackbar has none | a part that states no size is not built and takes no gap | 11 (O2 to O5) |
| R27 | A text cannot be set in capitals but by rewriting its string | `DataTable.Heading`'s `column.Header.ToUpperInvariant()` under `TableTheme.HeaderUppercase`; the handoff's Overline, "the tracked, uppercase eyebrow", which no realizer draws in capitals; CSS's `text-transform`, SwiftUI's `textCase` | `TextCase`, a member of `TypeStyle` that every realizer draws and of the content look that lays it over a role; the tree holds the words as written | 12 (L1, proposed under #2451) |
| R28 | A recipe cannot name one role in light and another in dark | `Card.Build`'s `new ColorToken(Color.Transparent, theme.Border.Dark)`, a half token that drops the border's contrast legs | `ThemeColor.ByMode(light, dark)` | 12 (L5) |
| R29 | A run of a text has no fill behind it and no line under or through it | `TextRun` (a colour, a face, a weight, a slant, a size); Primer's inline code (`padding: 0.2em 0.4em`, a fill, a corner) and Carbon's (a 4px corner on `$layer`); Flutter's `TextStyle.backgroundColor` and `decoration`; a link in a rendered document, which takes the browser's own line on the web and none on Photon | `TextDecoration` on `TypeStyle` and on a run, and a run's fill, corner and inset, drawn by every realizer | 14 (T1, proposed under #2451) |
| R30 | A line on a canvas is solid | `ICanvasPainter.Line(from, to, color, strokeWidth)`; G2's grid, `gridLineDash: [3, 4]` | the painter's line takes a `BorderLine`, #712's word | 15 (V3, proposed under #2451) |
| R31 | A record of a theme's values cannot hold a part's look, and a record laid over a theme's replaces it whole | `ThemeRecordShape` refuses an abstract member, and a part's fill is a `ThemeBrush` whose shape is the abstract `Brush`, which the wire writes by its kind; `PartStyle`, `PartDiff`, `ThemeBrush` and `ThemeBorder` have no hydration spec; `ThemeValues.With`: "a record replaces the one of its type" | the analyzer accepts what the wire writes; the four types are revived in the browser; `IMergedValue`, a record that says how it is laid over another | 15 (V1, proposed under #2450) |
| R32 | The census cannot see what a canvas draws, nor a record of a package | `BarChart.Draw(ICanvasPainter)`: the gridlines, the baseline and the bars are in no tree it walks; `ThemeSlot.OfTheTheme()` lists properties of `IAppTheme`, and `ThemeSlot.IsRecord` only the vocabulary's records | a painter that records; every `IMergedValue` of the catalog's assemblies with a `Default` is a slot carried in values | 15 (V1, V2) |
| R33 | The code's grid and a sheet's read a look as geometry that is written twice | `CodeMetrics.ContentLeft` and `.ContentTop` (`Space.S3`), handed to `CodeGrid`; `CodeCompletionView.WidthOf`; `Spreadsheet.HeaderWidth`, `.CellPadding` | the slot's inset and sizes are resolved once per build into the numbers the engine is handed | 14 (E1, E3), 15 (S1) |

## 4. The surface that moves

In preview a signature widens and the old one goes. Each slice's own OpenSpec change states its
lines; this is the whole feature's.

| Slice | Arrives | Goes | The line an app meets |
|---|---|---|---|
| 1 | nothing public: a suite and a baseline per family | nothing | none |
| 2 | `PartStyle`, `PartDiff`, `ThemeColor`, `ColorRole`, `VariantStyles`; `ButtonTheme.Container`, a part look per variant, and `.Default`; `MaterialButtons` | `ButtonTheme.LabelWeight`, `.LabelTracking`, `.OutlineWidth`, `.OutlineColor`, `.QuietFill`, `.LinkPaddingX` | `new ButtonTheme { OutlineWidth = 2 }` is the outline kind's border in its part look; an app that set none writes nothing |
| 3 | `StyleDiff.CornerRadius`, `.Width`, `.Height`; `PartDiff.CornerRadius`, `.Shape`, `.Width`, `.Height`; `PartStyle.Width`, `.Height` | nothing | none; a corner that a rebuild changed now glides under `StyleChannels.Size` and `All` |
| 4 | `SizeVariant.XSmall` (appended, value 4); the ladder's label style, outline and shapes per size | `ControlsTheme.LabelSize` as a number | `LabelSize = …` is the label's style at that size |
| 5 | an `Icon` and a `Spinner` of any size | the exception for a size off the four | none: a size that threw is drawn |
| 6 to 12 | each family's slot states its parts as part looks, its conditions and its anatomy sets (`InputTheme.LabelPlacement`, `SegmentedTheme.Overflow` and `.Selection`) | each family's loose members: the `…Size`, `…LineHeight`, `…Weight`, `…Tracking` and `…Role` of a text, and the colour, border and radius members a part look now carries | per member, in each slice's change: `TableTheme { HeaderFill = c }` is `Header = new PartStyle { Background = c }` |
| 13 | the node that states a subtree's mode | nothing public (`CodeBlock`'s private tokens) | none |
| 14 | `CodeTheme` and its records on `IAppTheme.CodeSurfaces`, `With(codeSurfaces:)`, `style:` on the three surfaces; `RunStyle`; `MarkdownTheme` as parts; `TextDecoration` and a run's fill (T1) | `CodeBlock.InkFor`, `.SelectionFor`, `.SurfaceFor`, `.FillerColor`; `CodeMetrics.ContentLeft`, `.ContentTop`; `CodeDiff.WordAlpha`; the 29 members of `MarkdownTheme` | `new MarkdownTheme { TableHeaderFill = c }` is `TableHeader = new() { Background = c }`; an app that states none writes nothing |
| 15 | `IMergedValue`; `ChartTheme` in `eQuantic.UI.Charts`, read from `Values`; `DiagramTheme` on `IAppTheme.Diagram`, `With(diagram:)`; `SheetTheme`'s parts; `ICanvasPainter.Line`'s `BorderLine`; `style:` on `BarChart` and `Mermaid` | three public constants of `BarChart` and three of `BarChartLayout`; the 17 colours of `SheetTheme` and five public constants of `Spreadsheet` | `new SheetTheme { HeaderBackground = c }` is `Rest = new() { Header = new() { Background = c } }` |

Beside the C#: the runtime's twins (`shared/theme-slots.ts`, `shared/theme-bridge.ts`,
`shared/nodes.ts`, the generated design system), the bridge's pinned JSON (`ThemeBridgeTests`,
`ThemeSlotsTests`), the variant matrix's pins and the transpiled pins (both regenerated, their
diffs read: under `PhotonTheme` a recipe as data must lower to the markup the switch lowered to, so
a pin that moves is a defect of the slice), `docs/design/tokens.json` where Photon's own recipes
become values, and the served runtime's budget. The developer surface outside C# does not move.

**The tag decides one thing here** (section 8, question 1): slices 2, 4 and 6 to 12 REMOVE members
of slot records, which are in a contract assembly. After 1.0 a member leaves only in a major.

## 5. Each target, and what holds it

| Mechanism | The web | Photon | Email | The guard |
|---|---|---|---|---|
| C0 the census | none of its own: it reads the tree a component builds, before any realizer, so one run holds every target | the same tree | the same tree | the suite: its enumeration is asserted first (every component of the derived catalog, every slot record), and each baseline only shrinks |
| C1 to C5 the part look, conditions, kinds, sizes | nothing new to draw: a part look becomes a `BoxStyle`, which the realizer lowers as today; the slot's JSON gains a form for each new kind of member, and the runtime's twin reads it | read directly | read directly; an email has no state | the mirror test (`PartStyle` against `BoxStyle`); `ThemeSlotsTests` (every member of every slot crosses, and `Merge` lays every member); the variant matrix unchanged under `PhotonTheme`; the family's baseline of the census |
| C6 a state's shape and size | `border-radius` in the state's rule, the drawn radii written; a box a state sizes is a slot of its resting size holding the box, centred, whose `width` and `height` the state's rule sets (measured: a negative margin moves a block parent) | the control's states reach layout through one type both walks ask; the box answers its parent the resting size and lays out its content in the state's rectangle about the same centre; the radii resolved per frame, held to the rectangle | none | #2527's suite (`StyleCoverageSuite`), which enumerates every member of `StyleDiff`; a cross-pin of the handle's rectangles on both targets; a golden of Material's button pressed and of its switch pressed, with an assertion beside each |
| C7 a label's placement | the label is a box of its own that rests in one of two places and glides between them; a cutout is the border's top side drawn as two runs around the label | the same boxes | above the field | goldens against the token values; the field's accessible name and description unchanged (`openspec/specs/catalog-customization`, "A field's title names it and its helper describes it") |
| C7 segments that wrap | the row wraps, which it can already | the same | one row | the arrows reach every segment on every line, on both |
| C8 a subtree's mode | `color-scheme` on the subtree's box: every `light-dark()` below resolves that leg, the contrast pair included (measured, section 7) | the mode of the emit state for the subtree, which every `Resolve(mode, contrast)` already reads | the stated leg, written inline | a cross-pin of the slab on both targets, in light and dark, at Standard and More: #1383's done-when |
| C9 a slot for every component | the slot crosses as the others do; a package's record as #2464's values do, once a part's look has a form there (R31) | read directly | read directly | `CatalogCustomizationTests`' five `kept:` lines go; the census reads the package's record and what a canvas draws (R32) |
| C10 an icon's size | the SVG at the size asked, as today | the glyph rasterized at the size asked, cached by size, as a `Drawing`'s path is | refused, as an `Icon` is in an email | a golden of 18dp beside 20dp; #2527's suite for `Icon`'s size, whose sample no longer has to be one of four |

**What a target itself cannot do.** Nothing new. An email draws no state, which #2451's plan
already writes as a line of its ladder. Every mechanism here is drawn by both realizers.

## 6. The slices

Vocabulary before components, and `main` whole after each. The points are this plan's estimate, for
the orchestrator to set against what the board delivered before.

| # | What holds | Type | Points | Issue | Depends on |
|---|---|---|---|---|---|
| 1 | Every look the catalog writes is moved by its theme slot, or is listed with the slice that moves it | Task | 5 | #2567, under #2452 | none |
| 2 | A part of a component takes its whole look from one value, at rest and in each state, and a button's kinds are recipes | User Story | 8 | #2568, under #2452 | 1; #2469 (it retypes the same records: whichever lands second resolves the conflict) |
| 3 | A state changes a box's shape and its own size | User Story | 5, designed at 8 | #2569, under #2452 | 2 (the part's look it mirrors; #2527's suite, on `main`, fails on the new members until both realizers draw them) |
| 4 | A control's size states its type, its outline and its shapes, and there is a fifth size | User Story | 5 | #2570, under #2452 | 2 |
| 5 | An icon is drawn at the size its language states | User Story | 5 | #2571, under #2451 | none |
| 6 | Icon buttons, selection controls, chips and progress take every part's look from the theme | User Story | 8 | #2572, under #2452 | 2, 3, #2602; 5 for Material's proof |
| 7 | A text field's every part takes its look from the theme, and its label sits where its language puts it | User Story | 8 | #815, retitled and widened | 2, #2602 (the field is a `Control`), #712 (a focus border that takes no room) |
| 8 | A segmented control states what it does when its segments do not fit, and marks the selected one as its language does | User Story | 5 | #814, retitled and widened | 2 |
| 9 | Pickers, the calendar and the file upload take every part's look from the theme | User Story | 5 | #2573, under #2452 | 7 |
| 10 | Navigation takes every part's look from the theme | User Story | 8 | #2574, under #2452 | 2, 3 |
| 11 | Dialogs, sheets, menus, notices and badges take every part's look from the theme | User Story | 8 | #2575, under #2452 | 2 |
| 12 | A table's header and every part of a list, a card and a tree take their look from the theme | User Story | 8 | #813, retitled and widened | 2 |
| 13 | A subtree is drawn in the mode it states, at the contrast the person set | User Story | 5 | #1383, retitled and widened | none |
| 14 | The code surfaces and the rendered document take every part's look from the theme | User Story | 8, designed at 29 in five | #2576, under #2452 | 2, 13 |
| 15 | A chart and a diagram state their look in a record of their own package, which the theme carries | User Story | 5, designed at 29 in five | #2577, under #2452 | 2, 14 (#2464 is on `main`) |

96 points by this estimate. The four children carried none of the census, the part look or the
families: they named four symptoms of one cause.

**Slice 1** closes R1 and is this plan's OpenSpec change,
`every-look-the-catalog-writes-is-moved-by-a-slot`. Done when the suite derives the catalog and the
slot records by reflection and checks its own enumeration; a look no slot moves fails naming the
component, the kind of look and its value; a slot member that moves nothing fails naming it; and
each family's baseline lists every exception with its reason. It writes no product code.

**Slice 2** closes R2 and starts R3, R4 and R5. Done when `PartStyle` exists with its `Merge`, its
form in the theme's JSON and its twin; `Button` reads a part look per variant and for its disabled
state, and decides nothing by `Variant` itself; `PhotonTheme` states the ten recipes and the variant
matrix's pins do not move; and `MaterialTheme` states Material's five buttons from
`FilledButtonTokens`, `FilledTonalButtonTokens`, `ElevatedButtonTokens`, `OutlinedButtonTokens` and
`TextButtonTokens` (the elevated one as a named style), with the disabled container at 0.1 and the
label at 0.38, and the elevated button's hover one level up. Proof: the census's button entries go;
a golden per kind and state on both targets with an assertion beside each. Delivered by #2568
(`openspec/changes/archive`, `a-part-takes-its-whole-look-from-one-value`), which adds the colour that
names a role (`ThemeColor`), and the gaps it found are rows R14 to R19 of section 3.

**Slice 3** closes R6 and R18. Measured for its design on 2026-12-22, in Compose's source: the button
morphs each corner as it is drawn (`lerp(a.toPx(shapeSize, density), b.toPx(shapeSize, density), t)`),
on `MotionSchemeKeyTokens.DefaultEffects`, a spring of 1.0 and 1600, "to prevent any bounce"; the
switch's thumb is a layout node that takes the pressed handle's size while pressed or dragged,
measures its content again at each size and places itself at its centre less half its size, on
`FastSpatial` (0.9 and 1400; 0.6 and 800 in the expressive scheme). Flutter paints the thumb, with
the radii 8, 12 and 14, and Material Web centres the handle in a container and transitions `height,
width`. It is delivered by the change `a-state-changes-a-boxs-shape-and-its-own-size`, in one pull request
with #2602 (`a-part-takes-its-look-for-its-controls-state`), which teaches the same single type of
Photon's one more node and closes R14. A switch's handle is drawn from its tokens by a sample composed of
the vocabulary, and the catalog's `Switch` takes it in slice 6 (#2572). `MaterialTheme`'s buttons take the
theme's small step while pressed at every size; the pressed shapes the larger sizes' tokens state are
slice 4's (#2570).

**Slice 4** closes R7: Material's five button sizes from `ButtonXSmallTokens` to
`ButtonXLargeTokens`, each with its label's role, its outline and its three shapes. Delivered by #2570
(`a-controls-size-states-its-whole-look`). Four gaps it found are for later slices: a minimum width by
size, which Fluent's button states and `ButtonTheme.MinWidth` cannot (#2454); a field's refusal of the
small sizes, written in the component (#815); the default looks of the segmented control, the stepper
and the code block, still code (#814, #2573, #2576); and a size stated by a subtree, which only a
`Theme` node's `DefaultSize` says today (#2454).

**Slice 5** closes R8. It is a paint primitive, proposed under #2451 as #2450's plan proposed
#2482. Done when an icon of 18dp and one of 40dp are drawn on both targets, `MaterialTheme`'s three
notes go with their 20s, and Photon's own theme still states its four sizes.

**Slices 6 to 12** each take one family of `CatalogCustomizationTests` (the same files, the same
owners), restate its slot as parts, conditions and anatomy sets, fill `PhotonTheme` with what the
components draw today and `MaterialTheme` from the family's token files, and take the family's
census baseline to its `kept:` entries. They run beside each other once slice 2 is on `main`: a
family's slot record and its baseline are its own files.

- **Slice 6** is #2572, delivered in three parts. The first is #2997: an icon button and a chip take
  their look from a table per kind of their slot, at rest, off and on, and Material's come from its
  token files. The second is #2998: a checkbox, a radio, a switch and a slider state a record of parts
  each, at rest and in each condition, with a state layer where a theme states one.
- **Slice 7** is #815. Material's filled and outlined fields from `FilledTextFieldTokens` and
  `OutlinedTextFieldTokens`: the label inside or cut into the border, the indicator, the two round
  corners, every part in rest, hover, focus, error and disabled. Cura's field is the brand's
  measure: a white field in a cream card, its label above in 16 over 22, bold, in the text colour.
  Designed on 2026-12-26 (`openspec/changes/a-text-field-takes-every-parts-look-from-the-theme`): one
  component, `Field`, draws every part around any control; the slot is a set of part looks with the sets laid
  over it in error and read-only; and fidelity needed three things the vocabulary could not say, each closed
  there: a control's parts follow whether its entry holds text (`Populated`, told by the realizer as a focus
  is, so the server's first paint shows a field with a value with its label raised), a state changes a text's
  type (`StyleDiff.Type`), and a border leaves a gap for a child that sits on it (`Border.Cutout`,
  `BorderCutout`). The label is laid out once, at its raised place, and rests by a transform. By that design
  the slice is over 13 points and is cut in three pull requests; `TextArea`, `PasswordInput` and `MaskedInput`
  are not components of the tree; and it waits for #2728 (a motion per channel) for Material's label.
- **Slice 8** is #814. No author read here wraps a segmented control: Compose's page sends more
  than five options to chips, Apple caps the count, Ant Design cuts the label. Wrapping is a brand's
  choice, which the slot states (`Overflow = Wrap`), and Material's package states `Clip`. The
  slice also gives the control Material's own anatomy (joined segments, the selected one filled,
  from `OutlinedSegmentedButtonTokens`), which the thumb over a track cannot draw.
  Designed on 2026-12-26 (`openspec/changes/a-segmented-control-states-its-overflow-and-its-selection-mark`),
  which corrects three things said here. Today's control cuts each label with an ellipsis, so the set is
  `Truncate` and `Wrap`, not `Clip`. The thumb is the selected segment's own fill and never slid, so a thumb
  over a track, joined segments and connected buttons are VALUES of one anatomy (a track, a gap that may be
  negative, a look by place, a selected look) and C7's selection set is not written: the member a sliding
  thumb needs arrives with the HIG in #2454. And Compose's page states its limit of five for the multi-select
  button. By that design the slice is 8 points.
- **Slice 9** is #2573, designed on 2026-12-27 in
  `pickers-the-calendar-and-the-file-upload-take-every-parts-look-from-the-theme` at 11 points and not the 5 above:
  a picker's panel written three times, `CalendarTheme`'s 20 loose members, and a drop area that is the field's
  container. Three slices: a picker's panel and its rows (3), a calendar's days and a date picker's panel (5), and a
  file upload's drop area and rows (3, which only adds). It needs no change to the vocabulary: a dashed border is
  #712's and a part's way in and out #2575's. `CultureSwitcher`, which the issue lists, writes no look. The design
  found three values of `MaterialTheme` that are not Material's: days 40 apart where Compose lays them 48 apart, a
  day and a weekday set smaller than `BodyLarge`, and a muted weekday.
- **Slice 10** is #2574, designed on 2026-12-26 in `navigation-takes-every-parts-look-from-the-theme` and revised
  the day after over the Hero of #1561, at 29 points and not the 8 above: Material's navigation has a colour per part
  and state where `NavigationTheme` has 60 loose members, and three of its looks need the SDK changed (R21 to R23).
  Five slices: a Hero flies inside the scope it stands in (5, proposed under #193, beside #1561), tabs (8), the
  navigation bar and the rail (5), app bars (8), and breadcrumb, pagination and the page indicator (3). The tab
  strip's, the bar's and the rail's markup pins move once, with their goldens held: the tab's indicator becomes a
  Hero that flies to the tab that is chosen, as Photon's own handoff asks, and a destination's a box beside the icon.
- **Slice 11** is #2575, designed on 2026-12-26 in
  `dialogs-sheets-menus-notices-and-badges-take-every-parts-look-from-the-theme` at 31 points and not the 8 above:
  thirteen components over four records of 82 loose members, and a way in and a way out no theme states (R24 to
  R26). Five slices: a part states how it enters and how it leaves (8, proposed under #2451), dialogs, sheets and the drawer (8), popovers,
  menus and tooltips (5), toasts, banners and the consent card (5), and badges, avatars and the empty state (5). It
  found two values of `MaterialTheme` that are not Material's: the dialog on `Surface` under a Title large headline,
  and a scrim of 0.43 in the dark scheme where the token states 0.32.
- **Slice 12** is #813, designed on 2026-12-27 in
  `tables-lists-cards-and-trees-take-every-parts-look-from-the-theme` at 23 points and not the 8 above: nine
  components over three records of 56 loose members, and a text's case, which the vocabulary could not state (R27,
  R28). Five slices: a text states its case (5, proposed under #2451), a table's header, rows and cells (5), list
  rows, dividers and swipeable rows (5), accordions and trees (5), and a card's kinds (3). Cura's header is the
  brand's measure, and Fluent's header cell and Ant Design's table tokens two authors'. As first written, this
  paragraph said no data table was found in Material 3. Compose's token directory has no file for one and Flutter's
  follows Material 2, but Google's token set has `md.comp.data-table` (Material Components Web, tokens v0.161), and
  `MaterialTheme` states it. The design found three values of `MaterialTheme` that are not Material's: the elevated
  card on `Surface`, a list's supporting text in the Caption role, and a selected row on the primary variant's
  subtle fill.

**Slice 13** closes R11 and #1383, as the general capability the issue reveals. What slice 14 needs of
it, read on 2026-12-27: the node states the mode for everything under it, the code palette, a gutter's
marker, a mark and the selection included, and `CodeBlock`'s seven half tokens and four fixed colours
leave with it or with slice 14's first part, whichever lands second. The four colours are not the
node's: they are a set of the code slot (`CodeTheme.Inverse`), laid over inside it.

**Slice 14** is #2576, designed on 2026-12-27 in
`code-surfaces-and-the-rendered-document-take-every-parts-look-from-the-theme` at 29 points and not the 8
above: three surfaces and seven views that write 97 looks, a document whose slot is 29 loose members, and
a run of text that cannot say what every author's inline code is drawn with (R29). Five slices: a block's
frame, gutter, rows and marks (8), a diff (3), the views over the code (5, which only adds), a rendered
document (5), and a run's line and the fill behind it (8, proposed under #2451, which only adds). The
realizers draw one mark of a code surface, the caret, and already take its colour from the node, so no
realizer changes for the slot. The views are records of the code slot, never the menu's or the card's,
and their fields and buttons take those families' slots. It corrects three things said here. The slot
cannot be the member `Code` beside the method `Code(kind)`: it is `CodeSurfaces`. The census is under
`tests/eQuantic.UI.Native.Engine.Tests`, and it had never drawn a document past one paragraph, nor a
diagram: 26 of `MarkdownTheme`'s members were listed as moving nothing for that reason alone. And a link
in a rendered document took no colour from the theme on either target, which the document's slice closes.

**Slice 15** is #2577, designed on 2026-12-27 in
`charts-diagrams-and-the-spreadsheet-take-every-parts-look-from-the-theme` at 29 points and not the 5
above, and it closes R12 with the feature. Five slices: a part's look in a theme's values and a record
that merges (8, proposed under #2450, beside #2464), a chart's chrome (5), a chart's marks and a dashed
line on a canvas (3, proposed under #2451, which only adds), a diagram (5), and the spreadsheet's parts
(8). It corrects what this plan said of three things. `ThemeValues` as #2464 built it does not carry a
part's look (R31), so the record of a package waits for that slice. `Mermaid` is no package beside the
catalog: it is in `eQuantic.UI.Components`, so its slot is the theme's. And a chart's marks are drawn by
a callback no census read (R32), where `docs/CHARTS-PLAN.md` had decided they are constants: the design
puts them in the record with today's numbers, as the owner's question. Its last task is the feature's:
every census file holds only `kept:` lines, and #938's and #2452's done-when are read against them.

**What this feature leaves to #2454**, found while reading: the components Material specifies and
the catalog has none of (Compose's token directory names a floating action button and its menu, a
bottom app bar, button groups and a split button, among others), a toggle button, and the numbers of Apple's controls,
which Apple does not publish and #2454 measures from a SwiftUI twin. Each language's slice there
fills the slots this feature shapes, and adds a member to an anatomy set where its author needs one.

## 7. Measured for this plan

In Chrome 159 (headless, 2026-12-20), from one page written for it:

- **A subtree's mode is one declaration, and keeps the contrast legs.** Under a root of
  `color-scheme: light`, a box with `color-scheme: dark` computes the dark leg of
  `light-dark(rgb(255,255,255), rgb(10,10,10))` for what it holds, and a `color-scheme: light`
  inside it the light leg again. A colour read through the shipped pair of contrast toggles
  (`var(--eq-on-more, …) var(--eq-on-std, …)`) computes its standard dark leg inside the dark box,
  and its More dark leg when the toggles are flipped above it.
- **Five segments wrap in a box 390 wide**: Cura's five labels in a row that wraps sit at tops 0,
  0, 0, 34 and 34, and the box is 68 tall.

In the tree, by the commands section 1 names, and by counting: 247 `Variant.X` under `src/` and
`samples/`, 43 of them `Outline`, `Ghost` or `Link`; 128 `slot?.X ?? <number>` and 103
`slot?.X ?? theme.Y` in the components.

Not measured: anything on Photon or on a device, and no build was run. Each slice's first task is
the measurement its design rests on.

## 8. Open

1. **The slots' shape and the tag.** Slices 2, 4 and 6 to 12 fold loose members into part looks,
   which removes them. The slot records are in a contract assembly, and #938 and #1545 are in the
   1.0 milestone. Folded before the tag, the slots ship in the shape a language needs. Folded
   after, each removed member waits a minor as `[Obsolete]` and leaves in 2.0, and two shapes of one
   look live side by side until then. It is the question #2448 answered for spacing. Decided on
   2026-12-21: the slot slices land before the tag.
2. **A control's emphasis and its tone as two axes.** `Variant` is one enum of ten: seven tones
   (Primary to Tertiary) and three emphases (Outline, Ghost, Link). A destructive outline cannot be
   asked for. Ant Design split the two in 5.21, and SwiftUI has a style and a role. With C4 every
   kind an author states can be drawn (by the variant's recipe, or a named style), so no fidelity
   waits on this; what it would buy is the call site. It changes `Button`'s signature, so the tag
   decides it too. Not sliced. What would settle it: the owner's call, and the kinds each language
   of #2454 turns out to need.
3. **A recipe that is code.** SwiftUI's styles draw another anatomy from the same call site. #2464
   opens the route a language's code takes to the browser, so a recipe could be a class of the
   language's package. This plan keeps recipes data, for the reasons of section 2.2, and anatomy a
   closed set. If #1045 meets an anatomy no closed set can name, that is where a recipe of code is
   weighed, with the component that needs it as the evidence.
4. **A condition as a member, or as a set of states.** Answered by slice 2: a condition is a member
   of the slot, a `PartStyle` laid over the part's look, and disabled is `PartStyle.Disabled`, a
   `PartDiff`. Flutter's `WidgetStateMapper`, one ordered list of state combinations per value, says
   "error and hovered" in one line and costs a resolver in every component, a rule of precedence, and
   a value nothing can merge member by member. A combination that is not the two laid over each other
   is a member the family names. Slice 7's field is the test: its tokens have the most combinations of
   any file read.
5. **A state's size on Photon.** C6 resizes a box about its centre without moving its siblings.
   Whether a box whose size changes with a state may hold flexible children is slice 3's to settle,
   against Compose's switch. Settled by #2569's design: it may. Compose measures the thumb's content
   again at the animated size (`Constraints.fixed(actualSize, actualSize)`), so the box's content,
   flexible or not, is laid out in the state's rectangle on both targets, and only the box's own
   size must be stated.
6. **The names.** `PartStyle`, the placement's three (Compose's `Above`, `Inside`, `Cutout`), the
   node of C8 (a parameter of `Theme`, or a node of its own). The owner's ear.
7. **Capitals.** `TableTheme.HeaderUppercase` is a look written as a `bool`, and the component
   upper-cases the string. SwiftUI makes it a case of the text. Whether a text's case belongs to the
   content look, drawn by the realizers so that a screen reader hears the words as written, is
   slice 12's to settle. Not read: what a screen reader announces for a transformed text. Settled by #813's design
   on 2026-12-27: a case of the content look (`TextCase`, R27), never a `bool` of a slot. The tree, the web's
   document, a copy and Photon's semantics hold the words as written; what a browser hands a reader for a text it
   draws in capitals is the browser's, and the CSS Working Group's issue 3775 says browsers "expose the transformed
   text, universally", which is what every reader is handed today.
8. **The token version.** Compose's files read today are at 41.1.19, and they differ from what
   `MaterialTheme` holds (its navigation bar is 80dp; the tokens state 64, and 80 for the tall one).
   #1045 pins one version and takes every value from it; the slices here state the files they read.
9. **Who states the look of a package for a design language.** A language's package references the
   vocabulary only, and a chart's record is `eQuantic.UI.Charts`' (C9), so Fluent's or Ant Design's
   axes are stated by a package that references both, or the record moves to the vocabulary as a slot
   beside `IAppTheme.Data`. Raised by #2577's design, which recommends the first and needs the answer
   before its second slice: the record's assembly is its contract. With it, one rule for the SDK's own
   three: the spreadsheet is beside the catalog and its slot is the vocabulary's, the chart is beside
   it and its record is its own, the diagram is in the catalog.

## 9. Sources, each read on 2026-12-20

Read as the page itself:

- Compose Material 3's token files, version 41.1.19, each under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/>:
  `FilledButtonTokens.kt`, `ElevatedButtonTokens.kt`, `ButtonXSmallTokens.kt`,
  `ButtonXLargeTokens.kt`, `FilledTextFieldTokens.kt`, `OutlinedSegmentedButtonTokens.kt`,
  `SwitchTokens.kt`, `NavigationBarTokens.kt`, `StateLayerTokens.kt`, `MotionSchemeKeyTokens.kt`;
  and the directory's listing, through GitHub's API (`StateTokens.kt` answered 404)
- Compose, `ButtonShapes`: <https://developer.android.com/reference/kotlin/androidx/compose/material3/ButtonShapes>
- Compose, `TextFieldLabelPosition`: <https://developer.android.com/reference/kotlin/androidx/compose/material3/TextFieldLabelPosition>
- Compose, segmented buttons: <https://developer.android.com/develop/ui/compose/components/segmented-button>
- Compose, custom design systems: <https://developer.android.com/develop/ui/compose/designsystems/custom>
- Material Web's component folders, through GitHub's API (`docs/components`, `labs`): the segmented
  button is under `labs`, and neither lists a data table
- Flutter, `ButtonStyle`, `WidgetStateMapper`, `DataTableThemeData`, `InputDecorationThemeData`,
  `DataTable`, `SegmentedButton`, `Adaptation`: <https://api.flutter.dev/flutter/material/ButtonStyle-class.html>,
  <https://api.flutter.dev/flutter/widgets/WidgetStateMapper-class.html>,
  <https://api.flutter.dev/flutter/material/DataTableThemeData-class.html>,
  <https://api.flutter.dev/flutter/material/InputDecorationThemeData-class.html>,
  <https://api.flutter.dev/flutter/material/DataTable-class.html>,
  <https://api.flutter.dev/flutter/material/SegmentedButton-class.html>,
  <https://api.flutter.dev/flutter/material/Adaptation-class.html>
- SwiftUI, `ButtonStyle`, `PrimitiveButtonStyle`, `ToggleStyleConfiguration`, `PickerStyle`,
  `ControlSize`, from each page's data: <https://developer.apple.com/tutorials/data/documentation/swiftui/buttonstyle.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/primitivebuttonstyle.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/togglestyleconfiguration.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/pickerstyle.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/controlsize.json>
- Apple, Human Interface Guidelines, segmented controls and text fields, from each page's data:
  <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/segmented-controls.json>,
  <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/text-fields.json>
- Fluent UI React v9, the button's, the table header cell's and the field's styles:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-button/library/src/components/Button/useButtonStyles.styles.ts>,
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-table/library/src/components/TableHeaderCell/useTableHeaderCellStyles.styles.ts>,
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-field/library/src/components/Field/useFieldStyles.styles.ts>
- Ant Design, the table's and the segmented control's tokens and the button's page:
  <https://raw.githubusercontent.com/ant-design/ant-design/master/components/table/style/index.ts>,
  <https://raw.githubusercontent.com/ant-design/ant-design/master/components/segmented/style/index.ts>,
  <https://raw.githubusercontent.com/ant-design/ant-design/master/components/button/index.en-US.md>
- .NET MAUI, visual states: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/visual-states>

Read on 2026-12-27 for slices 14 and 15, each listed in its change's `design.md`: VS Code's theme
colour reference, Primer's `codeMirror`, `diffBlob`, `syntax` and `data-vis` tokens and its markdown
styles, Carbon's code snippet and its axes page, Fluent UI React's cartesian chart styles, G2's theme,
Apple's charts page and Swift Charts' axes, Flutter's `ThemeExtension`, `TextSelectionThemeData`,
`TextStyle` and `MarkdownStyleSheet`, MAUI's `Editor`, Mermaid's theming page and MDN's
`box-decoration-break`. Not reached there: Mermaid's theme source, `carbon-charts`' styles and
`flutter_markdown`'s style sheet on GitHub (404 each).

Read on 2026-12-22 for slice 3 and #2602, each listed in its change's `design.md`: Compose's
`Switch.kt`, `Button.kt`, `internal/AnimatedShape.kt`, `Ripple.kt` and twelve token files at 41.1.19,
Flutter's `switch.dart` and `button_style_button.dart`, Material Web's handle and text field, and
Fluent UI React v9's button, input and switch styles with its token values.

What those pages did not say, so this plan does not claim it: how `WidgetStateMapper` orders its
entries (its page shows the more specific combination first and does not state a rule); the
members of SwiftUI's `ButtonStyleConfiguration`; a style or a number for any Apple control; how
Compose animates a shape's morph or a handle's growth; and Material's guidance for a segmented
button's count, which is on `m3.material.io`.

Not reached: <https://m3.material.io> (the segmented button's guidelines page answered its title
alone), and
<https://raw.githubusercontent.com/material-components/material-web/main/docs/components/README.md>
(404).
