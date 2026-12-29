# typography Specification

## Purpose
What a type size is on every target: a size in dp, or a size that follows the window between a floor
and a ceiling, set the same way on the web, on Photon and in an email.

## Requirements

### Requirement: A type size can follow the window between a floor and a ceiling

A `TypeStyle` made with `WithFluidSize(min, percentOfWindow, max)` SHALL be set at
`percentOfWindow` percent of the window's width, never under `min` nor over `max`, with its line box
at the style's own ratio. The web SHALL write `font-size: clamp(min, Nvw, max)` and a unitless
`line-height`, identically from the server render and from hydration; Photon SHALL measure and paint
it at the window it lays out against. Where no window is known, the style SHALL be set at its
ceiling.

#### Scenario: The handoff's display heading

- **WHEN** a `Text` is set in `TypeStyle.OfSize(40, FontWeight.Bold, 0, TypeScaling.Platform).WithFluidSize(34, 4.2, 54)`
- **THEN** the web lowers it to `font-size: clamp(34px, 4.2vw, 54px)` and `line-height: 1.25`, and
  Photon lays it out 34dp tall in a 400dp window, 42dp in a 1000dp one and 54dp in a 2000dp one,
  each in a line box 1.25 times that

#### Scenario: The tracking follows the size

- **WHEN** a style 54dp tall tracked at -1.89 is made fluid between 34 and 54
- **THEN** the web writes `letter-spacing: -0.035em`, and Photon tracks it at -1.19 in a 400dp window

#### Scenario: Refused when it cannot be

- **WHEN** a fluid size is asked for with a floor that is not positive, a share of the window that
  is not positive, or a ceiling under its floor
- **THEN** the call throws, naming the argument, on both sides of the parity line

### Requirement: A size in dp gives a fluid size way

`TypeStyle.WithSize(size)` SHALL return a style whose size is `size` dp and which no longer follows
the window, and a style that never followed the window SHALL lower and lay out exactly as before.

#### Scenario: A resized fluid style

- **WHEN** `WithSize(20)` is applied to a fluid style
- **THEN** its `Fluid` is null and it is 20dp at every window

### Requirement: Text with no face of its own is set in the theme's text face

A text whose role and call site name no family SHALL be set in the theme's `TextFamily` when it is proportional, and in `MonoFamily` when it is monospaced. A family the role or the call site named SHALL stay. Photon and the email SHALL resolve it through the one merge of a role, a node and the theme. The web SHALL reach it through the document's face, which every text inherits.

#### Scenario: A brand's text face

- **WHEN** a theme answers `TextFamily` "Atkinson Hyperlegible Next", and a `Text` in a role with no family is laid out
- **THEN** Photon measures and paints it in that face, and the web sets the document's `font-family` to it

#### Scenario: A role's own face stays

- **WHEN** the same theme cuts its Heading role in "Newsreader"
- **THEN** a heading is set in "Newsreader" on every target

#### Scenario: Code keeps the code face

- **WHEN** a monospaced `Text` is laid out under a theme that answers both `TextFamily` and `MonoFamily`
- **THEN** it is set in `MonoFamily`

### Requirement: A style names its face by a family that carries its files

`TypeStyle.Family`, `IAppTheme.TextFamily` and `IAppTheme.MonoFamily` SHALL be a `FontFamily`, so a style that names a face a theme ships carries the face's files with it. The measurer, the rasterizer and the raster cache SHALL key on the family as they key on the rest of the style.

#### Scenario: A role cut in a face the theme ships

- **WHEN** a theme cuts its Heading role in a family it ships, on a machine where that family is not installed
- **THEN** Photon measures and draws a heading in that family, and the web's heading class names it and the page declares its files

### Requirement: Text is set in each of the nine weights

`FontWeight` SHALL name the nine weights OpenType defines: `Thin` (100), `ExtraLight` (200), `Light` (300),
`Regular` (400), `Medium` (500), `SemiBold` (600), `Bold` (700), `ExtraBold` (800) and `Black` (900). Text set
in any of them SHALL be drawn at that weight: on the web, by the server and by the runtime alike, and on
Photon, by each shell's text engine. A family that ships files SHALL be drawn from the file that sets the
weight and the slant, or, when none does, from the file a browser would choose (CSS Fonts §5.2), on the web,
on Apple, on Android and on Windows, and on Apple a variable file SHALL be set at the weight on its `wght`
axis. A static face's weight SHALL be the one position its `STAT` table gives it on `wght` when it gives one,
and its weight class otherwise. On Windows and on Android from API 28, whose text engines are asked for a
weight over the file chosen, a static file asked for the weight it sets, or for a heavier one when the file
sets 600 or more, SHALL be drawn as the file draws, whatever weight the file declares itself. On Android below
API 28, which cannot be asked for a weight, the shell SHALL draw a weight below 600 as regular and the others
as bold.

#### Scenario: A light weight on the web

- **WHEN** a page sets text in `FontWeight.Light`
- **THEN** the markup the server renders and the node the runtime lowers both carry `font-weight: 300`

#### Scenario: A family that ships a file per weight, on Photon

- **WHEN** Photon on Apple or on Windows measures text set in `Light` in a family that ships files at 300,
  400 and 700
- **THEN** it measures as the 300 file does

#### Scenario: The system face, on Photon

- **WHEN** Photon on Apple draws the same text in the system face in each of the nine weights
- **THEN** each one draws differently from the eight others

#### Scenario: Two thin faces that share a weight class

- **WHEN** an app declares Inter's `Thin` and `ExtraLight` from Google Fonts, whose files both carry the
  weight class 250 and give 100 and 200 in their `STAT`
- **THEN** the catalog carries them at 100 and 200, and the web, Apple, Android and Windows draw each weight
  from its own file

#### Scenario: A file weighed heavier than it declares, on Windows

- **WHEN** a family's one file declares the weight class 400 and the family gives it 700, and Photon on
  Windows draws text in it in `Bold`
- **THEN** it draws as the same file does in `Regular` in a family that gives it 400, with no bold laid over
  it, and so it does in `Black`

#### Scenario: A file weighed heavier than it declares, on Android

- **WHEN** a family's one file declares the weight class 400 and the family gives it 700, and Photon on
  Android from API 28 draws text in it in `Bold`
- **THEN** it draws as the same file does in `Regular` in a family that gives it 400, with no bold laid over
  it, and so it does in `Black`

#### Scenario: A weight a lighter file lacks, on Android

- **WHEN** a family's one file declares the weight class 400 and the family gives it 400, and Photon on
  Android from API 28 draws text in it in `Bold`
- **THEN** it draws bolder than the same file does in `Regular`, as a browser synthesizes the bold a family
  lacks

#### Scenario: A variable file, on Apple

- **WHEN** Photon on Apple measures text set in `Bold` in a family that ships one variable file whose `wght`
  axis runs from 100 to 900
- **THEN** it measures as the file's instance at 700 does, not as its default instance

#### Scenario: A weight the family does not ship

- **WHEN** text is set in `SemiBold` in a family that ships files at 300, 400 and 700
- **THEN** the web, Apple, Android and Windows draw it from the 700 file, as a browser chooses

#### Scenario: A provider's weights

- **WHEN** an app declares `[assembly: GoogleFont("Inter", FontWeight.Light, FontWeight.Black)]`
- **THEN** the build fetches Inter's 300 and 900 files, and `Fonts.Inter` carries both

### Requirement: A length is written alike on the server and in the browser

The twin's `px` SHALL write what the server's `TokenCss.Px` writes, which is `ToString("0.##")` of a float: its
seven significant digits, rounded half away from zero to two decimals, no trailing zero, the sign kept on a zero
that is not one exactly, so the atomic class named from the text is the same on both sides.

#### Scenario: Halfway between two hundredths

- **WHEN** `px` writes `1.005f`
- **THEN** it writes `1.01px`, as the server does; it wrote `1px`

#### Scenario: Past seven digits

- **WHEN** `px` writes `16777216f`
- **THEN** it writes `16777220px`, as the server does

### Requirement: The nearest theme sets the faces of the text under it

A text whose role and call site name no family SHALL be set in the `TextFamily` of the nearest `Theme` above it when it is proportional, and in that theme's `MonoFamily` when it is monospaced, with the theme of the frame the text is drawn in as the nearest when no `Theme` is above it: the app's, or the theme a bridge (`VisualNodeComponent`) is drawn in when it is handed one of its own. This SHALL hold for a `Text`, a run inside one, a `TextEntry`, and every text a component of the SDK builds from a role. A family the role or the call site named SHALL stay. Photon SHALL resolve the face through the one merge of a role, a node and a theme, with the role cut by the app's theme and the face given by the nearest theme; the email, which resolves a section's role and colour through the nearest theme, SHALL resolve its face there too. On the web, a `Theme` whose faces differ from the faces in effect above it SHALL write them as a face scope on its child's own element, add no element, and write nothing when its faces are the same as those in effect. The server's lowering and the runtime's lowering SHALL write the same scope, byte for byte, so a page keeps it through hydration and through every re-render in the browser. A bridge drawn in a theme of its own SHALL be a themed subtree on the web, as Photon draws a frame in its theme: where that theme's faces differ from the document's, its root element SHALL carry their face scope, as a `Theme`'s child does, and a `Theme` inside it SHALL be compared with them; a bridge with no theme of its own SHALL be drawn in the document's theme and write nothing. A family with files that the scope names SHALL be declared in the head of the page the server renders, and declared in the document by the runtime the first time it lowers the scope.

#### Scenario: A section with its own text and code faces

- **WHEN** an app whose theme names no faces places `new Theme(brand, Column(Text("Pricing"), Text("let x = 1;", mono: true)))`, and `brand` answers `TextFamily` "Fraunces" and `MonoFamily` "Victor Mono"
- **THEN** Photon measures and paints "Pricing" in "Fraunces" and the code in "Victor Mono"
- **AND** on the web the column's element carries the class `eq-face-scope` and the atomic classes whose rules are `--eq-font-family:"Fraunces", system-ui, -apple-system, sans-serif` and `--eq-font-mono:"Victor Mono", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace`, with no element added between the column and its parent
- **AND** the computed `font-family` of "Pricing" in a browser starts with "Fraunces", and the code's starts with "Victor Mono"

#### Scenario: A component the SDK builds from roles takes the section's faces

- **WHEN** a `CodeBlock` and a `Spreadsheet` stand inside that section
- **THEN** the code rows and the gutter numbers are set in "Victor Mono", and the cells and the formula bar in "Fraunces", on every target
- **AND** no component was handed a face as an argument

#### Scenario: A theme with the faces already in effect writes nothing

- **WHEN** a `List` with its own style lays a theme over its rows with `context.Theme.With(list: …)`, whose faces are the app's
- **THEN** the lowered markup equals, byte for byte, the markup of the same rows lowered with no `Theme` around them

#### Scenario: A section that asks for the platform's face

- **WHEN** the app's theme answers `TextFamily` "Atkinson Hyperlegible Next", and a section's theme answers no `TextFamily`
- **THEN** the section's scope declares `--eq-font-family` as `system-ui, -apple-system, sans-serif`, its text is set in the platform's face on the web, and Photon paints it in the platform's face too

#### Scenario: The nearest theme wins

- **WHEN** a `Theme` naming "Fraunces" holds, as its direct child, a `Theme` naming "Newsreader" around a `Text`
- **THEN** the text is set in "Newsreader" on every target, and on the web its element carries exactly one class for each face variable

#### Scenario: Server rendering, then hydration, then a re-render

- **WHEN** the server renders a page holding that section, the browser hydrates it, and a component inside the section sets its state and is lowered again alone
- **THEN** hydration finds no subtree that diverges, and after the re-render the section's element still carries `eq-face-scope` and the same two face classes

#### Scenario: A family only a section names is declared in the page's head

- **WHEN** `brand` answers a `TextFamily` that carries its `FontFile`s, and no other text of the page names that family
- **THEN** the head of the page the server renders declares an `@font-face` for each of its files
- **AND** the same page without the section declares none of them
- **AND** in the browser, a page that reaches the section only by navigating to it declares the family before its text is measured

#### Scenario: A bridge drawn in a theme of its own is a themed subtree

- **WHEN** an escape-hatch page composes `new VisualNodeComponent(node, brand)`, and `brand` answers `MonoFamily` "Victor Mono" in an app whose code face is another
- **THEN** the bridge's root element carries `eq-face-scope` and the atomic class whose rule is `--eq-font-mono:"Victor Mono", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace`, and its code is measured and drawn in "Victor Mono"
- **AND** a `List` with a style inside the bridge, whose theme has the bridge's faces, writes no second scope
- **AND** a bridge whose theme's faces are the document's, or one with no theme of its own, writes nothing

### Requirement: A component measures in the face its text is drawn in

`ComponentContext.MeasureText` and `ComponentContext.MonoAdvance` SHALL resolve the face of the style they are handed against the theme of the context that asks, which is the nearest `Theme` above its position, or the theme of the frame it builds in, a bridge's own included, before any measurer reads it. A style that names a family SHALL keep it. The measurer SHALL then measure in the face the same text is drawn in. On Photon, that is the resolved family, and the platform's face only when no theme names one. On the web, it is the same stack the lowering writes in the scope in effect, or the document's declared stack when no scope is in effect.

#### Scenario: A code block's measurement follows the section's code face

- **WHEN** a `CodeBlock` under `new Theme(brand, …)` measures its gutter and its column advance, and `brand` answers `MonoFamily` "Victor Mono"
- **THEN** Photon's measurer is handed a style whose family is "Victor Mono"
- **AND** the web's measurer sets its canvas font with a stack that starts with "Victor Mono"
- **AND** a click on a column places the caret at that column in a browser, with the face loaded

#### Scenario: The app's own code face is measured on Photon

- **WHEN** the app's theme answers `MonoFamily` "Victor Mono", and a `CodeEditor` with no `Theme` above it measures a column on Photon
- **THEN** the measurer is handed a style whose family is "Victor Mono", the face the editor's rows are painted in, rather than a style with no family that the shell measures in the platform's face

#### Scenario: A family a measured style names is declared before it is measured

- **WHEN** a component under the section measures text in a family the section's theme ships, before any of the section's text is drawn
- **THEN** the runtime declares the family in the document first, and the page rebuilds once when the face has loaded

### Requirement: A word wider than its text is broken inside it

On every target a word wider than the text it stands in SHALL be broken inside it, on as many lines as it takes and on the
line it starts, in a plain text, a heading and a text with runs alike, and the text SHALL be as tall as the lines drawn. A
text SHALL be no wider than what holds it. A word that fits SHALL stay whole, a line limit SHALL hold, and a text that keeps
one line SHALL end in its ellipsis at the edge of its box. A link broken over lines SHALL stay one stop and be heard whole.

#### Scenario: A long word in a narrow column

- **WHEN** "Datenschutzerklärungsformularübersicht" stands in the display role in a column 342 wide, stretched or not, as a
  text, as a heading of level 2, or as a link in a sentence
- **THEN** it is drawn over more than one line, all of it inside the column, and what stands under it starts below its last
  line

#### Scenario: Before the page's script runs

- **WHEN** a page whose heading holds such a word is drawn from the server's HTML with no script, and again once it hydrated
- **THEN** the word is broken alike

#### Scenario: A short word beside a long sentence

- **WHEN** a row holds the text "Total" and a sentence longer than the row
- **THEN** "Total" is on one line

#### Scenario: A line limit

- **WHEN** a text of at most two lines starts with such a word
- **THEN** it is two lines tall and nothing of it is outside its box

### Requirement: A container is no wider than its room for a word

On every target a container that takes the width of what it holds SHALL be no wider than the room it stands in when what is
wider is a word, and the word SHALL be broken inside it. The room is a column's, a stack's, a share of a row whose own width is
given to it, a width in pixels or of the window, and for a `Positioned` the whole of its stack. A word that fits its line SHALL be
whole where a width is asked of the words: in a row, in a grid's column as wide as what it holds, in a line inside another, in a
`Stack` in each part of a row that is as wide as what it holds, and on the web in a `Positioned` with little of its stack left past
its edge or in the corner of one under a width in pixels. A container of something meant to be wider than the room, a box of a fixed
width or what a scroll view scrolls to sideways, SHALL be as wide as it, and SHALL stand where it stood. The picture of an item that is
carried, and of a layer that leaves, SHALL break the words the item breaks and no other.

#### Scenario: A container in a column that starts its children

- **WHEN** "Datenschutzerklärungsformularübersicht", in the display role, stands in a `Column`, a `Box` with padding and no
  width, a `Pressable`, or a `Stack`, centred or not, in a column 342 wide that starts its children
- **THEN** the container is no wider than 342 and the word is drawn over more than one line inside it

#### Scenario: Before the page's script runs

- **WHEN** a page with such a box is drawn from the server's HTML with no script, and again once it hydrated
- **THEN** the box stops at its column alike

#### Scenario: A layer of a fixed height

- **WHEN** a `Stack` 342 wide, centred or at its end, holds a box or a row that is 40 tall and says no width, with that word in it
- **THEN** the layer is no wider than the stack, and the word is broken inside it from its first letter

#### Scenario: A share of a row

- **WHEN** a row 342 wide holds a block of 40 and a box, a `Pressable`, a `Stack` or a row that wraps with that word, in a
  `Flexible`, or a box with it in one 280 wide, and when such a row fills a box, or a column that starts its children by its own
  alignment, or stands in a box as wide as the window less an inset
- **THEN** the word is broken inside that share

#### Scenario: A share that says the least it may be

- **WHEN** a row 342 wide holds a block of 40 and a box that fills its width, is 60 wide at least and holds a padded box with that word
- **THEN** on the web the word is broken inside that share, and nothing passes the row

#### Scenario: What stands around a child and says nothing of how it is drawn

- **WHEN** a padded box with that word stands in a `Focus`, a `FocusScope`, a `Measured` or a `Navigable`, in a column 342 wide that
  starts its children
- **THEN** the word is broken inside it

#### Scenario: Equal parts of a row as wide as what it holds

- **WHEN** a row with "OK" and "Settings", each in a `Stack` in a `Flexible`, stands in a column that starts its children, beside a text in
  another row, in a `Pressable`, in a corner of a stack, in an open panel or in a view that scrolls sideways
- **THEN** each word is on one line

#### Scenario: An open panel beside a sentence

- **WHEN** a control in a row, with a sentence beside it, opens a panel that holds that word
- **THEN** the panel is no wider than a panel may be, and the word is broken inside it

#### Scenario: A short word beside a long sentence

- **WHEN** a row, or a grid with two columns as wide as what they hold, has a padded box with "Total" beside one with a
  sentence longer than the line
- **THEN** "Total" is on one line

#### Scenario: Columns as wide as their words, with no room for them all

- **WHEN** a grid of three columns as wide as what they hold has a word of 20 letters in each and is 342 wide
- **THEN** each word is whole

#### Scenario: A line inside a line

- **WHEN** a row has a sentence longer than itself beside another row, a column or a row that wraps, and "Total" stands in it, in a
  `Flexible` too
- **THEN** "Total" is on one line

#### Scenario: A label on an icon

- **WHEN** a `Stack` as wide as the icon of 24 it holds has a `Positioned` with "Beta", or a stack 342 wide has one 300 from its
  start with "December", or one 24 wide has "99+" in its corner
- **THEN** on the web the word is on one line, and runs past the stack

#### Scenario: A mark put on an icon by its stack's alignment

- **WHEN** a `Stack` 24 wide, aligned at its top end, holds "99+" in a padded box that no `Positioned` holds
- **THEN** the word is broken at the width of the stack, on the web as on Photon

#### Scenario: A carried item

- **WHEN** an item of a sortable list, a row with "OK" and "Settings" each in a `Stack` in a `Flexible`, is carried
- **THEN** each word is on one line in the copy that follows the pointer, as in the item

#### Scenario: Something meant to be wider

- **WHEN** a box with padding of 8 holds one of a fixed width of 500 in a column 342 wide
- **THEN** it is 516 wide

#### Scenario: A box wider than its part of a line

- **WHEN** a row holds a stack 100 wide at most with a block of 200 in it, centred, after a block of 16 and a gap of 8
- **THEN** the block starts at 24, where the part does

#### Scenario: A text in markup of the app's own

- **WHEN** a text stands in an element an app writes with `HtmlElement` in a line of its own style
- **THEN** it is drawn as its words ask, as with no rule of this requirement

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

### Requirement: A type style's tracking is drawn and measured on every target

A `TypeStyle`'s `Tracking` SHALL be the space after every character of a run, in dp at the style's size, and SHALL be
drawn and measured alike on every target. The web SHALL write it as `letter-spacing` in em, and every Photon shell SHALL
hand it to its platform's text engine: CoreText on Apple as the tracking attribute, DirectWrite on Windows as the layout's
character spacing, and Android's paint as letter spacing in ems. Under the person's text size it SHALL be what
`TypeStyle.ScaledTracking` answers: in the same ratio to the size, as an em is, and unchanged for a style that grows
linearly, on Android's paint too. The measurer a layout reads SHALL measure the spacing the
shell draws. A tracked run SHALL take no optional ligature on any target, however small its tracking, as
`letter-spacing` asks in CSS, so every letter is followed by the tracking, and it SHALL keep its kerning and its
contextual alternates. A shell SHALL NOT round the tracking to a pixel, which would measure and draw two different ones.
Android 16 spaces the letters of a text and not its ends, so what is laid out by itself there, a line of plain text or a
word of a rich paragraph, is one tracking narrower, measured and drawn alike.

A negative tracking takes the room after the last letter as after every other, so the letter may be wider than what is
left for it. A shell SHALL draw it whole: its raster holds the ink past the text's right edge and says how much of it
there is (`TextRaster.PadRight`). The text SHALL stay as wide as it was measured, so nothing beside it moves, and a
field's caret stands where the text ends and not where the ink does.

#### Scenario: A tracked run on a shell

- **WHEN** a run of ten characters in a 15dp style is measured and drawn at a tracking of 0 and at a tracking of 2, on
  CoreText or on DirectWrite
- **THEN** the tracked run is 20dp wider, measured and drawn, and at a type scale of 1.2 it is 24dp wider

#### Scenario: A tracked word whose face joins its letters

- **WHEN** "office" is measured in a 140dp style at a tracking of 2.5, Material 3's Body Medium at ten times its size,
  and at one of 3.5, in a face that draws its `ffi` as one ligature
- **THEN** the six letters are drawn apart, and the second word is 6dp wider than the first

#### Scenario: A tracked word of kerned pairs

- **WHEN** "AVAVAV" is measured in a 140dp style at a tracking of 0 and of 2.5, in a face that kerns its pairs
- **THEN** the tracked word is 15dp wider, and its pairs stay kerned

#### Scenario: A tracking smaller than a pixel

- **WHEN** ten characters in a 14dp style tracked at 0.25 are measured and drawn on Android 9, at any density
- **THEN** the tracking adds 2.5dp to the measure and to the raster, where a rounded one added none and up to 5

#### Scenario: The last letter of a negatively tracked text

- **WHEN** a "k" in a 17dp style tracked at -2 is drawn on CoreText or on DirectWrite, aligned to the start or to the end
- **THEN** its ink is the ink of the same letter with no tracking, and the raster less its `PadRight` is as wide as the text

#### Scenario: A tracked text laid out in the width it measured

- **WHEN** a run tracked at 2, 0.1, -0.4 or -2 is laid out again on one line, in exactly the width it measured
- **THEN** it is the same line, with no ellipsis and in a raster of the same width

#### Scenario: The caret of a field whose last letter leans

- **WHEN** the rasters of a field's text hold ink past its right edge
- **THEN** the caret stands where it does with none, at the end of the value and in the middle of it

#### Scenario: A tracking taken away

- **WHEN** a shell hands its platform no tracking
- **THEN** the tracked run measures as the untracked one, and the test that holds the shell fails
