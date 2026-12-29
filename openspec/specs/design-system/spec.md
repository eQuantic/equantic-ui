# design-system Specification

## Purpose
How the design system in `docs/design` is held to the SDK: the figures its pages print, the status
of each block, the tokens it publishes, and the contrast its palette must clear.

## Requirements

### Requirement: A figure a design page prints is its token's value

A number a design page prints that derives from a token SHALL carry the token's path in a
`data-token` marker and SHALL equal the value the SDK's pin holds for that path. A number the SDK
counts SHALL carry a `data-figure` marker and SHALL be exactly the count. The number of marked
figures SHALL NOT fall below the recorded floor.

#### Scenario: A marked figure drifts from its token

- **WHEN** a page prints `<span data-token="touch.minTarget">44</span>` while `Touch.MinTarget` is 48
- **THEN** `HandoffFigureTests` fails, naming the page, the path and both values

#### Scenario: A re-export drops the markers

- **WHEN** a re-export of the pages leaves fewer marked figures than the floor
- **THEN** `HandoffFigureTests` fails instead of passing with nothing to compare

#### Scenario: A counted figure is not the count

- **WHEN** a page shows `56.9` in a `data-figure="components.count"` marker and the SDK has 56 components
- **THEN** `HandoffFigureTests` fails, where a comparison that truncated first let it pass

### Requirement: A block's status is derived from the SDK

Every item of `docs/design/status.json` that is, or was, a request SHALL carry a probe (a line of a
`PublicAPI` file, or a reference in the source) and SHALL have the status the probe proves, or, when
the SDK cannot prove it, SHALL say why in `checkedByHand`. A shipped item's claims SHALL appear on no
page.

#### Scenario: A request ships

- **WHEN** the probe of an item marked `request` appears in the public API
- **THEN** `HandoffStatusTests` fails until the entry and every page call it shipped

#### Scenario: A shipped item's probe disappears

- **WHEN** the probe of an item marked shipped is no longer found
- **THEN** `HandoffStatusTests` fails

#### Scenario: An item with no probe gives no reason

- **WHEN** an item's probe is null and it has no `checkedByHand` reason
- **THEN** `HandoffStatusTests` fails, naming the item

### Requirement: Every public token is published or exempt

Every public member of the SDK's token classes SHALL be published at a `tokens.json` path that a test
compares, or SHALL be named as exempt with the reason it is not a design value.

#### Scenario: A token class gains a member

- **WHEN** a public member is added to `Sizing` or `Touch` and neither published nor exempted
- **THEN** `HandoffSdkCoverageTests` fails, naming the member

### Requirement: The palette clears APCA as well as WCAG 2

Every text colour the design system defines SHALL clear its APCA floor, in the light and the dark
theme, against the lowest-contrast of `Background`, `Surface` and `SurfaceSubtle`: Lc 75 for Primary
and Secondary text, and Lc 60 for Muted and Link. Every label on a fill or a Subtle SHALL clear Lc 60
against that fill, and `BorderStrong` SHALL clear Lc 15 against `Surface` and `Background`, the
grounds Foundations §01 measures a field's boundary on. These sit beside the WCAG 2 ratios the design
tokens already hold.

#### Scenario: Muted text in dark mode

- **WHEN** muted text is measured on `SurfaceSubtle` in the dark theme
- **THEN** its contrast is at least Lc 60, where the palette before this change measured Lc 42.2

#### Scenario: The formula is checked before it judges

- **WHEN** `DesignTokenApcaTests` runs
- **THEN** its APCA 0.0.98G implementation first reproduces the reference values, so a wrong constant fails before any pair is judged

### Requirement: A colour resolves at the system's contrast level

Every colour token SHALL resolve with a `ContrastLevel` beside the `ThemeMode`, and the level SHALL be
one of `Standard`, `Medium` and `More`. It SHALL be read from the system on every target where the
system offers one: Increase Contrast on iOS and macOS selects `More`, the contrast level on Android 14
and later selects `Medium` or `More`, and `prefers-contrast: more` in the browser selects `More`. A
token that states no pair above Standard SHALL resolve to its Standard pair at every level. An app
SHALL state nothing to get it. A token of the app's own SHALL step up as a theme's does, on every
target, whether or not the theme states a pair of its own at that level.

#### Scenario: A fill the theme steps up

- **WHEN** Photon paints PhotonTheme's dark Primary fill with the host at `ContrastLevel.More`
- **THEN** it paints `#AED5FE`, the handoff's More leg, where Standard paints `#76BAFF`

#### Scenario: Muted text in the browser

- **WHEN** the browser reports `prefers-contrast: more` on a page of an app using PhotonTheme
- **THEN** every element painted in Muted text paints `#475261` in light and `#C5D1DF` in dark

#### Scenario: A theme without a More palette

- **WHEN** an app's theme states no More pair for any token
- **THEN** its own colours paint the same at every level, and its stylesheet flips only the contrast toggles under the query

#### Scenario: An app's own token

- **WHEN** a text and a tile are tinted by an app's token with a More pair, under a theme with no More palette
- **THEN** Photon paints them in the More leg at `ContrastLevel.More`, and the browser paints them in the More pair under `prefers-contrast: more`, in both modes

#### Scenario: The middle level under a theme that states two

- **WHEN** Photon paints PhotonTheme's dark Primary fill with the host at `ContrastLevel.Medium`
- **THEN** it paints `#AED5FE`, the leg it paints at `ContrastLevel.More`

#### Scenario: A token with a pair at each level

- **WHEN** Photon paints a fill whose token states a Medium pair and a More pair, each leg another colour, at each of the three levels in each mode
- **THEN** it paints six different colours, each the leg the token states for that mode and level

### Requirement: The palette clears its floors at each contrast level

At `ContrastLevel.More`, PhotonTheme SHALL clear the WCAG 2 targets on the strictest ground (12:1,
9:1 and 7:1 for Primary, Secondary and Muted text, 3:1 and 4.5:1 for Border and BorderStrong, 7:1
for every label on a fill or a Subtle) and the APCA floors one level up (Lc 90 for body text, 75 for
Muted and labels, 30 for BorderStrong). Its More values SHALL be the ones `tokens.json` publishes
under `color.more`, compared both ways. PhotonTheme SHALL state no Medium pair, since its design
language defines two levels: at `ContrastLevel.Medium` every one of its tokens SHALL answer what it
answers at `ContrastLevel.More`.

#### Scenario: A More value drifts

- **WHEN** a More value in `tokens.json` differs from PhotonTheme's
- **THEN** `HandoffTokenPinTests` fails naming the token and both values

#### Scenario: A token steps up without the handoff

- **WHEN** PhotonTheme gives a token a More pair that `color.more` does not list
- **THEN** `HandoffTokenPinTests` fails saying the SDK steps it up and the handoff lists no More pair

#### Scenario: A Medium pair the handoff does not define

- **WHEN** PhotonTheme gives a token a Medium pair that is not its More pair
- **THEN** `HandoffTokenPinTests` fails naming the token and saying the handoff defines no middle level

### Requirement: A theme's code palette reaches the browser

The shell's theme data SHALL carry the colour of every `CodeTokenKind`, and the browser's theme SHALL answer `Code` from
it, so a theme that overrides `Code` colours a `CodeBlock` alike on the server, on Photon and in the browser.

#### Scenario: A theme that overrides Code

- **WHEN** a theme answers its own colour for `CodeTokenKind.Keyword`
- **THEN** the theme data carries that colour, and the materialized theme answers it for `keyword`

### Requirement: A Photon app's theme is chosen in C# alone

A Photon app SHALL take its theme from `UseTheme(theme)` on its builder, and Photon's own theme when it
chooses none. The options bound from configuration SHALL reach no theme, so configuration names none
and the configuration binder walks nothing a theme holds.

#### Scenario: An app chooses a theme

- **WHEN** an app calls `UseTheme` with a Material theme, and its command line names `Eq:Photon:Theme`
- **THEN** the app's theme is the Material theme

#### Scenario: The bound options

- **WHEN** the types the bound options reach are walked as the binder walks them
- **THEN** none of them is a theme, and none is a `TypeStyle`

### Requirement: A theme colour is read through its own variable

On the web, a value the realizer writes for a theme colour SHALL be read through that role's variable, with the
role's own Standard pair as the fallback, alone and inside a composite value. A value that is a role's whole value
SHALL be that role's variable before any colour is looked for inside it, and a composite value SHALL be read once, so
no colour is looked for inside a fallback the rewrite wrote. The server and the runtime SHALL write the same text.

#### Scenario: A role whose Standard pair another role shares

- **WHEN** a theme gives BorderStrong a More pair and gives Border, with no More pair, BorderStrong's Standard pair
- **THEN** BorderStrong's colour reads `var(--eq-color-border-strong, <the Standard pair>)` and Border's reads `var(--eq-color-border, <the Standard pair>)`

#### Scenario: Inside a composite value

- **WHEN** that theme's BorderStrong is written in a border, or both roles in one shadow
- **THEN** the value reads `1px solid var(--eq-color-border-strong, <the Standard pair>)`, each fallback is the role's own pair, and no variable is written inside another's fallback

#### Scenario: The two atomizers

- **WHEN** the server and the runtime atomize the same composite value under that theme
- **THEN** they write the same text and the same class, as the atomizer's shared fixture pins

### Requirement: A token states a pair at each level, and answers the nearest one it states

`ColorToken.WithMore(light, dark)` and `ColorToken.WithMedium(light, dark)` SHALL each state the
token's pair at that level and leave the other level as it was, so the two calls SHALL give the same
token in either order. A level the token does not state SHALL answer the nearest level it does: at
`ContrastLevel.Medium` its More pair, and at `ContrastLevel.More` its Medium pair, and its Standard
pair where it states neither. A leg that is stated SHALL be kept when it equals the Standard one.
`MediumLight`, `MediumDark`, `MoreLight` and `MoreDark` SHALL answer the leg `Resolve` answers for
that mode and level.

#### Scenario: Either order

- **WHEN** a token is written `new ColorToken(a, b).WithMedium(c, d).WithMore(e, f)`, and again with the two calls swapped
- **THEN** the two are equal, and each resolves `c` in light at Medium and `e` in light at More

#### Scenario: A token that states only More

- **WHEN** `new ColorToken(a, b).WithMore(e, f)` is resolved in light at `ContrastLevel.Medium`
- **THEN** it answers `e`

#### Scenario: A token that states only Medium

- **WHEN** `new ColorToken(a, b).WithMedium(c, d)` is resolved in light at `ContrastLevel.More`
- **THEN** it answers `c`, never `a`

#### Scenario: A token that steps up at More alone

- **WHEN** `new ColorToken(a, b).WithMedium(a, b).WithMore(e, f)` is resolved in light at each level
- **THEN** it answers `a` at Standard, `a` at Medium and `e` at More

#### Scenario: A More leg stated equal to its Standard one

- **WHEN** `new ColorToken(a, b).WithMore(a, f).WithMedium(c, d)` is resolved in light at `ContrastLevel.More`
- **THEN** it answers `a`, never `c`

### Requirement: Two tokens are equal when they paint the same

Two `ColorToken` values SHALL be equal, and SHALL hash alike, when they answer the same colour in
both modes at every level, whatever each states. A record that holds a token, a dictionary keyed by
one and the default comparer SHALL follow the same rule, on .NET and in the browser.

#### Scenario: A Medium pair stated equal to the More pair

- **WHEN** `new ColorToken(a, b).WithMore(e, f).WithMedium(e, f)` is compared with `new ColorToken(a, b).WithMore(e, f)`
- **THEN** the two are equal and hash alike, and two records that hold one each are equal

#### Scenario: A token built anew from what another answers

- **WHEN** a token is built from another's `Light` and `Dark`, with `WithMore` given its `MoreLight` and `MoreDark` and `WithMedium` its `MediumLight` and `MediumDark`
- **THEN** it equals the first, whichever of the two pairs the first stated

#### Scenario: Tokens that differ at one level

- **WHEN** two tokens answer the same five legs and another dark leg at Medium
- **THEN** they are not equal

### Requirement: A token derived from another keeps every level

A token that `WithOpacity` or `MidpointWith` answers, and a tone `ReferenceTones` derives, SHALL be
derived leg by leg at every level: each leg of the answer from the same leg of what it was derived
from. Every public member of `ColorToken` that answers a `ColorToken` SHALL hold this, on .NET and
in the browser.

#### Scenario: A translucent token

- **WHEN** `WithOpacity(0.5f)` is asked of a token whose six legs are six colours
- **THEN** the answer's six legs are those six colours, each at half its alpha

#### Scenario: A reference's tone at the middle level

- **WHEN** reference tones are derived for a hue over a surface whose Medium pair is its own
- **THEN** the tone's Medium legs are derived against the surface's Medium legs and reach 4.5:1 against them, and the runtime derives the same legs

#### Scenario: A member added later

- **WHEN** a public member that answers a `ColorToken` is added to `ColorToken` and answers a token with fewer differing legs than the one it was asked of
- **THEN** a test fails naming the member, without that test having been changed

### Requirement: A token crosses with the fewest legs that say it

Wherever a token is written for another process (a Server Action's argument and result and a theme's
own records, the theme's JSON, and the runtime's generated design system), its More pair SHALL be
written when the token differs from its Standard pair at Medium or at More, and its Medium pair when
that pair is not its More pair. A reader SHALL state each pair it finds, so a token that crosses
SHALL equal the one that was written, and SHALL answer every public member in the browser as it
answers on .NET, wherever the theme states it: as a colour of its own, as a member of any slot or in
a list of one. A token that states no pair above Standard, and a theme none of whose tokens has a
Medium pair of its own, SHALL be written as before this requirement.

#### Scenario: PhotonTheme's JSON

- **WHEN** PhotonTheme is serialized for the browser, and the runtime's design system is generated
- **THEN** both are byte for byte what they were

#### Scenario: Every shape of token, through every writer

- **WHEN** a flat token, one that states only More, one that states only Medium, one that states both, one that steps up at More alone and one whose More pair is back at Standard are each written by the serializer, by the theme's JSON and by the generator, and read back
- **THEN** each comes back equal to what was written, and only the last three carry a Medium pair

#### Scenario: A token read by a page's code

- **WHEN** code that crosses to the browser reads every public member of a token that states a Medium pair and a More pair, built in the browser and arrived with the theme
- **THEN** the browser answers each as .NET does, `Resolve` at `ContrastLevel.Medium` included

#### Scenario: A colour of each shape in every slot

- **WHEN** a token of each of those shapes stands in each member of each slot that holds a colour, or a list of them, and the browser reads the theme's JSON
- **THEN** it reads each member's six legs as .NET answers them

#### Scenario: A field whose border the theme states

- **WHEN** the theme's input slot states a border with a More pair, and the person asks for more contrast once the page has hydrated
- **THEN** every field the browser drew paints its border in the More leg

### Requirement: Every level reaches paint

A Photon host SHALL paint, at every member of `ContrastLevel`, the leg a token answers at that level
in the host's mode. The proof SHALL enumerate the enum's members, so a level added later is drawn
without the proof being changed.

#### Scenario: One tree at every level

- **WHEN** the same tree, filled by a token whose six legs are six colours, is drawn in each mode with the host's settings at each member of `ContrastLevel`
- **THEN** each frame paints the leg of its mode and level, and a change of the level alone asks for a frame and builds no component

### Requirement: The web paints Standard or More, and writes nothing for a level no browser reports

On the web a colour SHALL paint its Standard pair, and the pair it answers at `ContrastLevel.More`
under `prefers-contrast: more`. No browser reports a middle level, so the web SHALL write a colour
from those two pairs alone: two tokens that answer the same pairs at Standard and at More SHALL write
the same stylesheet, atomic classes and inline values, whatever either answers at Medium.

#### Scenario: A theme whose tokens state a Medium pair

- **WHEN** a theme's Border states a Medium pair and a More pair, and its stylesheet and a page are written
- **THEN** both are what they are for the same theme with the Medium pair left out

#### Scenario: A token that states only Medium, in the browser

- **WHEN** a tile is tinted by an app's token that states only a Medium pair, and the browser reports `prefers-contrast: more`
- **THEN** the tile paints the Medium pair, which is what the token answers at More

### Requirement: The handoff's control ladder has a rung for every size

`docs/design/tokens.json` SHALL publish a row of the control ladder for every value of `SizeVariant`, the extra small
included: its height, padding, gap, label size, icon, radius and hit target, with what a compact target changes of
it, and the avatar's side and initials at that size. `sizeVariants.values` SHALL list the sizes in the order of the
enum's values, and `HandoffTokenPinTests` SHALL hold each number to what `Sizing` answers.

#### Scenario: The extra small's row

- **WHEN** `HandoffTokenPinTests` reads `controlMetrics.xsmall`
- **THEN** each number equals `Sizing`'s for `SizeVariant.XSmall` at that density, and a row left out fails the
  pin, naming `controlMetrics.xsmall` as unpublished

#### Scenario: The order of the sizes

- **WHEN** the handoff lists `XSmall` anywhere but fifth
- **THEN** the pin fails naming the handoff's index and the enum's value, since the enum is appended to and never
  reordered
