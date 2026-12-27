# The code surfaces and the rendered document take every part's look from the theme

Designs #2576 (slice 14 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue
of feature #2452 of epic #1035. It is the whole family's design, as #813's and #2573's are for theirs: measured
against what fidelity to the authors needs, the family is 29 points and not the plan's 8, so it is delivered in five
slices (`design.md`, "The slices"), each with a change of its own that takes over its task group and its
requirements.

## Why

`CodeBlock`, `CodeEditor`, `CodeDiff` and the seven views an editor opens have a palette (`IAppTheme.Code(kind)`)
and no slot. The census lists 97 looks they write that no theme moves
(`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/code-and-documents.baseline.txt`): the slab and its
corners, the gutter, the caret's line, every mark by how it is drawn, a panel written four times, and an inverse
slab of four fixed colours and seven tokens built from another's dark leg. `MarkdownTheme` holds 29 loose members,
26 of which the census cannot see move anything, because it draws a document of one paragraph.

So a design language cannot say its own. Read in their own files on 2026-12-27: VS Code states a colour for the
active line, for a find match and the current one, for a symbol read and one written, and a group of colours for the
suggestion list apart from its menus; Primer states a fill AND an ink for an added line, its changed words and its
number's cell; Primer's and Carbon's inline code stands on a fill with an inset and a corner. None of it can be
written here, and the last cannot be drawn at all: a run of a text has no fill and no line under it. A link in a
rendered document takes no colour from the theme on either target: it is the browser's blue on the web and the
paragraph's ink on Photon.

## What Changes

- **A slot for the code surfaces, beside the palette**: `CodeTheme`, on `IAppTheme.CodeSurfaces`. It states the
  frame, the gutter, a row at rest and the sets laid over the caret's row, an added row, a removed one, one that
  shows no line and one that stands for hidden lines; a mark by what it means; the gutter's markers; the caret's
  colour and the selection's; and a whole slot laid over where a surface is drawn inverse, inside a subtree in the
  dark mode (#1383).
- **`CodeBlock`, `CodeEditor` and `CodeDiff` take it as `style:`**, and their three `kept:` lines leave the
  customization baseline.
- **The views over the code are records of that slot** (the completion list, the go-to list, the notes, the find
  bar, the rename field), and their fields and buttons take the fields' and the buttons' slots.
- **A rendered document's every element is a part of `MarkdownTheme`**, a run inside a paragraph has a look of its
  own (`RunStyle`), and a link is drawn in the theme's link colour. The 29 loose members go.
- **A run of text states the line under it and the fill behind it** (`TextDecoration`, `TextRun.Background`), drawn
  by every realizer: the primitive inline code and a link in prose need. Proposed under #2451.

## For an app

An app that states neither slot writes nothing, and under `PhotonTheme` is drawn as it was, but for a document's
links, which take the theme's link colour. One that states a member of `MarkdownTheme` writes the part:
`new MarkdownTheme { TableHeaderFill = c }` is `new MarkdownTheme { TableHeader = new() { Background = c } }`. An
editor of the app's own that asked `CodeBlock.InkFor(inverse, theme)` reads the slot. None of the five apps
measured states a member of either, or reads what goes (searched on 2026-12-27).

## Capabilities

### Modified Capabilities

- `theme-slots`: the code surfaces' slot, its sets, marks and views; the rendered document's parts; the defaults.
- `catalog-look`: the three surfaces and the document write no look, and the census draws them whole.
- `typography`: a run's line and the fill behind it.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `CodeTheme` and its nine records, `IAppTheme.CodeSurfaces`,
  `With(codeSurfaces:)`, `RunStyle`, `MarkdownTheme`; with the primitive, `TextDecoration`, `TypeStyle.Decoration`,
  `ContentStyle.Decoration`, `PartStyle.Decoration` and three members of `TextRun`. `PhotonTheme`.
- **Components**: `CodeBlock`, `CodeEditor`, `CodeDiff`, `CodeCompletionView`, `CodeGoToView`, `CodeHoverCard`,
  `CodeSignatureCard`, `CodeNoteBuilder`, `CodeFindBar`, `CodeRenameField`, `Markdown`. The roles, the keys and
  what a screen reader hears do not change. The engine (`eQuantic.UI.Code`) does not change.
- **Realizers**: none changes for the slot: the one mark a realizer paints, the caret, already takes its colour
  from the node. The primitive is drawn by the web realizer, Photon's text layout and paint, and the email
  realizer. The TypeScript mirrors of the records and the bridge's JSON follow.
- **Material**: states neither slot, since Material 3 specifies neither, and says so.
- **Tests**: `ComponentCatalog.Overrides` gains a document, a block, an editor with each view open and a diff.
- **Public surface**: moves in `eQuantic.UI.Primitives` and `eQuantic.UI.Components`. **Developer surface outside
  C#**: does not move.
- **Principles** (`docs/PRINCIPLES.md`): 2 (a code surface as every author has it, not one app's), 5 (`Line`,
  `Word`, `Filler`, `Folded`, `Decoration`), 6, 13 (what is replaced goes, none kept) and 15. It bends none.
