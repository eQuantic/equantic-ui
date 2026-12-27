## ADDED Requirements

### Requirement: The code surfaces have a slot beside the palette

`IAppTheme.CodeSurfaces` SHALL answer a `CodeTheme`, null by default, which `CodeBlock`, `CodeEditor` and `CodeDiff`
read after their own `style:` and before `CodeTheme.Default`. It SHALL state the frame (`Container`), the gutter,
the caption, the caret's colour and the selection's, and a row's parts (`Line`, `LineNumber`, `Word`) at rest and
in the sets laid over them, in this order: `Added` or `Removed`, `Filler` or `Folded`, then `Active`.
`IAppTheme.Code(CodeTokenKind)` SHALL answer as it did. The slot SHALL cross in the theme's JSON as every slot does.

#### Scenario: The caret's line

- **WHEN** a theme states `CodeSurfaces = new() { Active = new() { Line = new() { Background = wash },
  LineNumber = new() { Foreground = ink } } }` and an editor's caret stands on line 3
- **THEN** row 3 is on `wash` across the code and the gutter and its number is in `ink`, on the web and on Photon,
  and every other row is as `Rest` states it

#### Scenario: An instance's style

- **WHEN** a `CodeBlock` is given `style: new CodeTheme { Container = new() { Shape = ShapeScale.None } }`
- **THEN** that block's corners are square, and another block on the page is as the theme states

#### Scenario: The engine's grid follows the frame's inset

- **WHEN** a theme states `Container = new() { Padding = EdgeInsets.All(Space.S5) }` and an editor is focused with
  a selection
- **THEN** the first line starts 20dp from the frame's start and top, and the caret and the selection's bands
  stand on the glyphs, on both targets

### Requirement: A surface drawn inverse lays a slot over, in the dark mode

Where a code surface is built inverse, `CodeTheme.Inverse` SHALL be laid over the slot, and the surface SHALL be
drawn in the dark mode whatever the app is in, so that every token it draws resolves its dark leg at the person's
contrast level. No component SHALL build a token from another token's leg.

#### Scenario: A figure in a light page, at more contrast

- **WHEN** a `CodeBlock` with `Inverse = true`, a gutter marker and a decoration is drawn in a light page at
  `ContrastLevel.More`
- **THEN** the slab is `Default.Inverse`'s fill, and the palette, the marker and the decoration are each their
  token's dark leg at More, on both targets

#### Scenario: A theme's own inverse

- **WHEN** a theme states `Inverse = new() { Container = new() { Background = ColorRole.Background } }`
- **THEN** an inverse block stands on the theme's dark background

### Requirement: A mark on the code takes its look by what it means

`CodeTheme.Marks` SHALL state the look of a decoration of each kind that names no colour, and of each thing an
editor marks (a find match and the current one, a symbol read and one written, a matching bracket, a snippet's
stop, a previewed range, a definition's link, composed text, and a problem of each severity), each laid over its
kind's look. `CodeTheme.GutterMarkers` SHALL state the look of each gutter kind. A colour an app names on one
decoration SHALL win.

#### Scenario: A symbol read and a symbol written

- **WHEN** a theme states `Marks = new() { ReadOccurrence = new() { Background = a }, WriteOccurrence = new() {
  Background = b } }` and the caret is on a name that is read twice and written once
- **THEN** the two reads are washed in `a` and the write in `b`

#### Scenario: An app's own colour

- **WHEN** a block is given `new CodeDecoration(range, CodeDecorationKind.Highlight) { Color = mine }`
- **THEN** that range is washed in `mine`, whatever `Marks.Highlight` states

### Requirement: A diff's rows, divider and toolbar are part looks

`CodeDiff` SHALL draw an added row with `CodeTheme.Added`, a removed one with `.Removed`, and a row that shows no
line with `.Filler`, each stating the row's fill and ink, its number's cell, and a changed word's. `CodeTheme.Diff`
SHALL state the divider between the two sides and the toolbar's parts. `CodeDiff` SHALL declare no constant for a
look.

#### Scenario: An added line whose number is washed

- **WHEN** a theme states `Added = new() { Line = new() { Background = a }, LineNumber = new() { Background = b },
  Word = new() { Background = c } }`
- **THEN** an added row is on `a`, its number's cell on `b` and its changed words on `c`, side by side and inline

### Requirement: The views over the code are records of the code slot

`CodeTheme.Completion`, `.GoTo`, `.Note`, `.Find` and `.Rename` SHALL state the completion list, the go-to list,
the hover card, the signature card and a problem's note, the find bar and the rename field. A list's entry SHALL
have its parts at rest and a set laid over the entry the keys stand on (`Highlighted`); hover and pressed SHALL be
the row's own diffs. Each entry of text in a view SHALL be drawn by the fields' slot with the view's `Field` laid
over it, and each button by its own family's. A view's size and place SHALL be computed from the looks it is drawn
with.

#### Scenario: A list that stays aligned with the word

- **WHEN** a theme states `Completion = new() { Rest = new() { Row = new() { Padding = EdgeInsets.Symmetric(Space.S4,
  0) } } }` and a word is completed
- **THEN** the list's labels start under the first letter of the word, on both targets

#### Scenario: The find bar's field

- **WHEN** a theme states `Find = new() { Field = new InputTheme { … } }`
- **THEN** the find bar's two entries are drawn with it, and a `TextInput` beside the editor is as the theme's
  field slot states

### Requirement: A rendered document's elements are part looks, and a run has a look of its own

`MarkdownTheme` SHALL state each element of a document as one value: a heading of each level, a paragraph, a
quote, a list's marker, a table, its header, its header cell and its cell as `PartStyle`s; a strong run, a slanted
run, inline code and a link as `RunStyle`s; the rules as the divider's slot; and a fence's code and diagram as
their slots laid over the theme's. `MarkdownTheme` SHALL hold no loose member for a look, and `Markdown` SHALL
write none. A link SHALL be drawn in the look `Link` states, on every target.

#### Scenario: A link in the theme's colour

- **WHEN** a document with a link is drawn under a theme that states no `Markdown` slot
- **THEN** the link is in the theme's link colour, on the web and on Photon

#### Scenario: A strong run of a brand

- **WHEN** a theme states `Strong = new RunStyle { Weight = FontWeight.SemiBold, Foreground = ink }`
- **THEN** a run between two pairs of asterisks is semibold in `ink`, and the words around it are the paragraph's

#### Scenario: A fence in a document's own code look

- **WHEN** a document is given `style: new MarkdownTheme { Code = new CodeTheme { Container = new() { Border = b } } }`
- **THEN** its fenced code has that border, and a `CodeBlock` beside the document has the theme's

### Requirement: The defaults of the code surfaces and the document are what they draw today

`CodeTheme.Default` and `MarkdownTheme.Default` SHALL state, in roles, what the components drew before the records
existed, so that under `PhotonTheme` no pin of the variant matrix and no golden moves, but a document's link, which
takes the theme's link colour. `MaterialTheme` SHALL state neither slot.

#### Scenario: Photon's code surfaces are unchanged

- **WHEN** the variant matrix and the goldens of `CodeBlock`, `CodeEditor` and `CodeDiff` are run under
  `PhotonTheme`
- **THEN** no pin and no golden moves
