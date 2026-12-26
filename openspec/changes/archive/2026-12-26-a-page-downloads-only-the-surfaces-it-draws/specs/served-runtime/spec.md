## ADDED Requirements

### Requirement: The core holds no surface only some pages draw

The core SHALL hold no module that finishes, against the written document, the drawing of a node kind whose lowering is
deferred: a table's viewport, a canvas that fills its room, a layout builder's room, a custom layout, a web frame's channel or
a camera preview's stream. Which modules those are SHALL be read from what each module does, never from a list of names.

#### Scenario: A page with no table

- **WHEN** the runtime's set is built and its metafile is read
- **THEN** the closure of `runtime.js` holds no module that registers a surface, `shared/table-viewports.ts` among them

#### Scenario: A page with a table

- **WHEN** a page whose code builds a `TableView` is loaded first in a browser
- **THEN** the table's module brings the viewport, which is measured, scrolled and drawn as it was when the core held it
