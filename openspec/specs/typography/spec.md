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

- **WHEN** a `Text` is set in `TypeStyle.OfSize(40, Bold).WithFluidSize(34, 4.2, 54)`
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
