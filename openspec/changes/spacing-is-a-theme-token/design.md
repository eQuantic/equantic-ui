## Context

Feature #2448 (epic #1040) asks for the spacing scale to come from the theme, as colours (`ColorToken`), type
(`TypeRole`), shape (`Shape(ShapeScale)`) and elevation already do. Today:

- `Space` (`src/eQuantic.UI.Primitives/Theme/Tokens.cs`) is a static class of ten `public const float` steps on a
  4dp grid plus `Gutter`. It is used 1,122 times across `src`, `samples` and `tests` (measured with a grep of
  `Space\.(S[0-9]+|Gutter)`), 44 component files and 15 template files among them.
- A constant is baked into the CALLER's IL. Measured (`dotnet run`, a probe in the session's scratchpad):
  `float ReadOld() => OldSpace.S4` compiles to `22-00-00-80-41-2A`, `ldc.r4 16.0` inline; a `static readonly`
  field compiles to `7E-…`, `ldsfld`. eqc does the same: the transpiled `Card.ts` reads `EdgeInsets.all(16)`.
- Every member that takes a spacing takes `float` (`Column(float gap = 0, …)`), `float?` in the 69 spacing members
  of the component slots, and `EdgeInsets` of four `float`s.
- `ThemeStylesheet` writes the ten `--eq-space-*` of `:root` from the constants, whatever the theme says, and no
  lowering reads them.
- A subtree already draws in a theme of its own: `Primitives.Theme` is an inherited component, a component's
  `context.Theme` answers the nearest one (#1395), the web lowering writes a FACE SCOPE on a `Theme`'s child where its
  faces differ (`WebLoweringVisitor.LowerTheme`, TS twin `scopeWhereFacesDiffer`, #2300), and Photon's
  `MeasureVisitor` and `EmitVisitor` carry the `Theme`'s faces down the subtree. That is the mechanism this design
  rides.

## Prior art

### Flutter (read first, weighs most)

**Flutter does not theme spacing in its core.** There is no spacing scale on `ThemeData`, no spacing role, and no
spacing token in the framework. What it has, read in its source:

- **`EdgeInsetsGeometry` is resolved in the third tree, against an ambient the second tree hands it**
  (`packages/flutter/lib/src/painting/edge_insets.dart`, `widgets/basic.dart`, `rendering/shifted_box.dart`). A
  widget holds an UNRESOLVED geometry (`EdgeInsetsDirectional`, start and end); `Padding.createRenderObject` reads
  `Directionality.maybeOf(context)` from the element tree and hands it to `RenderPadding`, which resolves at layout
  (`_resolvedPaddingCache ??= padding.resolve(textDirection)`, `EdgeInsets resolve(TextDirection?)`). This is
  exactly the shape this design needs, with the theme's scale in place of the text direction: the `VisualNode`
  (Flutter's widget, our first tree) holds `Space.S4`, the inherited `Theme` (the element tree, `BuildContext`)
  supplies the scale, and the layout (Photon's `LayoutNode`; the browser's cascade on the web) resolves it.
- **`VisualDensity`** (`material/theme_data.dart`) is a pair of numbers in [-4, 4]; `baseSizeAdjustment` multiplies
  them by a 4dp interval, and components read it to shift their OWN minimum sizes and paddings
  (`button_style_button.dart`: `densityAdjustment`, `padding.add(EdgeInsets.fromLTRB(dx, dy, dx, dy))`,
  `kMinInteractiveDimension + densityAdjustment.dx`). Density adjusts controls, not layout gaps, and it adds to a
  constant; it never states a grid. Our `Density` and the control ladder (`ControlsTheme`, `DensityLadder`) are
  already this, and stay it (decision 2.4).
- **`ThemeExtension<T>`** (`theme_data.dart`: `abstract class ThemeExtension<T extends ThemeExtension<T>>`,
  `T? extension<T>() => extensions[T] as T?`) is what a Flutter app does for a spacing scale: an extension holding
  doubles, read at EVERY call site as `Theme.of(context).extension<Spacing>()!.md`. It works, and it costs every
  call site a context and a null-forgiving read; a constant written instead silently ignores the theme.
- **Material reads constants.** The component defaults are generated token classes with literal numbers
  (`list_tile.dart`: `_LisTileDefaultsM3 … contentPadding: const EdgeInsetsDirectional.only(start: 16.0, end:
  24.0)`). A design system on another grid in Flutter overrides every component theme, one padding at a time.

Which tree: the question "where is `Space.S4` resolved" is about the THIRD tree (layout), fed by the SECOND (the
inherited `Theme`). The first tree (`VisualNode`) only carries the unresolved value and must not learn its parent.

### .NET MAUI

- **`Thickness`** (`src/Core/src/Primitives/Thickness.cs`) is a struct of four `double`s with
  `implicit operator Thickness(double uniformSize)` and a `TypeConverter` for XAML strings. Spacing on `StackLayout`
  and `Grid` is a `double`.
- **Themed spacing is a resource**: `{DynamicResource Key}` (`Controls/src/Xaml/MarkupExtensions/
  DynamicResourceExtension.cs`) records a string key, and `Element` walks its parents' `ResourceDictionary`s and
  re-sets the property when a resource changes (`Element.OnParentResourcesChanged`, `OnResourcesChangedKeys`,
  `TryGetResource`). The resolution is the element tree's, per subtree, like ours; the cost is a stringly-typed key, a
  value typed `object` (an `x:Double` resource), XAML, and a typo that silently falls back to the default.
- What this design takes: the implicit conversion from a number (`Thickness` from a `double`, our `Space` from a
  `float`), and resolution per subtree. What it does better: the key is a typed step, the scale is typed C#, and a
  misspelt step does not compile.

### Blazor (aspnetcore)

Blazor has no layout vocabulary: spacing is the CSS an app writes, and the framework neither knows nor themes it.
Its subtree-value mechanism is `CascadingValue<TValue>` (`src/Components/Components/src/CascadingValue.cs`, with
`IsFixed`), the same idea as our inherited `Theme`. Component libraries built on Blazor map numbers to CSS classes of
their own; that is outside aspnetcore and was not read for this design. What this design does differently: the app
writes no CSS, and the CSS custom property is the WEB's means of resolving a step per subtree, written by the SDK.

### What this design does better

Flutter's resolution pattern (an unresolved geometry resolved at layout against an inherited ambient), applied to a
TYPED theme scale Flutter does not have, with MAUI's implicit number conversion so the 1,122 call sites that write
`Space.S4` or a number keep compiling, and with a compile error, not a silent constant, wherever code meant a number.

## Goals / Non-Goals

**Goals**: a theme states its grid once; `Space.Sn` resolves through the theme of the subtree on the web (both
producers), on Photon and in email; a literal is untouched; every spacing member takes the token; today's values are
the defaults, so the SDK's own screens do not move by a pixel.

**Non-Goals**: the motion scale and an app's own slots (#1040's other parts, which grow later through default
interface members); a density-aware spacing scale (decision 2.4); theming `Radius` (already `Shape(ShapeScale)`),
`IconSize` or the control heights; a `ThemeExtension<T>` for apps (#1040).

## Decisions

### 1. The type: `Space`, a step or a literal

`Space` becomes `public readonly record struct Space(SpaceStep Step, float Value)`:

- `Step == SpaceStep.None`: a LITERAL, `Value` dp. `default(Space)` is the literal 0.
- otherwise a STEP of the theme's scale, `Value` its factor (1 for `Space.S4`).
- `public static implicit operator Space(float dp)`, marked `[ConversionPassesThrough]`: the twin's nodes normalize a
  number through `Space.from`, so `Gap(12)` crosses as the number 12, the precedent `SizeValue` set.
- `operator *(Space, float)`, `operator *(float, Space)` and unary `-` keep the step (`calc(var(--eq-space-s2) * 2)`
  on the web). No `+`: two steps do not sum without a theme, and the compiler refuses it.
- No conversion to `float`. A component that needs the number writes `context.Theme.Spacing.Resolve(Space.S2)`.
- `S1`, `S2`, `S3`, `S4`, `S5`, `S6`, `S8`, `S10`, `S12`, `S16` and `Gutter` (`= S4`) become `public static readonly
  Space` steps in the last slice (decision 5).

`SpaceStep` is a new append-only enum, `None = 0, S1 = 1, S2 = 2, S3 = 3, S4 = 4, S5 = 5, S6 = 6, S8 = 8, S10 = 10,
S12 = 12, S16 = 16`: each value is the step's multiple of the 4dp grid, which is also what the variable is named
after (`--eq-space-s4`, as today) and what `SpaceScale.OnGrid` multiplies.

Measured (`dotnet run` on a probe of exactly this shape, .NET 10):

| C# | answer |
|---|---|
| `Column(12)` where `Column(Space gap = default)` | `Space { Step = None, Value = 12 }` (int → float → Space) |
| `Column(12.5f)` | `{ None, 12.5 }` |
| `Column()` | `{ None, 0 }` |
| `(Space?)null ?? 12` | a `Space`, `{ None, 12 }`: a slot's `slot?.Gap ?? 6` keeps compiling |
| `2 * Space.S2`, `-Space.S2` | `{ S2, 2 }`, `{ S2, -1 }` |
| `Space.S4 == 16` | `false`: a step is not the literal it resolves to by default |
| `default(Space) == 0` | `true` |
| `Space.S4` resolved on a grid of 6, `12` resolved on a grid of 6 | 24, 12 |
| `Space gap = 0` as a default parameter | CS1750: "no standard conversions to type 'Space'". Defaults become `default` (0) or `Space? gap = null` |
| `Space? gap = null` as a default parameter | compiles |
| `const float k = Space.S1 * 3` (with `Space * float` defined) | CS0029: the product is a `Space` |
| `float p = Space.S1` | CS0029 |
| `w - 2 * Space.S1` (`w` a `float`) | CS0019: "Operator '-' cannot be applied to operands of type 'float' and 'Space'" |
| `Space.S1 + Space.S1` | CS0019 |
| `typeof(Space)` with `static readonly` steps and no static constructor | `beforefieldinit`; `S4` is `IsInitOnly`, not `IsLiteral`; `Gutter = S4` compares equal to `S4` |

Alternatives rejected:

- **Keep `float` members and make the steps `static readonly float`.** A static field is read once per process, not
  per subtree: no `Theme` could give a section another grid, and the web's variables would stay dead.
- **Resolve at build through an ambient** (`Space.S4 => ThemeScope.Current.Spacing.S4`, a `float`). It is the
  likeliest wrong design and the likeliest wrong FIX (§6): a hidden global, wrong in a static initializer, wrong in a
  handler that runs outside a build, and it writes numbers where the web should write variables.
- **A role enum only, like `ShapeScale`.** Every spacing member must also take a literal (`Row(gap: 12)` is the
  common case), so a member would need two types or an overload; the twin takes no overloads.
- **A separate value type named `Spacing` beside the static `Space`.** Two names for one idea, and every one of the
  1,122 call sites would read `Space.S4` as a `Spacing`. Keeping the name `Space` moves no call site.
- **Naming.** Flutter has no word for it. "Would this word exist if the web did not?" Yes: `Space`, `SpaceStep` and
  `SpaceScale` are neutral, and the CSS variable stays inside the web realizer.

### 2. Resolution: the layout resolves, against the inherited `Theme`

2.1 **Inside a component's build (C# and its TS twin).** `context.Theme` already answers the nearest `Theme`; a
component that computes a number resolves there: `context.Theme.Spacing.Resolve(space)`. Most components never do:
they pass the `Space` on to a node.

2.2 **The web, both producers.** A step is written `var(--eq-space-s4)` (a factor `calc(var(--eq-space-s4) * 2)`, a
negation `calc(var(--eq-space-s2) * -1)`), a literal its px (`TokenCss.Px`), in one writer, `TokenCss.Space(Space)`,
and its TS twin in `lowering/styles.ts`. Every writer of a gap, a padding, an inset or an offset goes through it; the
atomic class's hash is of the declaration, so it is the same on both sides. `ThemeStylesheet` writes `:root`'s ten
variables from `theme.Spacing`. `LowerTheme` writes a SPACE SCOPE, the ten variables as custom properties on the
`Theme`'s child element, where `theme.Value.Spacing` differs (record equality) from the scale in effect, and nothing
where it is the same; `ScopeRoot` does the same for a bridge drawn in a theme of its own. It needs no class and no
stylesheet rule: custom properties inherit by themselves. The visitor tracks `_spacing` beside `_faces`, so a
nested `Theme` back to the outer scale writes its scope again. Where the lowering sums two sides
(`insets.Horizontal`), it writes `calc()` when a side is a step and the px when both are literals.

Why variables and not px resolved by the lowering: the variables are what #2448 asks for ("the web's `--eq-space-*`
come from the theme"), one atomic class serves every grid, and a scope of ten declarations is cheaper than rewriting
a subtree's classes.

2.3 **Photon.** `MeasureVisitor` holds `_spacing` beside `_faces`: the app theme's scale at the root
(`LayoutContext.Theme.Spacing`), a `Theme`'s scale under it, put back after it. Every read of a gap, a padding, an
inset or an offset resolves through it (`Resolve(Space)`, `Resolve(EdgeInsets) → ResolvedInsets`); the intrinsic
walks (`MeasureVisitor.Intrinsics`) take the scale they are measured under. The measure records resolved geometry on
the `LayoutNode`, so `EmitVisitor`, `PatternPlacement` and `PhotonHost` never see an unresolved `Space`.

2.3a **Where a distance is resolved is a parameter (#1039).** `SpaceScale.Of(SpaceStep, LayoutMetrics at = default)` and
`Resolve(Space, LayoutMetrics at = default)` take what the target knows where it resolves, `LayoutMetrics`, a
non-positional `readonly record struct` of init-only members (today `float? WindowWidth`, null where the target knows
none). Both ignore it for the two cases that exist, a literal and a step. It is there now because the fluid spacing
of #1039 (a distance, or a scale, that follows the window) cannot resolve without the window, and after the tag adding
the parameter is a `*REMOVED*` line a stable minor refuses. `MeasureVisitor` passes the pass's window
(`LayoutContext.WindowWidth`); the email and `context.Theme.Spacing.Resolve(space)` pass nothing. `Space` keeps its
two-parameter shape: a later case arrives as init-only members outside the primary constructor, never a positional
parameter, `Space.IsLiteral` is what the resolver and the writers ask, and `*` and unary `-` are `with` expressions so a
member gained later survives them. The twin's `resolve(space, at?)`, `of(step, at?)`, `times` and `negate` follow.

2.3b **What the client reads of the type.** A literal `Space` crosses as the bare number it is
(`[ConversionPassesThrough]`), so every member of the twin that takes a distance takes it through `Space.from`, and
`$eq.equals` compares a number with a twin that answers `$fromNumber` as the literal it is (`default(Space) == 0`). An
operator of a vocabulary type is called as the static its twin carries (`Space.opMultiply`, `Space.opNegate`), as a
conversion is (`UserDefinedOperators.OperatorCrosses`), where a type that does not mean one for the client says
`[ServerOnly]` (`Point`'s): JavaScript's own `*` on an object is NaN with no error. A `SpaceScale` is built from the
config bag an initializer and a `with` lower to, and the theme the browser holds always carries its scale
(`theme.spacing`), the wire omitting only the default one. `SpaceVocabularyConformanceTests` executes each on both sides.

2.3c **Where eqc writes the conversion of a literal.** `[ConversionPassesThrough]` hands the number itself to the
CONSTRUCTION of a hand-written twin and to nothing else (#2425, after this design was first written): `new Row(gap: 12)`
crosses as `new Row(12)`, while `EdgeInsets.All(12)`, `Spacer.Fixed(12)` and a factory's `Row(gap: 12)` hand their method
a `Space` and cross as `EdgeInsets.all(Space.fromFloat(12))`. Measured on the shared components' twins before slice 2: 241
constructions, which do not move, and about 90 calls of a static or a factory, which gain the call. The rule stays as it
is: the parameter of those methods is a `Space`, and a number in it would be a signature that lies about its argument.
Teaching eqc that some statics normalize would save those bytes only until slice 5, where most of the sites become a step
(`EdgeInsets.all(Space.s4)`); 22 of the 220 calls of an `EdgeInsets` static in the samples and the components hold a
literal of their own.

2.4 **Density.** The scale is NOT density-aware. Density stays what Flutter's `VisualDensity` is: a property of the
controls, which pick a different STEP per density (`Sizing.PaddingX(Small, Compact)` is `S2`, `Comfortable` is `S3`);
the theme's scale gives the step its dp. A 6-grid compact control is then 12dp, a comfortable one 18dp. A theme that
wants another ladder states it in `ControlsTheme` as today.

2.5 **Email.** `EmailWalk` resolves against the theme it renders with, to px: mail clients drop custom properties.

### 3. The theme side

- `SpaceScale`, a sealed record: `S1 … S16` (`float`, dp, init-only), `Default` (4, 8, 12, 16, 20, 24, 32, 40, 48,
  64), `OnGrid(float unit)` (each step its `SpaceStep` value × unit), `Of(SpaceStep)`, `Resolve(Space)` (a literal its
  value, a step `Of(step) × factor`). A record, so the web and Photon compare two scales with `==` to decide a scope,
  and it crosses to the browser in the theme's JSON as the slot records do.
- `IAppTheme.Spacing => SpaceScale.Default`, a default interface member: every theme an app wrote compiles and draws
  as before. Not a method named `Space` (it would hide the type `Space` inside every implementer).
- `PhotonTheme` and `MaterialTheme` state `SpaceScale.Default` explicitly (Material 3's grid is also 4dp).
  `OverriddenTheme` forwards it (its test walks every member). `AppThemeExtensions.With` gains `SpaceScale? spacing
  = null`, so a section reads `new Theme(context.Theme.With(spacing: SpaceScale.OnGrid(6)), child)`.
- `ResolvedInsets(float Start, float Top, float End, float Bottom)` with `Horizontal` and `Vertical`: what an
  `EdgeInsets` resolves to (Flutter's `EdgeInsetsGeometry.resolve → EdgeInsets`, the same split).
- The theme's wire shape (`ThemeBridge.cs`, `theme-bridge.ts`) gains `spacing`, and the generated `photonTheme`
  carries it.

### 4. Every member that changes

Now → after. The `*REMOVED*` lines of each `PublicAPI.Unshipped.txt` are this list, and `developer-surface.baseline.txt`
does not move.

**`eQuantic.UI.Primitives`, the token (slices 1 and 5)**

| now | after |
|---|---|
| `static class Space` with `const float S1 … S16`, `Gutter` | `readonly record struct Space(SpaceStep Step, float Value)`; slice 1 keeps the consts, slice 5 makes them `static readonly Space` |
| — | `enum SpaceStep`, `sealed record SpaceScale`, `readonly record struct ResolvedInsets` |
| — | `IAppTheme.Spacing`, `PhotonTheme.Spacing`, `MaterialTheme.Spacing` |
| `AppThemeExtensions.With(…, SortableTheme? sortable = null)` | `With(…, SortableTheme? sortable = null, SpaceScale? spacing = null)` |
| `Sizing.PaddingX(SizeVariant, Density) → float`, `Sizing.Gap(SizeVariant) → float` | `→ Space` |

**Layout nodes and factories (slice 2)**

| now | after |
|---|---|
| `EdgeInsets(float Start, float Top, float End, float Bottom)`, its `Deconstruct` and four properties | `Space` in each |
| `EdgeInsets.All(float)`, `Symmetric(float, float)` | `All(Space)`, `Symmetric(Space, Space)` |
| `EdgeInsets.Horizontal`, `EdgeInsets.Vertical` (`float`) | REMOVED; `EdgeInsets.Resolve(SpaceScale) → ResolvedInsets` |
| `BoxConstraints.Deflate(EdgeInsets)` | `Deflate(ResolvedInsets)` |
| `FlexNode.Gap` `float`, `FlexNode.RunGap` `float?` | `Space`, `Space?` |
| `Row(float gap = 0, …, float? runGap = null, EdgeInsets? padding = null)`, same for `Column` | `Row(Space gap = default, …, Space? runGap = null, …)` |
| `UI.Row(…)`, `UI.Column(…)` (same parameters) | the same change |
| `Grid.Gap` `float`, `Grid.RowGap` `float?`, `Grid(…, float gap = 0, float? rowGap = null)`, `UI.Grid(…)` | `Space`, `Space?` |
| `Spacer.FixedLength` `float`, `Spacer.Fixed(float)`, `UI.Gap(float dp)` | `Space`, `Fixed(Space)`, `Gap(Space space)` |
| `Positioned.Top/End/Bottom/Start` `float?`, the four constructor and `UI.Positioned` parameters | `Space?`; the four fractions and `shiftX`/`shiftY` stay `float` |
| `Pinned.Offset` `float`, `Pinned(…, float offset = 0)`, `UI.Pinned(…)` | `Space`, `Space offset = default` |
| `Anchored.Gap` `float`, `Anchored(…, float gap = 4)`, `UI.Anchored(…, float gap = 4)` | `Space`, `Space? gap = null` meaning `Space.S1` (CS1750 forbids `= 4`) |
| `Sortable.Indent` `float`, `UI.Sortable(…, float indent = 0)` | `Space`, `Space indent = default`; `SortPlacement.HasDepths(float)` and `Wanted(int, float, float)` keep the resolved `float` |
| `SafeArea.Extra`, `BoxStyle.Padding`, `FlexNode.Padding`, `Grid.Padding` (`EdgeInsets`) | type unchanged; their sides are `Space` |
| `Divider.LeadingInset` `float?` (Components) | `Space?` |

**Component slots (slice 3)** — 69 `float?` members become `Space?`; their `Merge` is unchanged in shape:

| record | members |
|---|---|
| `BadgeTheme` | ActionSpacing, ActionsGap, BodyGap, CountPaddingX, EmptyPaddingX, EmptyPaddingY, WellGap |
| `ButtonTheme` | LinkPaddingX |
| `CalendarTheme` | Gap, HeaderGap, PanelPadding |
| `ChipTheme` | Gap, PaddingX |
| `InputTheme` | CaptionGap, Gap, LabelGap, PaddingX, PickerGap, PickerPaddingX |
| `ListTheme` | DividerInset, HeaderGap, ItemGap, ItemPaddingX, ItemPaddingY, SectionPaddingBottom, SectionPaddingX, SwipeActionGap, TextGap, TreeGap, TreeIndent, TreePaddingX |
| `MarkdownTheme` | BlockGap, HeadingSpace, ListGap, ListIndent, MarkerGap, QuoteIndent, QuotePaddingY, SubheadingSpace, TableCellPaddingX, TableCellPaddingY, TableHeaderPaddingY |
| `MenuTheme` | ItemGap |
| `ModalTheme` | BottomSheetGap, DialogActionGap, DialogGap, DialogGutter, DialogTextGap |
| `NavigationTheme` | AppBarPaddingX, CrumbGap, DotGap, IndicatorInset, PageGap, PaginationGap, PillLabelGap, RailGap, RailPaddingY, TitleGap, TitleInset |
| `NoticeTheme` | BannerGap, BannerIconGap, ToastGap |
| `SegmentedTheme` | Inset |
| `SelectionControlsTheme` | LabelGap, SwitchInset |
| `TableTheme` | CellPaddingX, CellPaddingY, ColumnGap, HeaderIconGap |

The 11 `EdgeInsets?` slot members (`MenuTheme` ItemPadding, MenuPadding, PopoverPadding, TooltipPadding; `ModalTheme`
BottomSheetPadding, DialogPadding, DrawerPadding; `NoticeTheme` BannerPadding, ConsentPadding, ToastMargin,
ToastPadding) keep their type. `ControlsTheme.PaddingX` (`DensityLadder?`) becomes `SpaceDensityLadder?` and
`ControlsTheme.Gap` (`SizeLadder?`) becomes `SpaceLadder?`, two new rung records shaped as `DensityLadder` and
`SizeLadder` with `Space?` rungs; `Height`, `LabelSize`, `Icon` and `Radius` keep the `float` ladders. A geometric
inset whose default is off the scale (`SwitchInset` 3, `SegmentedTheme.Inset`) takes the type and keeps its literal
default, so it does not move with the grid.

Outside Primitives and Components: `Spreadsheets` (`FormulaBar.Padding`, `NameBox.Padding`, `StatusBar.Padding`,
`Spreadsheet.CellPadding`) and `Sheet` (`SheetGrid.CellPadding`) keep `EdgeInsets`; `Charts`' `BarChartLayout.Gap`
stays a `const float` (chart geometry, not a step); the native hosts' `SafeAreaInsets`, `ViewInsets` and
`WindowControlsInsets` (experimental) keep `EdgeInsets` holding literals; the web's `TokenCss.Padding`,
`PaddingInline` and `PaddingBlock` keep their signatures and write variables for steps.

Sizes stay `float`: heights, widths, `GridTrack`, `SizeValue` (`WindowMinus`'s inset is a size), radii, icon sizes.

### 5. The slices

The order is chosen so that every slice builds and passes alone and only the LAST changes a pixel: until slice 5,
`Space.S4` is still a `const float`, so a member that already takes a `Space` receives it as the literal 16.

| # | pull request | points | files | lanes it meets |
|---|---|---|---|---|
| 1 | The vocabulary, the theme's scale and its resolution on every target | 8 | Primitives `Theme/Tokens.cs`, new `Theme/Space.cs`, `SpaceStep.cs`, `SpaceScale.cs`, `Layout/ResolvedInsets.cs`, `Theme/IAppTheme.cs`, `PhotonTheme.cs`, `OverriddenTheme.cs`, `AppThemeExtensions.cs`; Material `MaterialTheme.cs`; Web `TokenCss.cs`, `ThemeStylesheet.cs`, `ThemeBridge.cs`, `WebLoweringVisitor.cs`; Runtime `shared/value-types.ts`, `theme-bridge.ts`, `lowering/tree.ts`, `lowering/styles.ts`, the generated `photonTheme`; Native.Framework `Layout/MeasureVisitor*.cs`, `LayoutEngine.cs`; Email `EmailWalk*.cs`; their tests; wiki theming page | `AppThemeExtensions.With` and `OverriddenTheme` are where #1547–#1551 add a slot each: a one-line conflict per new slot |
| 2 | The layout vocabulary takes a `Space` | 8 | Primitives `Layout/LayoutTypes.cs`, `Layout/BoxConstraints.cs`, `Nodes/FlexNode.cs`, `Row.cs`, `Column.cs`, `Grid.cs`, `Spacer.cs`, `Positioned.cs`, `Pinned.cs`, `Anchored.cs`, `Sortable.cs`, `SafeArea.cs`, `BoxStyle.cs`; Components `UI.cs`, `Divider.cs`; Web `WebLoweringVisitor*.cs`, `StyleAtomizer.cs`; Runtime `shared/lowering/*.ts`, `value-types.ts`; Native.Framework `MeasureVisitor.Flex.cs`, `.Containers.cs`, `.Intrinsics.cs`; Native.Components `PatternPlacement.cs`, `EmitVisitor.Chrome.cs`, `EmitVisitor.Containers.cs`, `PhotonHost.cs`, `PhotonRealizer.cs`; Email `EmailWalk.Containers.cs` | **#2122 and #2349** rewrite `UI.cs` factories and constructors (same lines: `Row`, `Column`, `Grid`, `Positioned`, `Pinned`, `Anchored`, `Sortable`, `Gap`); **#1558** reworks `Pinned` and the sliver offsets |
| 3 | The component slots and the control ladder take a `Space` | 8 | Primitives every `Theme/*Theme.cs` of §4, `ControlsTheme.cs`, new `SpaceLadder.cs`, `SpaceDensityLadder.cs`, `Tokens.cs` (`Sizing`); Components `ControlMetrics.cs` and the components reading those members; Runtime `shared/theme-slots.ts`, the generated design system; Material `MaterialTheme.cs`; a new guard test | **#1547–#1551 and #2086** add members to the same slot records and edit the same components; **#2122/#2349** edit the same constructors |
| 4 | eqc treats a read of a `static readonly` field as effect-free in argument order | 3 | Compiler `CodeGen/Strategies/BoundArguments.cs` (`Fixed`), its tests, the transpiled pins it shrinks | none |
| 5 | The flip: a step resolves through the theme | 8 | Primitives `Theme/Space.cs`, `Tokens.cs`; Web.Build `DesignSystemTsGenerator.cs`; the 44 component files and 15 template files that use a step, where one does arithmetic; Runtime the regenerated twins and runtime-provided components; Conformance tests; Web and Native tests of §6; wiki Upgrading and theming pages (five languages); ledger | every lane that edits a component with arithmetic on a step (`Code*`, `BarChart`) |

**Order for the lanes**: 1, then 2, then 3, then 5; 4 at any time before 5. Slice 3 depends on 2 (a slot's
`Space?` flows into a node's `Space` member, which `float` would refuse). Slice 1 can start now: it meets the lanes
only in `AppThemeExtensions.With`/`OverriddenTheme`. Slice 2 is best landed BEFORE #2349 moves more tails into the
factories' constructors, or rebased after it: the change is a type per parameter, mechanical either way. Slice 3 is
best AFTER the #1545 slices in flight merge; a member they add before it is a `float?` that slice 3's guard finds and
converts, and one added after it must be `Space?` or the guard fails.

Total: **35 points** (8 + 8 + 8 + 3 + 8).

Slice 4 exists because of a measured rule of eqc, not of this feature: `BoundArguments.PassedAsWritten` holds an
argument in a temporary when named arguments are written out of the signature's order, unless the argument is a
compile-time constant or a lambda (`Fixed`). Today `top: Space.S2` is a constant; after the flip it is a field read,
so every out-of-order named call that passes a step would grow a temporary in the transpiled output (bundle size and
every pin). A read of a `static readonly` field of a type with no explicit static constructor (`beforefieldinit`,
measured in "Measured, pending") runs nothing observable, so its place does not matter. The fix is general (it also
applies to `SizeValue.Fill`, `EdgeInsets.Zero`) and shrinks the pins it touches.

### 6. Tests

- **A theme with another grid changes a screen without the screen changing.** One screen (a `Column(gap: Space.S4,
  padding: EdgeInsets.All(Space.S2))` of three 10dp boxes, a `Row(gap: 12)` beside it, and a `Chip`) drawn under
  `PhotonTheme` and under a theme answering `SpaceScale.OnGrid(6)`:
  - web: the server's markup holds `var(--eq-space-s4)` and `var(--eq-space-s2)`, and in a browser
    (`tests/e2e`) the computed `row-gap` is 16px then 24px, the padding 8px then 12px, the row's gap 12px under both,
    the chip's inline padding 12px then 18px;
  - Photon: `PhotonTester`'s laid-out rects give the same numbers;
  - a NESTED variant: the same column drawn twice, the second inside `Theme(theme.With(spacing: OnGrid(6)))`, the
    first keeping 16 while the second takes 24, on both targets.
- **A literal number is untouched**: the `Row(gap: 12)` above, a slot's `CellPaddingX = 14`, and `Space` unit tests
  (`(Space)12` resolves to 12 on every scale).
- **The conformance net holds the twin's resolution**: cases executed in .NET and in the browser runtime for `2 *
  Space.S2`, `-Space.S2`, `Space.from(12)`, `SpaceScale.OnGrid(6).Resolve(Space.S4)`, `Resolve` of a literal, and the
  lowering of a nested `Theme` (byte-identical markup, hydration without mismatch).
- **The guard**: `SpacingMembersAreSpacesTests` walks every slot record and component by reflection and refuses a
  spacing-named member typed `float`/`float?`; its exception baseline may only shrink.
- **The likeliest wrong fix**, and what catches it:
  1. Resolving `Space.S4` at build through the ROOT theme (an ambient, or `context.Theme` of the page handed down),
     writing px on the web. It passes the plain "another grid" test. The NESTED test catches it (the sibling outside
     the `Theme` would take the section's grid, or the section the page's), and the web test asserting
     `var(--eq-space-s4)` in the class and the scope on the `Theme`'s child catches the px.
  2. In slice 5, "fixing" a CS0029/CS0019 site by writing back the old number (`Space.S1 * 3` → `12`). The code
     editor's chrome then stays on the 4-grid while its paddings move. Caught by a catalogue test drawing the
     code-editor family and the bar chart under `OnGrid(8)` (exactly twice the default) and asserting every
     resolved gap and padding that was a step doubled; the slice's review reads every fixed site.

### 7. The migration note (wiki Upgrading, five languages)

> **Spacing is a theme token.** `Space.S1` … `Space.S16` and `Space.Gutter` are now steps your theme resolves, not
> `float` constants: a theme states its grid once with `public SpaceScale Spacing => SpaceScale.OnGrid(6);`, and
> every gap, padding, inset and offset written with a step follows it, on the web and on Photon. A theme that states
> nothing keeps today's 4dp grid. Members that took a `float` spacing take a `Space` (`Row(gap:)`, `Column(gap:)`,
> `Grid(gap:, rowGap:)`, `EdgeInsets`, `Gap(…)`, `Positioned`'s offsets, `Pinned(offset:)`, `Anchored(gap:)`,
> `Sortable(indent:)`, and every gap and padding of the component slots); a number converts to it and keeps meaning
> that number, so `Row(gap: 12)` is unchanged. Where you computed with a step, resolve it against the theme you draw
> in: `context.Theme.Spacing.Resolve(Space.S4)`. `EdgeInsets.Horizontal`/`Vertical` are gone: use
> `insets.Resolve(context.Theme.Spacing).Horizontal`. A `const` built from a step becomes a computed value.

## Risks / Trade-offs

- **Lane conflicts** (§5): slices 2 and 3 touch the files #2122, #2349 and #1547–#1551 edit. Mitigation: the order
  above, and every change is a type per member, mechanical to rebase.
- **The served runtime's budget**: after the flip, runtime-provided components read `Space.S4` instead of `16`.
  `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime.json` may fail; the growth is measured in slice 5 and the
  budget raised only with the measured number in the PR.
- **Markup shape**: `TokenCss.Padding` compares `Start != End`; a step and a literal of the same dp now compare
  unequal, so a padding mixing them writes `padding-inline` where it wrote `padding`. Both producers do the same;
  pixels do not move. Slice 5's pins move only there and where a step became a variable.
- **Photon's intrinsics** walk subtrees outside the measure visitor's state today; a nested `Theme` inside a subtree
  measured intrinsically must carry its scale there too (task 1.7 tests it).
- **Email**: a theme on another grid changes emails too. Intended; noted in the migration.
- **Equality traps**: code that compared a spacing to a number (`gap == 0`) still works for literals and `default`;
  `Space.S4 == 16` is false. The guard of slice 5 is the compiler on every `float` site; an equality site compiles,
  so slice 5's review greps `== Space.` and `Space.S\d+ ==`.

## Migration Plan

Slices in §5's order, each its own sub-issue of #2448 with its points. Nothing ships between them that a release would
expose half-done: slices 1 to 4 change no pixel and the member types move to their final shape, and the `*REMOVED*`
lines accumulate in the Unshipped files until the release's `./scripts/public-api.sh ship`. Rollback of slice 5 alone
restores the constants without touching the members.

## How the answers were measured

Three file-based programs run with `dotnet run`/`dotnet build` on .NET 10 through the host's build lock: the first
for the IL and the conversions, the second for the method bodies that must fail, the third for `beforefieldinit`.
Roslyn reports method-body errors only when the declarations have none, so a probe that mixes a bad default
parameter (CS1750) with bad bodies shows only the declaration's errors; the bodies were measured in a probe of their
own. Not measured, and marked so: that a `beforefieldinit` type's static field read is unobservable in its position
among arguments (ECMA-335 lets the runtime initialize such a type at any time before the first field access); slice 4
proves it with a conformance case of a named call written out of order whose arguments include a step and a call
with a side effect.

## Open Questions

- Does `SpaceScale` need steps beyond the ten (a 2dp `S0_5`, a 96dp `S24`)? Append-only `SpaceStep` allows adding
  them later without a break; none is added now.
- Should a theme's scale be able to differ by `Density` (a compact app on a tighter grid)? Rejected for 1.0
  (decision 2.4); revisit if a design system asks.
- `ResolvedInsets` is a new public name; an engineer who finds an existing four-float type in Primitives that fits
  may use it instead, keeping `EdgeInsets.Resolve`'s shape.
