## ADDED Requirements

### Requirement: The code surfaces and the rendered document write no look of their own

`CodeBlock`, `CodeEditor`, `CodeDiff`, the views an editor opens and `Markdown` SHALL read no colour of the theme,
no variant's colours, no type role, no spacing step and no shape step in their builds, and SHALL declare no colour:
each part's look is its slot's. `CodeBlock`, `CodeEditor` and `CodeDiff` SHALL take the code slot as `style`, and
`CatalogCustomizationTests`' baseline SHALL hold no line for a style of theirs.

#### Scenario: A look put back in a component

- **WHEN** `CodeBlock` fills the caret's line with `theme.Colors(Variant.Primary).Subtle` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

### Requirement: The census draws a document, a block, an editor and a diff whole

The census SHALL build a `Markdown` with every element the parser reads; a `CodeBlock` with a caption, a copy
button, a marker of each gutter kind, a decoration of each kind, an active line, a selection, a folded region and
each kind of row; a `CodeEditor` with each of its views open; and a `CodeDiff` side by side and inline. Every member
of `CodeTheme` and of `MarkdownTheme` SHALL move a cell, and the family's lines SHALL be `kept:` ones.

#### Scenario: A member the census could not see

- **WHEN** the census is run
- **THEN** no member of `MarkdownTheme` is listed as moving nothing

#### Scenario: A view that is not open

- **WHEN** the census is run with the completion list, the go-to list, a note of each kind, the find bar and the
  rename field open in turn
- **THEN** every member of `CodeTheme.Completion`, `.GoTo`, `.Note`, `.Find` and `.Rename` moves a tree
