# Proposal

Closes #2146, a slice of #2122 and #2349.

## Why

The layout nodes are the most used types of the vocabulary, and the ones a screen could reach the least of through a
factory. Twenty-four of their knobs had no factory at all, so a bar with a background was
`new Row(gap: 8) { Background = theme.Surface }` in a tree of factories, and twenty-one more were a tail the factory set
after `new`, which left the initializer as a second door to each. The rule is one door: the constructor's argument, which
the factory mirrors. It lands before the prerelease label goes, since from 1.0 a member leaves only in a major.

## What Changes

- **Every knob of these 15 types is an optional constructor parameter, after the ones the constructor had and in the
  factory's order**, and the factory sets nothing but the node's key after `new`:
  - lines and boxes: `Row` and `Column` (`width`, `height`, `background`, `cornerRadius`), `Grid` (`width`, `height`,
    `padding`), `Stack` (`width`, `height`), `Flexible` and `Spacer` (`animateChanges`), `Card` (`padding`, `width`),
    `Divider` (`leadingInset`)
  - what stands in its parent: `Positioned` (the four fractions, `shiftX`, `shiftY`, `layer`), `SafeArea` (`extra`),
    `AdaptiveNode` (`mediumFrom`, `expandedFrom`)
  - what scrolls: `ScrollView` (`width`, `height`, `offsetCorrection`, `offset`, `request`, `onScrolled`,
    `onViewportChanged`, `fillViewport`), `CustomScrollView` (`width`, `height`, `cacheExtent`), `Pinned`
    (`collapseExtent`, `float`, `scrolledStyle`, `transition`), `InView` (`threshold`)
- **Each property loses its `init`**, those the constructor already carried included (`Row.Gap`, `Positioned.Top`), so none
  of these types keeps a second door. `Child` and what every node carries (`Key`, `Bookmark`, `AlignSelf`, `GridSpan`)
  stay. A call that passed the old parameters compiles unchanged.
- **`Spacer.FixedLength` gains no parameter.** A spacer has a weight or a length, never both, and the length's door is
  `Gap(length)`, `Spacer.Fixed(length)` beside `new`. The property only loses its `init`.
- **A refusal names the parameter.** `Flexible`, `Spacer`, `Pinned` and `InView` checked their numbers where an initializer
  set them. Their constructor is the one door now and refuses there, so `ParamName` is `flex` where it was `Flex`.
- **The vocabulary's hand-written twins take the knobs positionally, in the C# order.** `Row`'s and `Column`'s twins took
  either positional arguments or a configuration in the place of the second one, a shape of the first hand-written
  screens; that second shape goes with the code that told the two apart.
- **Every call site moves off the initializer**: the components, the charts, the spreadsheet, the design systems, the
  samples, the templates and the tests.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Prior art

Flutter's `Row`, `Stack`, `Positioned`, `SafeArea` and `SingleChildScrollView` take every setting as a named argument of
the constructor and hold it in a final field, and `Positioned`'s asserts name the arguments. `Spacer` takes its `flex`
alone, and a rigid gap is a `SizedBox`, the split `Spacer` and `Gap` make here. MAUI and Blazor set properties after
construction, since XAML and Razor write them so. These types follow Flutter's shape, as every slice of #2122 did.

## Impact

- `eQuantic.UI.Primitives`: twelve nodes' constructors and properties (a contract break, in preview).
- `eQuantic.UI.Components`: `Card`, `Divider` and `CustomScrollView`, and the 15 factories' bodies.
- `eQuantic.UI.Runtime`: the hand-written twins, the regenerated ones, and the specs that build them.
- The design tool sets a layout knob as an argument (`Row(gap: 8, width: …)`) where it wrote an initializer: it asks the
  constructor first already.
- The wiki's Upgrading page. `openspec/specs/component-factories`, and the examples of `flex-layout`,
  `transpiler-expressions`, `transpiler-vocabulary-values` and `transpiler-classes`, which wrote these knobs as an
  initializer.
