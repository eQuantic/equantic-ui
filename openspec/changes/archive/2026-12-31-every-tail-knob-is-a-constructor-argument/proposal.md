# Proposal

Closes #2350, a slice of #2349.

## Why

A factory could reach a knob in two ways: a constructor parameter it mirrors, or a tail of its own that sets an
init-only property after `new`. The tail kept a second door to the same knob: `new Slider(value) { Max = 900 }` compiled
beside `Slider(value, max: 900)`, against the rule that trees are written with factories, and a factory's default could
disagree with the property's own. #2349 closes that door, a family a slice, before the prerelease label goes, since from
1.0 a member leaves only in a major.

Measured first, over `UI`, `ChartsUI` and `SpreadsheetsUI`: 35 factories set something other than the node's key after
`new`. Eight are layout nodes (`Column`, `Row`, `Grid`, `Stack`, `Positioned`, `ScrollView`, `Pinned`,
`CustomScrollView`), which #2146 takes, and two are the engines' surfaces (`CodeSurface`, `SheetSurface`), which #2150
takes. The other 25 are here. `Anchored`, `Popover`, `Tooltip`, `Overlay`, `Drawer`, `Banner`, `CookieConsent`,
`NumberInput` and `MoneyInput`, which the issue names, had none left: the slices that shipped since took them.

## What Changes

- **Every knob of these 25 types is an optional constructor parameter, after the ones the constructor had and in the
  order the factory has**, and the factory sets nothing but the node's key after `new`:
  - gestures and drawing: `Canvas`, `Listener`, `RawGestureDetector`, `ContextTarget`, `DropTarget`, `Sortable`,
    `SortableItem`, `DropZone`, `DragItem`, `CameraPreview`
  - tables: `TableViewport`, `TableView`, `Spreadsheet`
  - what a reader hears: `Progress`, `LiveRegion`, `Group`, `Semantics`, `ExcludeSemantics`
  - controls: `Switch`, `Slider`, `RadioGroup`, `ProgressBar`, `TextInput` (`titleHidden`), `Menu`, `ContextMenu`
- **Each property loses its `init`**, those the constructor already carried included (`Sortable.Style`, `Slider.Value`),
  so none of these types keeps a second door. `Child` and what every node carries (`Key`, `Bookmark`, `AlignSelf`,
  `GridSpan`) are the node's own and stay. A factory call and a positional call of a constructor compile unchanged.
- **No dependency knob is left out.** The issue kept room for `TextInput.Formatter`. It is a constructor argument
  already, an interface that says it is the caller's to pass.
- **The vocabulary's hand-written twins take the knobs positionally, in the C# order**, and their config keeps only the
  node's own settings. The transpiled twins are written again.
- **Every call site moves off the initializer**: the components, the charts, the spreadsheet, the samples and the tests.
- **Two checks hold what a tail's checks held, and more.** The tail checks read what an initializer sets, so a knob that
  became an argument left them. Every argument of every factory is now varied alone and read back from the property it is
  named for, with the others unmoved, and every node's hand-written twin is held to its C# constructor's parameters, by
  name and in order. `CustomMultiChildLayout`'s and `CustomSingleChildLayout`'s twins named theirs `delegate`, where C#
  says `layoutDelegate`, and take its name.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Prior art

In Flutter a component's configuration is its constructor's named parameters, held in final fields, and there is no other way
to set one. MAUI and Blazor set properties after construction, since XAML and Razor write them so. These types follow
Flutter's shape, as every slice of #2122 did.

## Impact

- `eQuantic.UI.Primitives`: sixteen nodes' constructors and properties (a contract break, in preview).
- `eQuantic.UI.Components`: eight components' constructors and properties, and the factories' bodies.
- `eQuantic.UI.Spreadsheets`: `Spreadsheet`'s constructor, its three properties and its factory.
- `eQuantic.UI.Runtime`: the hand-written twins, the regenerated ones, and the specs that build them.
- `tests/eQuantic.UI.Web.Tests`: the two checks.
- The wiki's Upgrading page. `openspec/specs/component-factories`, and the examples of `transpiler-classes`,
  `transpiler-vocabulary-values` and `screen-reader-parity`, which wrote these knobs as an initializer.
