## ADDED Requirements

### Requirement: A type style states how it grows with the person's text size

A `TypeStyle` SHALL carry a `TypeScaling` where it carried a ceiling, and SHALL state one of three
ways to grow:

- `TypeScaling.Platform`, the value a style has when it states nothing: the size the platform itself
  sets a text of that size at the person's text size, with the line box and the tracking kept at the
  style's own ratio to the size.
- `TypeScaling.Linear(growth, ceiling)`: the size and the line box times
  `min(ceiling, 1 + growth × (s − 1))`, where `s` is the factor of the person's text size, never
  read under 0.5, and the tracking unchanged. A ceiling left out is no ceiling. `TypeScaling.Fixed`
  is a growth of 0: the style is set at its own size at every text size.
- `TypeScaling.Stops(…)`: a size and a line box at each stop, which is a factor of the person's text
  size.

`TypeStyle.ScaledSize`, `ScaledLineHeight` and `ScaledTracking` SHALL be the one resolution every
target sets type by, each taking the frame's `TypeScale`, and none SHALL round its answer to a step.
`TypeStyle.MaxScale` SHALL NOT exist. A growth that is negative, not finite or 2 or more, and a ceiling under 1,
SHALL be refused, naming the argument.

#### Scenario: The handoff's Display and Body at 130%

- **WHEN** a style of 34 on 40 that grows by `TypeScaling.Linear(0.3f, 1.15f)` and a style of 17 on 24 that grows by `TypeScaling.Linear(1, 2)` are set at a text size whose factor is 1.3
- **THEN** the first is 37.06dp in a line box of 43.600002dp, and the second 22.099998dp in a line box of 31.199999dp

#### Scenario: A ceiling

- **WHEN** the same two styles are set at a factor of 2, and then of 3
- **THEN** the first is 39.1dp and the second 34dp, at both

#### Scenario: A style that grows as its platform grows type

- **WHEN** `TypeStyle.OfSize(16, FontWeight.Regular, 0, TypeScaling.Platform)` is set on a frame whose platform has no function of its own, at a factor of 1.5
- **THEN** it is 24dp in a line box of 30dp

#### Scenario: A platform that sizes type by a function of its own

- **WHEN** a style of 14 on 20 and a style of 45 on 52, both `TypeScaling.Platform`, are set on a frame whose `TypeScale` answers 18.8 for 14 and 45 for 45, which is what Android answers at a font scale of 1.3
- **THEN** the first is 18.8dp in a line box of 26.857dp (20 × 18.8 / 14), the second 45dp in a line box of 52dp, and neither is the 18.2dp and 58.5dp a factor of 1.3 would give

#### Scenario: A fixed style

- **WHEN** a style whose scaling is `TypeScaling.Fixed` is set at a factor of 2
- **THEN** it is set at its own size and line box

#### Scenario: No step

- **WHEN** a style of 34 that grows by `TypeScaling.Linear(0.3f, 1.15f)` is set at a factor of 1.25
- **THEN** it is 36.550003dp, and not the 36.5dp a half-dp step would give

#### Scenario: A growth that cannot be

- **WHEN** code calls `TypeScaling.Linear(-1, 2)`, `TypeScaling.Linear(2)` or `TypeScaling.Linear(1, 0.5f)`
- **THEN** each throws an `ArgumentOutOfRangeException` naming the argument, in .NET and in the browser

### Requirement: A role stated by stops is set at its author's size at each text size

A style whose scaling is `TypeScaling.Stops` SHALL be set, at a factor equal to a stop's, at that
stop's size in that stop's line box, exactly. Between two stops it SHALL be set on the straight line
between them, below the first stop at the first stop's values, and above the last at the last's. Its
tracking SHALL keep the style's ratio to the size. A table SHALL be refused, naming what is wrong,
when it is empty, when a factor is not a finite number above 0, when its factors do not strictly
ascend, when it has no stop at a factor of 1, or when a size or a line box is not above 0 or is
smaller than the one before it. A `TypeStyle` SHALL refuse a table whose stop at 1 states another
size or line box than the style's own, `WithSize` SHALL scale the table with the size, and
`WithFluidSize` SHALL refuse a style that grows by stops.

#### Scenario: Apple's Body, at all twelve text sizes

- **WHEN** a style of 17 on 22 states Apple's Body by stops, at the factors 14/17, 15/17, 16/17, 1, 19/17, 21/17, 23/17, 28/17, 33/17, 40/17, 47/17 and 53/17, each computed in single precision, and is set at each of them
- **THEN** its size and line box are 14/19, 15/20, 16/21, 17/22, 19/24, 21/26, 23/29, 28/34, 33/40, 40/48, 47/56 and 53/62, each exactly

#### Scenario: Apple's Large Title, at all twelve text sizes

- **WHEN** a style of 34 on 41 states Apple's Large Title at the same twelve factors
- **THEN** its size and line box are 31/38, 32/39, 33/40, 34/41, 36/43, 38/46, 40/48, 44/52, 48/57, 52/61, 56/66 and 60/70, each exactly

#### Scenario: A style that does not grow at the small sizes

- **WHEN** a style of 11 on 13 states Apple's Caption 2 (11/13 at the first four factors, then 13/18, 15/20, 17/22, 20/25, 24/30, 29/35, 34/41 and 40/48) and is set at 14/17, at 1 and at 53/17
- **THEN** it is 11/13, 11/13 and 40/48

#### Scenario: Between two stops, and past the ends

- **WHEN** Apple's Body is set at a factor of 1.25, at 0.5 and at 4
- **THEN** it is 21.25dp, 14dp and 53dp

#### Scenario: A table with no stop at 1

- **WHEN** code builds `TypeScaling.Stops(new(0.8f, 14, 19), new(1.2f, 19, 24))`
- **THEN** it throws, saying the table states no size at a factor of 1

### Requirement: A size that follows the window grows at its two ends

A style whose size follows the window SHALL be set, at the person's text size, between its floor and
its ceiling each grown as the style's scaling grows a size of that many dp, at the share of the
window it states. Photon SHALL resolve it through `TypeStyle.AtWindow(windowWidth, scale)`, which
SHALL answer a style that is not scaled a second time, and the web SHALL write the two ends as the
grown sizes around the share of the window. Where no window is known, the style SHALL be set at its
ceiling, grown.

#### Scenario: A fluid heading at 150%

- **WHEN** `TypeStyle.OfSize(40, FontWeight.Bold, 0, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54)` is set at a factor of 1.5 on a platform with no function of its own
- **THEN** Photon lays it out 51dp tall in a 400dp window, 62.999996dp in a 1500dp one (a single's 4.2% of 1500) and 81dp in a 2400dp one
- **AND** the web writes `font-size: clamp(calc(2.125 * var(--eq-rem)), 4.2vw, calc(3.375 * var(--eq-rem)))`, which a browser whose default font size is 24px computes to the same three sizes

### Requirement: The web sets type from the browser's text size with no script

The web SHALL write every size a `TypeStyle` sets (a role's class, a style a text or a slot
overrides, and a run's) as a function of `var(--eq-rem)`, the length 16dp of type becomes at the
person's text size, which the theme's stylesheet SHALL declare as `1rem` on the root. The browser
SHALL compute from it the size `TypeStyle.ScaledSize` answers at a factor of the root's font size
over 16px, to a hundredth of a pixel, with no script run:

- `TypeScaling.Platform`: `calc(N * var(--eq-rem))`, `N` the size over 16.
- `TypeScaling.Linear`: `clamp(floor, calc(base + N * var(--eq-rem)), ceiling)`, the floor the size at
  a factor of 0.5 and the ceiling the size at the scaling's ceiling; `max(floor, calc(…))` when it
  states no ceiling; and the size in `px` alone, with its line box in `px`, when its growth is 0.
- `TypeScaling.Stops`: the first stop's size plus one `clamp(0px, calc((var(--eq-rem) - start) * slope), rise)`
  for each stretch of the table, stretches on one line written as one and flat ones left out.

The line box SHALL be the style's ratio, unitless, for a style that grows by the platform or
linearly by a growth above 0, and the same sum over the stops' line boxes for one that grows by stops. The ratio SHALL
never be written under the style's own: a browser keeps a line box in 64ths of a pixel and drops the rest. The tracking SHALL
be in `em` at the style's ratio, except for a style that grows linearly, whose tracking SHALL stay in
`px`. The server's lowering and the runtime's SHALL write the same text, byte for byte, and no size
SHALL be multiplied by a text scale in script. An email SHALL write each style at its own size in
`px`, as a message has no person's text size to read.

#### Scenario: The handoff's roles in a browser

- **WHEN** a page under Photon's theme is opened in a browser whose default font size is 16px, 20.8px and 32px
- **THEN** the computed `font-size` of a Display text is 34px, 37.06px and 39.1px, of a Heading 28px, 32.2px and 39.2px, and of a Body 17px, 22.1px and 34px
- **AND** a Display's class reads `font-size: clamp(28.9px, calc(23.8px + 0.6375 * var(--eq-rem)), 39.1px)` and `line-height: 1.176471`
- **AND** at 16px each role's line stands in a box of its style's own height, a Display in 40px and a Label in 16px, so what follows it stays on the whole pixel

#### Scenario: Safari on iOS at a larger text size

- **WHEN** a served page is opened in Safari on an iPhone whose content size is each of the twelve, and the page's body carries `font: -apple-system-body` under `@supports (-webkit-touch-callout: none)`
- **THEN** `--eq-rem` computes to Body's size at that content size over 17, times 16 (13.1765px at the smallest, 16px at the default, 49.88px at the largest), the root stays at 16px, and the rule does not apply in desktop Safari

#### Scenario: Apple's tables in a browser

- **WHEN** a page whose theme states Apple's Body, Large Title and Caption 2 by stops is opened at a default font size of 16px × 14/17, 16px, and 16px × 53/17
- **THEN** the computed size and line box of Body are 14/19, 17/22 and 53/62, of Large Title 31/38, 34/41 and 60/70, and of Caption 2 11/13, 11/13 and 40/48

#### Scenario: A style a text overrides, and a run

- **WHEN** a `Text` is set in `TypeStyle.OfSize(13, FontWeight.SemiBold, 0, TypeScaling.Platform)` and holds a run whose override is 12dp tall
- **THEN** the text's element writes `font-size: calc(0.8125 * var(--eq-rem))` and the run's `font-size: calc(0.75 * var(--eq-rem))`, from the server and from the runtime alike

#### Scenario: A fixed style keeps its bytes

- **WHEN** a role whose scaling is `TypeScaling.Fixed` is 12dp on 16dp
- **THEN** its class reads `font-size: 12px` and `line-height: 16px`

#### Scenario: A message

- **WHEN** an email is rendered under Photon's theme
- **THEN** a Body text is written at `17px`, and no `var(--eq-rem)` is in the message

#### Scenario: A size of more than four decimals

- **WHEN** a theme states a role at 40/3 on 52/3, by a table whose stop at 1 is that size, and a page is served and hydrates
- **THEN** the theme reaches the browser with every digit of the size, the line box and the tracking, the browser accepts the table, and the role's class is the one the server wrote

### Requirement: The shipped themes state their author's growth

`PhotonTheme` SHALL state, for each of its ten roles, the growth and the ceiling the handoff states
for it (`docs/design/tokens.json`, `typography.roles`), and `HandoffTokenPinTests` SHALL fail when a
role's growth or ceiling is not the handoff's. `MaterialTheme` SHALL state `TypeScaling.Platform` for
every role, since Material states its type in scaled pixels and each platform's own implementation
grows them: by Android's converter on Android, and by the root's font size on the web.

#### Scenario: Photon's roles at the largest size

- **WHEN** each role of `PhotonTheme` is set at a factor of 2
- **THEN** Display is 39.1dp, Heading 39.2, Title 32, TitleSmall 24, BodyL 34, BodyM 30, Label 26, Caption 24, LabelSmall 22 and Overline 14, the handoff's own column

#### Scenario: A role whose growth is not the handoff's

- **WHEN** `PhotonTheme` states `TypeScaling.Linear(0.5f, 1.15f)` for Display
- **THEN** `HandoffTokenPinTests` fails, naming the role and both growths

#### Scenario: Material on Android

- **WHEN** a `Text` in Material's BodyM is drawn on Android 14 or later at a font scale of 1.3
- **THEN** it is set at the size `TypedValue.applyDimension` answers for 14 scaled pixels on that device, in a line box at the role's ratio to it
