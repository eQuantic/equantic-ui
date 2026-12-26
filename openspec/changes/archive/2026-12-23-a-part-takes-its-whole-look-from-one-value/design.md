# Design

Slice 2 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md` (#2568). It is on the 1.0
path by the owner's decision of 2026-12-21: slices 6 to 12 of that plan fill the types this one defines, and a
member removed from them after the tag waits for a major. So the test of every decision below is whether the
family slices only FILL the shape, and whether Material 3, Fluent 2 and Apple's button styles can each be written
in it exactly as their author states them, as a value and never as code.

Every claim about the tree names the file or the command that shows it, read on `e4d1ea181`. Every claim about a
design system, a framework or a platform names the page it was read on, in "Sources", each read on 2026-12-21.

## Prior art

**Flutter.** A button's look is a `ButtonStyle`: 25 members, 16 of them a `WidgetStateProperty`, a function from
the set of states to a value ("WidgetStateProperty objects which resolve to different values depending on the
button's state"), and "All of the ButtonStyle properties are null by default". A theme's `ButtonStyle` is laid
over the widget's defaults member by member (`merge`: "the non-null fields in `style` have replaced the
corresponding null fields"). The defaults themselves are code that reads the colour scheme where the button is
built: the outlined button's page lists its foreground as "others - Theme.colorScheme.primary", its overlay as
"hovered - Theme.colorScheme.primary(0.08)" and "focused or pressed - Theme.colorScheme.primary(0.1)", and its
side as "disabled - BorderSide(color: Theme.colorScheme.onSurface(0.12))". So Flutter has two shapes for one
idea: a recipe a theme states is values, frozen when the theme is built, and the recipe a widget falls back to is
code that follows the scheme. It got there because a `Color` is a number. It costs the person who restyles one
kind the whole kind (a `ButtonStyle` built from another scheme does not follow a later change of the scheme), and
a function per state per member, which nothing can read, serialize or check.

**Jetpack Compose's Material 3.** Every component token is a KEY, never a value:
`FilledButtonTokens.ContainerColor = ColorSchemeKeyTokens.Primary`, and one function resolves a key against the
scheme in effect where the component is composed (`internal fun ColorScheme.fromToken(value: ColorToken): Color`,
48 branches). An opacity is applied to the resolved role
(`fromToken(FilledButtonTokens.DisabledContainerColor).copy(alpha = FilledButtonTokens.DisabledContainerOpacity)`).
So Google's own recipes are data that names roles, and a subtree under another scheme recolours every component.
The function is internal: an app or another design system cannot write a recipe that way, and wraps each
component instead (`docs/design-systems/2452-…`, section 2.2).

**SwiftUI.** A button's look is code, `makeBody(configuration:)`, handed three facts: "label", "isPressed" and
"role". What that code draws with is late bound: `Color` is "A representation of a color that adapts to a given
context", "SwiftUI only resolves a color to a concrete value just before using it in a given environment", and
`tint(_:)` overrides the accent "for this view". The Human Interface Guidelines' page on buttons states no colour
value, no opacity and no corner radius; it says a primary button "uses an app's accent color, whereas a
destructive button uses the system red color".

**.NET MAUI.** A style's setters hold literal values, and the visual states of a group "are mutually exclusive"
(`Normal`, `Disabled`, `Focused`, `Selected`, `PointerOver`). What follows the theme is a `DynamicResource`:
"while the StaticResource markup extension performs a single dictionary lookup, the DynamicResource markup
extension maintains a link to the dictionary key", and "if the dictionary entry associated with the key is
replaced, the change is applied to the visual element". That is .NET's own word for the idea this design rests
on: a value in a style that is a key, resolved where it is drawn.

**Blazor** styles a component with CSS (its CSS isolation page) and has no model of a control's states to read
here.

**The design tokens format** (the community group's editor's draft, which says of itself that it is not to be
cited as authoritative; the published 2025.10 was not read) has the same idea as its third tier: "A design
token's value can be a reference to another token". No operation on a referenced colour was found in it.

**Fluent UI React v9** states a button as tokens per appearance and per state, each a NAME resolved by the
provider above it: `primary` is `colorBrandBackground`, `colorBrandBackgroundHover` and
`colorBrandBackgroundPressed` under a transparent border; disabled is three names for every appearance
(`colorNeutralBackgroundDisabled`, `colorNeutralStrokeDisabled`, `colorNeutralForegroundDisabled`), with the
background made transparent again for `outline`, `subtle` and `transparent`, and the border for `primary`,
`subtle` and `transparent`.

What they agree on, and what decides this design: **every author's recipe names roles and is resolved where the
component is drawn.** Compose does it with keys, Fluent with names, SwiftUI with a late-bound colour, Flutter's
defaults with code, MAUI with `DynamicResource`. Only a brand's one-off is a literal. What this design does
better than each: the recipe is public data (where Compose's is internal and Flutter's and SwiftUI's are code),
it is one shape for the theme's recipe and the fallback (where Flutter has two), it crosses to the browser, and a
census fails when a component writes a look the recipe cannot move.

`docs/FLUTTER-PARITY.md`'s row for `ThemeData` against `CupertinoThemeData` applies: one theme model serves every
language here, and this slice is the first place a language's component recipe is written in it.

## The start, measured

- `Button.Build` (`src/eQuantic.UI.Components/Button.cs`) decides five things by `Variant`: whether there is a
  fill, whether there is a border, the padding of a link, the hover fill and the pressed fill. Disabled is
  `WithOpacity(theme.DisabledOpacity)` on three colours.
- `ButtonTheme` (`src/eQuantic.UI.Primitives/Theme/ButtonTheme.cs`) holds eight members; six are loose pieces of
  a look.
- **No consumer's theme answers a Button slot.** `CuraTheme`, `SiteTheme` (eQuantic's site) and `FaleiTheme` each
  implement `IAppTheme` whole, state their own `Colors(variant)`, and name `ButtonTheme` nowhere
  (`grep -rn ButtonTheme` over the three `src` folders: 0). Their buttons are drawn by the component's fallback
  from THEIR palette. So the recipe a theme falls back to cannot hold Photon's colours: it has to name roles.
- `FaleiTheme.DisabledOpacity` is 0.45, Cura's and the site's 0.38. The fallback's disabled look reads the theme.
- Their `Label` roles are Bold (Cura), Medium (the site) and a type of their own (falei.pt), and all three
  buttons are drawn semi-bold at 0.1 today, because the component writes the weight. So the fallback states the
  label's type, and does not take it from the role, or three apps change.
- `ThemeSlotsTests.ARecolouredRole_RecoloursTheControlsThatReadIt` holds that a theme which wraps `PhotonTheme`,
  forwards its slots and recolours `BorderStrong` recolours an outline button. A recipe that copied the role's
  token would fail it. Its sibling `NoShippedThemesSlot_CopiesOneOfItsRoles` walks only the records `With` takes,
  so a copy inside a new nested record would pass it unseen.
- The census (`CatalogLookTests`, #2567, pull request #2600) lists 38 looks of `Button` that no slot moves
  (`buttons-selection-and-progress.baseline.txt`): every variant's fill, ink, hover and pressed fill, the label's
  role and scaling, the disabled colours and the spinner's colour.
- A hover is the hovered BOX's, where a focus and a press are the control's
  (`openspec/specs/interaction-states`: "While a box is hovered", against "every box inside it").
- `MaterialTheme` draws `Variant.Secondary` as a filled button in Material's `secondary`
  (`MaterialColors.Secondary`), which is no button of Material's, and its hover is the midpoint of the fill and
  the pressed fill (`VariantColors.Hover`), which is no state layer.

## What Material, Fluent and Apple state for a button, and what the shape must hold

Compose's token files at version 41.1.19, each read whole:

| Kind | Container | Label and icon | Elevation: rest, hover, focus, pressed, disabled | Outline | Disabled |
|---|---|---|---|---|---|
| Filled | `Primary` | `OnPrimary` | 0, 1, 0, 0, 0 | none | container `OnSurface` at 0.1; label `OnSurfaceVariant` at 0.38; icon `OnSurface` at 0.38 |
| Filled tonal | `SecondaryContainer` | `OnSecondaryContainer` | 0, 1, 0, 0, 0 | none | the same |
| Elevated | `SurfaceContainerLow` | `Primary` | 1, 2, 1, 1, 0 | none | the same |
| Outlined | none | `OnSurfaceVariant` | none stated | `OutlineVariant`, 1dp (`ButtonSmallTokens.OutlinedOutlineWidth`) | label at 0.38; outline `OutlineVariant` |
| Text | none | `Primary` | none stated | none | label at 0.38 |

`StateLayerTokens`: hover 0.08, focus 0.1, pressed 0.1, dragged 0.16. `ElevationTokens`: level 1 is 1dp, level 2
is 3dp. `ButtonDefaults.MinWidth` is 58dp and a text button's horizontal padding 12dp. The files state each
state's opacity and NOT the colour of the layer; Flutter's pages state it as the foreground colour (the outlined
and text buttons' overlay is `primary(0.08)` and `primary(0.1)`), and Compose's own indication was not read.

Compose's code departs from its tokens in three places, each under a `TODO(b/588071802)` in its own source: the
tonal button's disabled container is drawn at 0.12 where the token says 0.1; its disabled label reads `OnSurface`
where the token says `OnSurfaceVariant`; and the outlined button's disabled outline is the outline at 0.1 where
the token names `DisabledOutlineColor`. The token above `DisabledLabelTextColor` carries the comment "This value
is outdated, but updating it is a breaking visual change". **This package states the token files' values**, which
is what the issue asks and what four of Compose's five buttons draw, and its page says the three departures.

What each language needs of the shape, and whether it has it:

| A recipe says | Material 3 | Fluent 2 | Apple | Held by |
|---|---|---|---|---|
| a fill, an ink and an outline, each a role | every kind | every appearance | accent, system red | `ThemeColor` |
| a role at an opacity | disabled 0.1 and 0.38 | no | not published | `WithOpacity` |
| a colour laid over the fill | every state layer | no | not published | `Over` |
| its own fill, ink, outline and elevation per state | elevation per state | fill, outline and ink per state | pressed | `PartDiff` |
| disabled per kind | no container for text and outlined | transparent again for three appearances | not published | `PartStyle.Disabled` |
| a kind beyond the ten variants | elevated | none: five appearances | glass, card | a named style |
| its padding | text button 12dp | by size | not published | `PartStyle.Padding` |

What the shape does NOT hold yet, each a limit of ours found here and none of them a narrowing of this slice
(section "Gaps this found"): the icon recoloured apart from the label under the control's hover (Fluent's
`subtle`), a focus drawn as rings inside the box (Fluent), a press that spreads (Material), a fill that is glass
(Apple), and a shape that changes when pressed (Material). Each arrives as a member of the types below, or as
another part beside `Container`, and removes nothing.

## Decisions

### D1. A slot's colour names a role of the theme, or states a token: `ThemeColor`

A new value of the vocabulary, a `readonly record struct`. It is one of: a `ColorToken` of its own; a role of the
theme; or no colour. Either of the first two may be taken at an opacity, and laid over another.

```csharp
Background = ColorRole.Base                                   // the fill of the variant the part is drawn in
BorderColor = ColorRole.BorderStrong                          // a role of the theme
Foreground = ThemeColor.Of(ColorRole.Base, Variant.Primary)   // a role of a variant it names
Background = ColorRole.TextPrimary.WithOpacity(0.1f)                   // Material's disabled container
Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base)  // Material's hovered state layer
Background = brand                                            // a ColorToken converts: a literal, as today
Background = ThemeColor.None                                  // no fill, over a look that states one
```

- `ColorRole` is an enum, append-only like every enum of the vocabulary (`EnumValueAbiTests`): one member per
  `ColorToken` property of `IAppTheme` under the property's name, and one per member of `VariantColors` (`Base`,
  `OnBase`, `Pressed`, `Subtle`, `OnSubtle`, `Hover`). A test derives both lists by reflection and fails when a
  role has no member or a member no role. #2481 appends `Focus` and `Dragged` when `VariantColors` states them,
  and #2450's M7 a surface at a level. A language's own roles (a record of `IAppTheme.Values`) are not keys: its
  theme hands their tokens, which the theme builds whole from its scheme. A key into a record of `Values` is
  additive if a decorated language theme ever needs it.
- `ThemeColor.Resolve(IAppTheme theme, Variant variant)` answers a `ColorToken?`: the role read from the theme
  in hand, `theme.Colors(named ?? variant)` for a variant's role, each leg's alpha scaled by the opacity, and the
  result composited over the resolved `Over`. It is called at build, by the projection of D2, where the component
  has `context.Theme`: #2450's rule 2.3 unchanged, "a slot is read at build, and what it answers is made of
  tokens the target resolves". No node ever holds a `ThemeColor`, so no realizer learns of it.
- `Over` is source-over compositing of straight alpha in sRGB, per leg, More legs included: new
  `Color.Over(Color under)` and `ColorToken.Over(ColorToken under)`, beside `MidpointWith`. Over nothing it is
  the layer itself. It is the tree's own rule for a state, "a real token swap on the same rrect, never an
  overlay" (`BoxStyle.Pressed`), computed where it is resolved. Task 1.3 measures it against what each target
  blends.
- The struct holds a reference to an internal node, so `a.Over(b)` nests without the struct holding itself, and
  every reflection walker (the bridge, `ThemeSlotsTests`, the census) sees one leaf.
- Implicit conversions from `ColorToken` and from `ColorRole`, so a literal is written as it is today and a role
  as its name, and `WithOpacity` and `Over` on a `ColorRole` as on a `ThemeColor` (`ColorRoleExtensions`), named
  as `ColorToken.WithOpacity` is. Each conversion has its static on the runtime twin, as `IconGlyph.fromIcons`
  does.

Why a new type and not a role inside `ColorToken`: a `ColorToken` reaches every realizer, which resolve it by
mode and contrast alone, and a token that named a role would either paint transparent black where one leaked or
make every realizer resolve roles, which is #2448's size of change for colour. Nothing here needs it: the one
place a recipe becomes a node is the projection. Why not `null` meaning "the role the component reads", which is
how 99 slot colours work today: the role a part falls back to depends on its kind and its state, and that
dependence is the switch this slice removes.

### D2. A part's look is one value: `PartStyle`

A `sealed record`, every member optional, with `Merge(under, over)`:

| Member | Type | Mirrors |
|---|---|---|
| `Padding` | `EdgeInsets?` | `BoxStyle.Padding` |
| `Background`, `Foreground`, `BorderColor` | `ThemeColor?` | the same members of `BoxStyle` |
| `BorderWidth` | `float?` | `BoxStyle.BorderWidth` |
| `CornerRadius` | `CornerRadii?` | `BoxStyle.CornerRadius` |
| `Shape` | `ShapeScale?` | none: a step of the theme's shape scale, read with `theme.Shape`; `CornerRadius` wins |
| `Elevation`, `Opacity` | `int?`, `float?` | the same members of `BoxStyle` |
| `Role`, `Type`, `IconSize` | `TypeRole?`, `TypeStyle?`, `float?` | the same members of `ContentStyle` |
| `Transition` | `TransitionSpec?` | `BoxStyle.Transition` |
| `Hover`, `Focus`, `Pressed` | `PartDiff?` | the same members of `BoxStyle` |
| `Disabled` | `PartDiff?` | none: a condition the component knows when it builds (D4) |

The content look is flat, where `BoxStyle` nests a `ContentStyle`, because two of that record's members are not a
look: the census reads a line limit and an alignment as anatomy, "what the component is", so a slot member that
set them would move nothing by its own definition. `Shape` beside `CornerRadius` is the idiom `Role` beside
`Type` already is: the theme's scale by name, or a value of the part's own. Within one look the corners win; over
another look, a step named alone drops the corners beneath it, so the nearest layer wins here too.

**One projection.** `PartStyle.ApplyTo(BoxStyle box, IAppTheme theme, Variant variant = Variant.Primary,
bool disabled = false)` answers the box with every member the look states laid over it, colours resolved (D1),
the three content members merged into `box.Content`, and the three diffs resolved into `StyleDiff`s. A member the
look leaves null keeps the box's. So the component writes the box's anatomy and its ladder's numbers, and the
look is laid over them: the slot order of `docs/ELEMENT-TREE-PLAN.md` 3.10 (the part's look, then the ladder,
then the default) is this one call. Every family slice calls it, and no component copies a part's members by
hand.

**The mirror is held by a test.** `PartStyleMirrorTests` reads `BoxStyle`, `ContentStyle` and `StyleDiff` by
reflection: every member of `PartStyle` and `PartDiff` that names one of theirs has its type (a `ColorToken` as a
`ThemeColor`, a `StyleDiff` as a `PartDiff`, each nullable), and `ApplyTo` sets it. Every member of the three
that the part look does NOT carry is a line of `part-style-mirror.baseline.txt` with its reason: `anatomy` (a
size, a clip, a cursor, a line limit: the component's), or `later` with the issue whose shape it waits for
(`Gradient`, `Glow`, `Patterns`, `BackdropBlur` for #2528's brush; `Shadow`, `Shadows`, `InsetHighlight` for
#2482's list; `BorderSides` for #712's border; `Transform`, `Blur`). A member a later slice adds to `BoxStyle` or
`StyleDiff` fails here until it is mirrored or given a line. That is why those members are left out today: #2451
reshapes each, and a member mirrored now would be removed with it.

### D3. What a state changes is a `PartDiff`

A `sealed record` of what an interaction state, or the disabled condition, lays over the part: `Background`,
`Foreground`, `BorderColor` (`ThemeColor?`), `BorderWidth`, `Elevation`, `Opacity`, with `Merge` and
`Resolve(theme, variant)` to a `StyleDiff`. It is `StyleDiff`'s mirror, held by the same test.

The plan's C1 says each state is a `StyleDiff`. It cannot be: a state's colours name roles as the rest look's do
(Photon's hover is `Colors(variant).Hover`, a quiet button's is `SurfaceSubtle`, Material's is a layer of the
label's colour), and a `StyleDiff` holds tokens. This is the one thing this design corrects in the plan.

`PartStyle.Merge` merges each diff member by member, so a look laid over another restates only what differs:
`new PartStyle { Hover = new PartDiff { Elevation = 3 } }` over a recipe keeps the recipe's hover fill.

### D4. A condition is a look laid over, and disabled is a diff of the part

This settles the plan's open question 4 for every family.

- **What a part IS when its component builds** (selected, in error, checked, expanded) is a member of the
  family's slot whose type is `PartStyle`, laid over the part's look with `PartStyle.Merge` by the component.
  Inside it, hover, focus and pressed are its own diffs, so Material's "error with focus" is `Error.Focus`. No
  resolver, and no second shape beside the diff. A combination that is not the two laid over each other (a
  checkbox selected AND in error fills with the error colour, where selected fills with primary and error draws
  an outline) is a member the family names, which is MAUI's cost and is additive.
- **Disabled is `PartStyle.Disabled`, a `PartDiff`**, because a disabled control has no state inside it, and a
  `PartStyle` that held a `PartStyle` would have no bottom for the three instruments that walk a slot by
  reflection. With `disabled: true`, `ApplyTo` lays it over the rest look and leaves out hover, focus and pressed.
- **A look that states no `Disabled` is dimmed as every control is today**: its `Background`, `Foreground` and
  `BorderColor` at `theme.DisabledOpacity`. That is Photon's own rule (spec §01), it is what `Button` writes
  today, and it is what keeps falei.pt's 0.45. `IAppTheme.DisabledOpacity` stays, as the plan's C3 says.

Flutter's `WidgetStateMapper` is the other shape, weighed in the plan: one ordered list of combinations per
value. It says "error and hovered" in one line and costs a resolver in every component, a rule of precedence the
page does not state, and a value nothing can merge member by member.

### D5. A kind is a recipe: `VariantStyles`, and `ButtonTheme.Container`

`VariantStyles` is a `sealed record` in the shape `SizeLadder` already has: one `PartStyle?` per value of
`Variant`, under its name, and `All`, laid UNDER each. `Of(variant)` is `PartStyle.Merge(All, <its member>)`.
`Merge` merges member by member, each part look merged in turn, and the NEAREST layer wins whole: a variant is read
from the layer over's own member, then its `All`, then the layer under's own member, then its `All`. So a theme that
states a member for every kind in `All` is not undone by the one a recipe beneath it states for a single kind (the
SDK's padding for the link, its outline width): the merged variant member is the under layer's, laid under by the over
layer's `All`, then the over layer's own, and the merged `All` is `All` over `All`. `VariantStyles.Every(look)` answers a table with
that look in every member, which is how a named kind replaces whatever variant it is drawn in. A test holds the
record to the enum: a variant appended later fails until it has its member.

`ButtonTheme` becomes:

```csharp
public sealed record ButtonTheme
{
    public ControlsTheme? Controls { get; init; }
    public float? MinWidth { get; init; }
    /// The container's look in each variant: its fill, its outline, its label's ink and type, its states.
    public VariantStyles? Container { get; init; }
    /// The SDK's own button: what a theme that states no recipe draws, from that theme's roles.
    public static ButtonTheme Default { get; }
}
```

`LabelWeight`, `LabelTracking`, `OutlineWidth`, `OutlineColor`, `QuietFill` and `LinkPaddingX` go. The part is
named, `Container`, so a second part is a second member: the leading icon's own look, when a language recolours
it apart from the label, arrives as `Icon` and reshapes nothing.

`ButtonTheme.Default` is Photon's button as roles, which is the switch as data:

| Member | The look |
|---|---|
| `All` | `Foreground = OnBase`, `Role = Label`, `Type = TypeStyle.OfSize(13, FontWeight.SemiBold, 0.1f)`: the ink on the container is every kind's, so it is stated once (the census read a `Foreground` each kind restated as a member nothing moves) |
| `Primary`, `Secondary`, `Destructive`, `Success`, `Warning`, `Info`, `Tertiary` | `Background = Base`, `Hover = { Background = Hover }`, `Pressed = { Background = Pressed }` |
| `Outline` | `BorderWidth = 1`, `BorderColor = BorderStrong`, `Hover` and `Pressed` `{ Background = SurfaceSubtle }` |
| `Ghost` | `Hover` and `Pressed` `{ Background = SurfaceSubtle }` |
| `Link` | `Padding = EdgeInsets.Symmetric(6, 0)` |

with `MinWidth = Sizing.ButtonMinWidth`. `PhotonTheme.Button` answers it, which is the issue's "PhotonTheme
states the ten recipes", and a `Button` reads each member through three layers, the nearest first: its `Style`,
`theme.Button` and `ButtonTheme.Default`. So Cura, the site and falei.pt, which answer no slot, are drawn by the
same ten recipes from their own roles, as today, and the component's
`?? 1f`, `?? 6` and `?? FontWeight.SemiBold` go with the switch. This is the convention the family slices follow:
**a slot record's fallback is a static `Default` of the record, stated in roles, never literals in the
component.** `IAppTheme.Button` keeps answering null by default: the interface does not move.

### D6. `Button` decides nothing by `Variant`

`Button.Build` builds the box it owns (the height, padding, gap, icon size and radius of the ladder, the minimum
width, `Expand`, one line) and calls `look.ApplyTo(box, theme, Variant, Disabled || Loading)` with
`look` the variant's look through the three layers: `VariantStyles.LookOf(Default.Container, theme.Button?.Container,
Variant)`, with the style's own laid over it. It reads what the three slots merged would read, and merges no other
variant's look: a button that merged the whole slots at each build merged ten looks it never drew, and the frame
after a press allocated 37,216 bytes against a ceiling of 31,744 (`PerfHarnessTests`). The spinner takes no colour and
is drawn in the box's ink, as a leading icon is. `VariantSwitchTests` reads `Button.cs` and fails on any `Variant.`
member in it but the constructor's default.

**The label's size, until slice 4.** The ladder states a label's size as a number (`ControlsTheme.LabelSize`),
and `TypeStyle.OfSize` gives it a line box of 1.25. So the label is set in the look's `Type` at the ladder's
size, on that line box: `type with { Size = size, LineHeight = round(size × 1.25 × 2) / 2, Fluid = null }`
(the expression `OfSize` itself uses, rounding included),
which is byte for byte `TypeStyle.OfSize(size, weight, tracking)` for a look that states a weight and a tracking,
and keeps a face, a slant and a scaling the look states. `WithSize` is not it: measured by hand from its formula,
a 13 over 16 style resized to 15 and 16 gives line boxes of 18.5 and 19.5 where today's are 19 and 20. Slice 4
(#2570) makes a rung a whole type and this rule goes.

### D7. Material's buttons, from the token files at 41.1.19

Every role of Material's five buttons is a role of the vocabulary under `MaterialTheme`
(`MaterialColors.cs`: `OnSurface` is `TextPrimary`, `OnSurfaceVariant` `TextSecondary`, `OutlineVariant`
`Border`, `SurfaceContainerLow` `Surface`, `SecondaryContainer` `Colors(Secondary).Subtle`), so the package's
recipes hold no literal, and `MaterialTheme.FromSeed` and a theme laid over it both recolour them.

| Variant | Material's kind | The look |
|---|---|---|
| `Primary` | filled | `Background = Base`, `Foreground = OnBase`; hover `OnBase.WithOpacity(0.08f).Over(Base)` and elevation 1; focus and pressed the same at 0.1 and elevation 0 |
| `Secondary` | filled tonal | the same from `Subtle` and `OnSubtle` |
| `Outline` | outlined | `Foreground = TextSecondary`, `BorderWidth = 1`, `BorderColor = Border`; hover `TextSecondary.WithOpacity(0.08f)`, focus and pressed at 0.1 |
| `Ghost`, `Link` | text | `Foreground = Primary's Base`, `Padding` 12 on each side; the same layers of that colour |
| `Destructive`, `Tertiary`, `Success`, `Warning`, `Info` | filled, in that group's colours | the filled recipe: it names `Base` and `OnBase`, so one value serves all six |
| `MaterialButtons.Elevated` | elevated | `Background = Surface`, `Foreground = Primary's Base`, elevation 1; hover the layer over `Surface` and elevation 2; `VariantStyles.Every(…)` |

Disabled, for the three with a container: `Background = TextPrimary.WithOpacity(0.1f)`,
`Foreground = TextSecondary.WithOpacity(0.38f)`, `Elevation = 0`. For outlined: the label at 0.38 and the outline
`Border`. For text: the label at 0.38. `All` is `Role = Label` and `TypeStyle.OfSize(14, FontWeight.Medium,
0.1f)`, and `MinWidth` is 58, Compose's own (`ButtonDefaults.MinWidth` in `Button.kt`, read on 2026-12-22 at
https://github.com/androidx/androidx/blob/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/Button.kt),
where the SDK's is 64: a text button with a short label is 6dp narrower, which the four Material gallery goldens show.

Three things change for an app on `MaterialTheme`, each towards Google's own: a `Secondary` button becomes the
tonal one, a hover is the state layer where it was a midpoint, and an outline button's label and outline are
`OnSurfaceVariant` and `OutlineVariant`. Material names no destructive, success, warning or info button: the
filled recipe in the package's colour group is the package's choice, said on its page. A test in the package
holds each recipe COMPLETE: laid over `ButtonTheme.Default` it draws what it draws alone, so no member of
Photon's shows through, and `Elevated` draws the same in every variant.

### D8. A part look crosses to the browser

`ThemeBridge.SlotValue` gains one form per new kind of leaf: a `ThemeColor` (a token as the tuple a slot colour
already is, so a literal's bytes do not change; a role as `{"role","of","opacity","over"}`; none as `"none"`), a
`CornerRadii` and a `TransitionSpec`. `PartStyle`, `PartDiff` and `VariantStyles` are records and cross member by
member as a ladder does. The runtime gains their twins in `shared/theme-slots.ts`, with `ThemeColor.resolve`,
`PartStyle.applyTo` and the two `over` functions, and `ThemeSlotsTests` holds every member to its form and to its
`Merge`, since its walk is by reflection.

`ButtonTheme.Default` exists once: `DesignSystemTsGenerator` writes its twin from the C# value, as it writes
`PhotonTheme`. And the theme's JSON does not repeat it: a slot that IS its record's `Default` is written as the
marker `"default"`, which the browser reads as the record's own default (`slotDefaults`), since it holds the same
value; the members are not repeated in every page, and the slot is not lost: a theme that answers it and one that
answers none (a slot left out) stay told apart, and the generated `photonTheme` answers it too. A slot laid over the
default (`theme.With(button: …)`) is no longer equal to it and is written whole. Task 1.4 measures the bytes either way.

A colour crosses a typed boundary (a part look in a theme's own record, a page's state, a Server Action's result or
argument) through the constructor that takes its members by name, `[JsonConstructor]` and the match
`HydrationSpec` already makes for a get-only member handed to the widest constructor. A type that holds itself (a
`ThemeColor` over a `ThemeColor`) is named by its twin in the spec, which cannot describe it member by member without
cutting the nesting where it began; the twin's own `static $hydration` revives the token, the opacity as a single and the
two colours it holds, however deep. An outline stated as none has a width of 0 in `ApplyTo`, rest and disabled, so
the server and the browser draw no border for it. The opacity crosses with the file's exact float writer, not four
decimals.

### D9. A shipped theme names the role

`NoShippedThemesSlot_CopiesOneOfItsRoles` is widened to every record a slot holds and reads a `ThemeColor`: a
token in a shipped theme's slot that equals one of the theme's roles fails, and the fix is the role's name. The
requirement it holds is rewritten the same way: where a slot left a role's colour null for the component to read,
a recipe names it. `ARecolouredRole_RecoloursTheControlsThatReadIt` keeps its outline button, and gains the case
the consumers are: a theme that answers no Button slot and its own `Colors(Primary)`.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| A part look | nothing new to draw: `ApplyTo` answers a `BoxStyle` | the same `BoxStyle` | the same; an email draws no state | `PartStyleMirrorTests`; #2527's suite is untouched, since no style member arrives |
| A role's colour | resolved before lowering | resolved before the emit | the same | `ColorRoleTests` (the enum against the theme, by reflection); the recoloured-role tests |
| Photon's ten recipes | the markup the switch lowered to | the same commands | the same | `VariantMatrix/Components.Button.txt` and `component-parity.fixture.json` do not move |
| Material's five | a golden per kind and state | a golden per kind and state | none | an assertion beside each golden, of the token's value |
| No look written by the component | one tree for every target | | | the census: `Button`'s 38 lines go, and no `ButtonTheme.…  moves nothing` line arrives |

Nothing here is a target's limit, so there is no ladder.

## The surface that moves

- `eQuantic.UI.Primitives`: `ThemeColor`, `ColorRole`, `PartStyle`, `PartDiff`, `VariantStyles`,
  `ButtonTheme.Container`, `ButtonTheme.Default`, `Color.Over`, `ColorToken.Over` arrive. Six `*REMOVED*` lines,
  each with its getter and its `init`: `ButtonTheme.LabelWeight`, `.LabelTracking`, `.OutlineWidth`,
  `.OutlineColor`, `.QuietFill`, `.LinkPaddingX`.
- `eQuantic.UI.Material`: `MaterialButtons` arrives.
- `eQuantic.UI.Components`: nothing. `Button`'s constructor and its factory are as they are.
- The developer surface outside C#: nothing.
- The migration lines, one for each of the six members (`PublicAPI.Unshipped.feat-a-part-takes-its-whole-look-from-one-value.txt`
  carries a `*REMOVED*` pair for each, 12 lines):

  | Removed | Write instead |
  |---|---|
  | `OutlineWidth = 2` | `Container = new() { Outline = new() { BorderWidth = 2 } }` |
  | `OutlineColor = c` | `Container = new() { Outline = new() { BorderColor = c } }` |
  | `QuietFill = c` | `Container = new() { Outline = new() { Hover = new() { Background = c }, Pressed = new() { Background = c } }, Ghost = new() { Hover = new() { Background = c }, Pressed = new() { Background = c } } }` |
  | `LinkPaddingX = 12` | `Container = new() { Link = new() { Padding = EdgeInsets.Symmetric(12, 0) } }` |
  | `LabelWeight = w` | `Container = new() { All = new() { Type = TypeStyle.OfSize(13, w, 0.1f) } }` (the size is the ladder's) |
  | `LabelTracking = t` | the same `Type`, its tracking |

  An app that set none of the six writes nothing: none of the three consumers does. The wiki quotes one of them,
  `DesignSystem.md` ("A component's own style", `new ButtonTheme { OutlineWidth = 2, MinWidth = 120 }`), and
  `WikiClaimsCompile.OwnStylesAndOptionBuilder` now holds the migrated form for the docs writer to copy.

## Gaps this found, each for another slice

| The gap | Evidence | Where it closes |
|---|---|---|
| A hover reaches the hovered box alone, so a part inside a control cannot follow the control's hover | `openspec/specs/interaction-states`; Fluent's `subtle` button recolours its icon apart from its label on hover | #2602, under #2451, before #2572: a control's hover shows on every box inside it, as its press does. Then `ButtonTheme.Icon` |
| A brush's colours cannot name a role | #2451's P2 types a fill as a `Brush` of tokens; Apple's prominent glass is tinted with the accent | #2528: the part look's fill is a brush whose colours are `ThemeColor`s. Named here so that slice designs it |
| A focus drawn inside the box, as rings | Fluent's `boxShadow: 0 0 0 strokeWidthThin colorStrokeFocus2 inset`, and a second ring for `primary` | #2531 (the theme's focus indicator) and #2482 (inner shadows); the part look gains the member then |
| Material's press spreads from the pointer | `StateLayerTokens.PressedOpacity`; #2451's P12 | #2532. Until then a press is the layer at 0.1, whole |
| The pressed shape | `ButtonSmallTokens.PressedContainerShape = CornerSmall` | #2569 adds the corner to `StyleDiff`, and the mirror test brings it to `PartDiff` |
| The icon at 18dp or 20dp | `ButtonDefaults.IconSize = 18.dp` beside `ButtonSmallTokens.IconSize = 20.0.dp` | #2571, and #1045 pins which |
| A look cannot take a member back: a style that is a whole kind (`MaterialButtons.Elevated`) must restate the padding and outline of every recipe it may be laid over, since a null member keeps the one beneath | `MaterialButtons.Elevated` states `Padding` 24, `BorderWidth` 0 and `BorderColor` none so the text kind's 12 and the outlined kind's outline do not leak; its 24 ignores the ladder's density | a member that says "the box's own" on `PartStyle` (as `ThemeColor.None` does for a colour), with the family slices |

## Measured, and not

Measured for this design: the consumers' themes and slots (the greps above); the line boxes of D6, by hand from
`TypeStyle.WithSize` and `OfSize`; that every role of Material's five buttons is a role of the vocabulary under
`MaterialTheme` (`MaterialColors.cs`).

Measured for the code, on 2026-12-21 (`WhatEachTargetDrawsOfAColourTests` holds the first two):

- **A border's colour beside a width of 0 is drawn by neither target.** The same box with and without
  `BorderColor` lowers to the same markup and rules on the web (a `border` rule appears only with a width), and paints the
  same pixels on Photon's reference backend. So a recipe that states no outline leaves the colour null, and
  `ButtonTheme.Default` does.
- **`Over` against what each target blends**, white at 20 of 255 over `#6750A4` (Material's hover layer over its
  primary): `Color.Over` answers 115, 94, 171; headless Chrome, reading a screenshot of two boxes, 114, 93, 171 (it
  truncates what it composites); Photon's reference backend is held to within one of `Color.Over` by the same test.
  No channel is more than 1 apart, under the 2 the golden harness tolerates, so the finding does not stop group 2.
- **The theme's JSON, before the change**: 11,740 bytes under `PhotonTheme` (its `button` slot
  `{"minWidth":64,"labelWeight":"semiBold","labelTracking":0.1,"outlineWidth":1,"linkPaddingX":6}`) and 9,019 under
  `MaterialTheme` (written with a stub for its one record). After: see the pins `theme-bridge.photon.json` and
  `part-style.fixture.json`; Photon's slot is `ButtonTheme.Default`, which is not written.
- **The colour Compose draws a state layer in** is the content colour: `Ripple.kt` (androidx-main), "the color of the
  ripple state layers. This color is usually the same color used by the text or iconography in the component", read from
  `LocalContentColor` when none is given, with `RippleDefaults.RippleAlpha` taken from `StateLayerTokens`. So a state
  layer is the label's colour, as Flutter's pages state it, and the recipes stand.

Not measured: the browser's own composite of a layer in dark mode, and a Compose screenshot of a hovered outlined
button.

## Open

Settled on 2026-12-21 by the epic's session, unless the owner objects:

1. **The names** stand: `ThemeColor`, `ColorRole`, `PartDiff`, `VariantStyles` with `All` and `Every`, `ApplyTo`, `ButtonTheme.Container` and `.Default`. Each names what it is in no target's language.
2. **#2451's slices that reshape `BoxStyle`** (#2482, #2528, #712) reshape the part look in the same pull request. They land before the tag: the owner decided so on 2026-12-21, as for the slot slices of #2452.
3. **A variant's emphasis and its tone as two axes** stays the plan's open question 2. Nothing here waits on it.
4. **A part that follows its control's state** is [#2602](https://github.com/eQuantic/equantic-ui/issues/2602), under #2451, before #2572.
5. **The estimate** is 13 points on the board.

## Sources, each read on 2026-12-21

- Compose Material 3's token files, version 41.1.19, each under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/>:
  `FilledButtonTokens.kt`, `FilledTonalButtonTokens.kt`, `ElevatedButtonTokens.kt`, `OutlinedButtonTokens.kt`,
  `TextButtonTokens.kt`, `StateLayerTokens.kt`, `ButtonSmallTokens.kt`, `ElevationTokens.kt`
- Compose, `Button.kt` (its first 79,676 of 90,045 characters) and `ColorScheme.kt`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>
- Fluent UI React v9, the button's styles:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-button/library/src/components/Button/useButtonStyles.styles.ts>
- SwiftUI, from each page's data: <https://developer.apple.com/tutorials/data/documentation/swiftui/buttonstyle.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/buttonstyleconfiguration.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/buttonrole.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/color.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/color/resolve(in:).json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/view/tint(_:).json>
- Apple, Human Interface Guidelines, buttons:
  <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/buttons.json>
- Flutter: <https://api.flutter.dev/flutter/material/ButtonStyle-class.html>,
  <https://api.flutter.dev/flutter/widgets/WidgetStateProperty-class.html>,
  <https://api.flutter.dev/flutter/material/OutlinedButton/defaultStyleOf.html>,
  <https://api.flutter.dev/flutter/material/TextButton/defaultStyleOf.html>,
  <https://api.flutter.dev/flutter/material/ElevatedButton/defaultStyleOf.html>
- .NET MAUI: <https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/resource-dictionaries>,
  <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/visual-states?view=net-maui-10.0>
- Blazor: <https://learn.microsoft.com/en-us/aspnet/core/blazor/components/css-isolation?view=aspnetcore-10.0>
- The design tokens format, the editor's draft: <https://www.designtokens.org/tr/drafts/format/>

What those pages did not say, so this design does not claim it: the colour of a state layer in Compose (its
`Surface` and its indication are in files not read); the last 10,369 characters of `Button.kt`; the values of
`BaselineButtonTokens.LeadingSpace` and `MeasurementTokens.Space200` (the 24dp of padding `MaterialTheme` holds
today is not re-read here); the list of SwiftUI's standard button styles, which the `ButtonStyle` page does not
carry; any number for an Apple button. Flutter's page for the filled button listed values that read as the tonal
one's, so nothing here rests on it. Android's colour state list page was read and states no alpha attribute, so
it is not cited. `m3.material.io` was not tried again.
