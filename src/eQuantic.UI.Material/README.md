# eQuantic.UI.Material

Material Design 3 as a **write-once theme** for eQuantic.UI — a single `IAppTheme` that themes the
shared component library on **both** targets (web → DOM+CSS, native → Photon pixels). No component
knows Material exists; swapping the theme is the whole change.

This package references `eQuantic.UI.Primitives` only — a theme is target-neutral token data, exactly
like a component.

## The mechanism

Theming eQuantic.UI = providing an `IAppTheme`. Material is one such theme; your brand is another —
the same act:

```csharp
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;

// The M3 baseline theme (dynamic-color seed #6750A4 transcribed into the token contract).
IAppTheme theme = MaterialTheme.Instance;

// It carries the M3 color roles, type scale, shape scale and elevation:
theme.Colors(Variant.Primary).Base;   // #6750A4 / #D0BCFF
theme.Colors(Variant.Tertiary).Base;  // M3 tertiary, a first-class role
theme.Shape(ShapeScale.Large);        // 16dp (the M3 shape ladder)
theme.Type(TypeRole.Title);           // title-large 22/28
```

The web realizer generates the embedded CSS from this theme; the native host renders Photon pixels
from it. A custom brand theme is the same: implement `IAppTheme`, or derive the whole scheme from one
seed color with `MaterialTheme.FromSeed(color)` (M3 dynamic color, TonalSpot over HCT tonal
palettes).

## Mapping (M3 role → eQuantic token)

| M3 | eQuantic |
|---|---|
| primary / secondary / tertiary / error | `Variant.Primary` / `Secondary` / `Tertiary` / `Destructive` (Base/OnBase = role/on-role; Subtle/OnSubtle = container/on-container) |
| surface / surface-container-low / surface-variant | `Background` / `Surface` / `SurfaceSubtle` |
| outline-variant / outline | `Border` / `BorderStrong` |
| on-surface / on-surface-variant | `TextPrimary` / `TextSecondary` |
| M3 type scale | `Type(TypeRole)`, and `MaterialTypeScale` under Material's names |
| M3 shape scale | `Shape(ShapeScale)` |

`Success` / `Warning` / `Info` are eQuantic extensions toned within the M3 language.

## Material's roles, under Material's names

A role the vocabulary does not name is read from the record the theme carries, `MaterialColorRoles`,
whose members are Material's own role names:

```csharp
Box(new BoxStyle { Background = context.Theme.Value<MaterialColorRoles>().InverseSurface })
```

It holds the roles the theme derives (surface, on-surface, surface-variant, on-surface-variant,
outline, outline-variant, inverse-surface, inverse-on-surface, surface-container-low,
surface-container-highest, and each of primary, secondary, tertiary and error with its on-role,
container and on-container), at Google's baseline values for `MaterialTheme.Instance` and derived from
the seed for `MaterialTheme.FromSeed`. Under a theme that is not Material's, the read fails, naming the
record and the theme.

## It carries its sources

The package is a package of write-once C#, as the spreadsheet's formulas are: beside its assembly it
carries its C# under `tools/source`, with the marker that lists what its compiler compiled. Photon
takes the assembly. A web app's build compiles, for the browser, what its pages reach of the sources,
as it compiles a project the app references, so `context.Theme.Value<MaterialColorRoles>()` and a
section a page seeds itself (`new Theme(MaterialTheme.FromSeed(seed), child)`) draw in the browser what
they draw on the server. An app that names no type of the package ships nothing of it to the browser;
one that reads a role ships that record alone.

The type scale is a record of the same kind, `MaterialTypeScale`: Material's fifteen roles, from `TypeScaleTokens`, for
the ones the vocabulary does not name (`context.Theme.Value<MaterialTypeScale>().HeadlineSmall`).

Why sources and not JavaScript built when the package is packed: the JavaScript eqc writes is bound to
the compiler and the runtime of the day it was written, which no release promises, and the C# surface
is the contract the SDK keeps. The pack step is this repository's own for now (`Directory.Build.targets`,
a project that holds `EqSourceLibrary.marker` beside its project file); a package written outside it
gets the same step when #1046's slice ships it.

## Selecting it

The app picks its theme where it configures the UI, and nothing else names it:

```csharp
builder.Services.AddUI(options => options
    .ScanAssembly(typeof(Program).Assembly)
    .UseTheme(MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x6A, 0x60))));
```

A Photon app says the same on its builder, `UseTheme(...)`.

## Its buttons

`MaterialTheme` states Material's buttons as recipes of its Button slot, from the token files of Compose Material 3 at
version **41.1.19** (`FilledButtonTokens`, `FilledTonalButtonTokens`, `ElevatedButtonTokens`, `OutlinedButtonTokens`,
`TextButtonTokens`, `StateLayerTokens`, `ElevationTokens` and the five sizes' `ButtonXSmallTokens` to
`ButtonXLargeTokens`): filled for `Variant.Primary`, filled
tonal for `Variant.Secondary`, outlined for `Variant.Outline`, text for `Variant.Ghost` and `Variant.Link`, and the
other variants (destructive, tertiary, success, warning, info) take the filled recipe in their own colours, which is
this package's choice, since Material names no such button. The elevated button is no variant, so it is a style a button
is handed:

```csharp
Button("Save", style: MaterialButtons.Elevated)
```

Every colour is a role of the theme, so the buttons follow `MaterialTheme.FromSeed` and a theme laid over this one. A
hover, a focus and a press lay the label's colour over the container at 0.08, 0.1 and 0.1 (`StateLayerTokens`), which is
the colour Compose's ripple draws its state layers in (`LocalContentColor`).

The files are what is stated here. Compose's own code departs from them in three places, each under a
`TODO(b/588071802)` in its source: the tonal button's disabled container is drawn at 0.12 where the token says 0.1; its
disabled label reads `OnSurface` where the token says `OnSurfaceVariant`; and the outlined button's disabled outline is
the outline at 0.1 where the token names `DisabledOutlineColor`.

What differs on screen for an app on this theme, from the buttons it drew before these recipes:

- A `Secondary` button is the filled tonal one.
- A hover, a focus and a press are a layer of the label's colour over the button, and a filled or tonal button also rises
  to elevation 1 on hover.
- An outline button's label and outline are `OnSurfaceVariant` and `OutlineVariant`.
- A `Ghost` button is Material's text button: a primary label, padded as its size is.
- A `Link` button gains the state layer on hover, focus and press.
- A disabled filled or tonal button has a container of `OnSurface` at 0.1 and a label of `OnSurfaceVariant` at 0.38. A
  disabled outlined or text button dims its label and draws no container, and an outlined one keeps its outline.
- A button is never narrower than 58dp, where it was 64.

## Its five sizes

A button's size is Material's: 32, 40, 56, 96 and 136 high from `XSmall` to `XLarge`, with its padding (12, 16, 24, 48,
64), the room between icon and label (4, 8, 8, 12, 16), its icon (20, 20, 24, 32, 40), its label (label-large,
label-large, title-medium, headline-small, headline-large), its outline (1, 1, 1, 2, 3), fully rounded and pressed to a
corner of 8, 8, 12, 16 and 16. A button that states no size is the small one, as Compose's `Button` is, and a text field
keeps its own default. The square shape is a style a button is handed, with corners of 12, 12, 16, 28 and 28:

```csharp
Button("Save", size: SizeVariant.Large, style: MaterialButtons.Square)
```

Two places state the token files where Compose's code departs from them:

- The outlines of 2 and 3 at the large and the extra large are the files'; `outlinedButtonBorder` draws 1 at every size.
- There is no 36dp button under a pointer: Compose draws one behind a flag that is off
  (`isPrecisionPointerComponentSizingEnabled`), so both densities are the same numbers here.

A link button is the package's own, as Material names none: a text button padded by 12 at each side at every size.

## Its selection controls

The checkbox, the radio button, the switch and the slider are recipes of the `SelectionControls` slot, from the token
files of Compose Material 3 at 41.1.19. A switch's handle is 16 off, 24 on and 28 while pressed; a checkbox, a radio
button and a switch show a state layer of 40 about their mark; a slider's handle is a bar of 4 by 44 that narrows to 2
under a press, 6 from each track, with a stop 4 from the end.

Three numbers the token files do not state are taken from the source that does: the colour of each state layer (Material
Web's tokens), the radio's dot of 10 (`RadioButton.kt`) and the slider's inner corner of 2 (`Slider.kt`). Where
Compose's code departs from a token, the token is what is stated: a checkbox's box is 18 where Compose draws 20, and the
stop stands 4 from the track's end where Compose draws it 6.
