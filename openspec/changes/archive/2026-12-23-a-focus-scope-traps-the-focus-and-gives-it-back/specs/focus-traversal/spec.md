## MODIFIED Requirements

### Requirement: Autofocus asks once per position

A `Focus` or `FocusScope` with `autofocus: true` SHALL ask for the keyboard once, when its position is first
built, and SHALL NOT take it when a stop inside its nearest scope already has it. Of several positions first built
together, the first in the tree's order SHALL take it, as Flutter's first `autofocus` added to the tree and the
browser's own `autofocus` do. Inside a modal layer that opens, the first such position that may take the focus SHALL be
the one the layer starts on, whatever kind of control it stands around.

#### Scenario: A search field's panel opens

- **WHEN** a panel is built with a `Focus(autofocus: true)` around its first button, and is built again
- **THEN** the button has the keyboard after the first write, and a Tab away from it is not undone by the
  second build

#### Scenario: Two fields ask for the keyboard

- **WHEN** a form is first built with two fields, each wrapped in a `Focus(autofocus: true)`
- **THEN** the first field has the keyboard after the first write

#### Scenario: A dialog starts on its second control

- **WHEN** a dialog opens with three controls, the second of them, a link, wrapped in a `Focus(autofocus: true)`
- **THEN** the link has the keyboard, on the web and on Photon

### Requirement: A page downloads the focus walk only where it needs it

The web runtime's core SHALL NOT carry the focus walk: its driver, the `FocusManager` it runs and their records. A
page that builds a `Focus`, a `FocusScope` or an `Overlay` SHALL reach them through its node's module, so the document
preloads them with the page's graph. A modal layer whose marker no module of the runtime wrote SHALL ask for them when it
opens, and until they have arrived the layer SHALL keep the focus inside itself. A page that builds none of the three and
opens no modal layer SHALL NOT download them, and its Tab SHALL be the browser's.

#### Scenario: A page with no Focus

- **WHEN** a page that builds no `Focus`, `FocusScope` or `Overlay` is loaded
- **THEN** it has fetched no module of the focus walk, and Tab walks its controls in the browser's order

#### Scenario: Its first dialog opens

- **WHEN** that page shows markup of the app's own marked as a modal dialog
- **THEN** the walk's driver is fetched, and once it has arrived Tab and Shift+Tab cycle inside the dialog

#### Scenario: A page that builds an overlay

- **WHEN** a page that builds an `Overlay` is loaded, and later opens it
- **THEN** the walk's driver was among the modules the document preloaded, and opening the dialog fetches none
