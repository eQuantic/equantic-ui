## ADDED Requirements

### Requirement: A box blends into its collapsed look as its header collapses

A box's `Collapsed` diff SHALL apply in proportion to the fraction of the nearest COLLAPSING header around it, a
`Pinned` whose `CollapseExtent` is above zero: `clamp((Offset - top) / CollapseExtent, 0, 1)`, `top` being where that
header is drawn. Each member the diff names SHALL be drawn at its resting value plus the fraction of the way to the
diff's value, on the web and on Photon, continuously as the view scrolls, with no component built again. Colours SHALL
blend premultiplied in sRGB, transforms component by component, elevations and shadows as their shadow lists. A
header that collapses nothing SHALL pass the fraction of the one around it through. A box in no collapsing header SHALL
keep its resting look.

#### Scenario: Half collapsed

- **WHEN** a box with `Opacity = 1` and `Collapsed = new StyleDiff { Opacity = 0, Background = white }` over a resting
  black fill is in a header with `CollapseExtent = 144` scrolled by 72 points
- **THEN** the box is drawn at opacity 0.5 with a fill of sRGB (0.5, 0.5, 0.5), on the web and on Photon

#### Scenario: Nothing is built

- **WHEN** that header's scroll view is scrolled from 10 to 40 points, its sliver ranges unmoved
- **THEN** the box's opacity follows from 0.93 to 0.72 on both targets and no component is built again

#### Scenario: A toolbar nested in the bar

- **WHEN** a box with a `Collapsed` diff is inside a pinned header that collapses nothing, inside a header that
  collapses, scrolled half way
- **THEN** the box is drawn at half its diff, the outer header's fraction, on both targets

#### Scenario: A re-render keeps the look

- **WHEN** the page renders again while the header is half collapsed
- **THEN** the box is still drawn at half its diff on the web, before and after the next scroll

### Requirement: A collapsed look sits between the scrolled look and a control's states

The `Collapsed` blend SHALL be laid over the box's `Scrolled` diff and under its hover, its control's focus and its
control's press, member by member, on both targets, whatever order the rules reach the stylesheet in. A member the
`Collapsed` diff names SHALL follow the scroll without the box's `Transition`.

#### Scenario: A hovered action in a collapsing bar

- **WHEN** a box declares a fill, a `Collapsed` diff that changes its opacity and a `Hover` diff that changes its fill,
  its header is half collapsed and the pointer is over it
- **THEN** it shows the hover's fill and half its collapsed opacity, on both targets

### Requirement: A collapsed look interpolates or is refused

`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff that sets `Gradient` or `BorderWidth`, naming the
member: a gradient does not interpolate, and a border width moves layout.

#### Scenario: A gradient in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Gradient = … }`
- **THEN** the construction throws an `ArgumentException` naming `Gradient`
