## ADDED Requirements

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
