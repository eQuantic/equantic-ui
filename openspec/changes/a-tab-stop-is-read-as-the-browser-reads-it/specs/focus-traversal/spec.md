## MODIFIED Requirements

### Requirement: A request is applied after the write that follows it

A `RequestFocus()` SHALL take effect after the next write of the tree, so a control the same state change
removes is gone before the keyboard moves. A request made on a node that no `Focus` has shown yet SHALL be
honoured when one first shows it. Of two requests made before one write, the later SHALL win. A request SHALL NOT
scroll, as Flutter's `requestFocus` scrolls nothing: its stop takes the keyboard where it is, and only a stop that
shows a caret (a text field, a code surface, a sheet) brings it into view, as it does whenever it takes the
keyboard. A code surface and a sheet SHALL be brought into view where they type, the caret or the active cell, on
the web as on Photon, so one taller than its view does not show one of its ends while the caret is off screen. Bringing a stop into view
SHALL scroll every scroll view that holds it, the innermost first. A walk (Tab, Shift+Tab, `NextFocus`,
`PreviousFocus`) SHALL bring the stop it reaches into view.

#### Scenario: A rename field closes and the tree takes the keyboard

- **WHEN** a field inside a tree has the keyboard, and one handler removes the field and calls
  `RequestFocus()` on the node the tree's `Focus` holds
- **THEN** after the write the tree's one stop has the keyboard and the field's focus-lost callback ran
  before it, on the web as on Photon

#### Scenario: A request before the first build

- **WHEN** a component calls `RequestFocus()` on a node in its constructor, and its first build wraps a
  button in `Focus` with that node
- **THEN** the button has the keyboard after the first write

#### Scenario: Two requests

- **WHEN** a handler calls `RequestFocus()` on node A, then on node B, before any write
- **THEN** B's stop has the keyboard, and A never had it

#### Scenario: A request below the fold

- **WHEN** a scrolling page holds a button below what is shown, wrapped in `Focus` with a held node, and a handler
  calls `RequestFocus()` on that node
- **THEN** the button has the keyboard and the page has not scrolled, on the web as on Photon, and a Tab that
  reaches the same button brings it into view

#### Scenario: A code editor asked for below the fold

- **WHEN** a node around a code editor far down a scroll view is asked for the keyboard
- **THEN** the editor has the keyboard and is brought into view, on the web as on Photon, as a text field is

#### Scenario: A code editor taller than its view

- **WHEN** a code editor 1600 tall, whose caret is on a line halfway down, stands below the fold of a view 400 tall, and
  the keyboard is given to it by a request or by Tab
- **THEN** the caret's line is inside the view, on the web as on Photon

#### Scenario: A sheet taller than its view

- **WHEN** a sheet 1600 tall, whose active cell is halfway down, takes the keyboard the same way
- **THEN** the active cell is inside the view

#### Scenario: An editor that scrolls itself, in a page that scrolls

- **WHEN** a code editor in a view of its own, scrolled away from its caret, stands below the fold of a page that scrolls,
  and is asked for the keyboard
- **THEN** its view and the page's both show the caret's line

#### Scenario: A button in a strip below the fold

- **WHEN** a strip of buttons that scrolls across stands below the fold of a page that scrolls down, and Tab or Shift+Tab
  reaches a button the strip does not show
- **THEN** the strip and the page have both scrolled, and the button is on screen, on the web as on Photon

#### Scenario: A sheet scrolled away from its active cell

- **WHEN** a sheet that scrolls its own grid was scrolled thousands of points past its active cell, stands below the fold of
  a page that scrolls, and is asked for the keyboard
- **THEN** the page scrolls to the sheet, at the edge its active cell is past, and no further

#### Scenario: Two Tabs before one frame

- **WHEN** two buttons stand one after the other below the fold on Photon, and the Tabs that reach them are pressed before
  the next frame
- **THEN** the page has scrolled once to the second button, which is on screen

## ADDED Requirements

### Requirement: A Tab stop on the web is what the browser stops at

What the web realizer and the focus manager take for a Tab stop SHALL be what Tab stops at in the browser, read from an
element's tag and attributes by one rule on the server and in the runtime. A `tabindex` SHALL be read by the HTML
standard's rules for parsing integers, and one that holds no value, or a value past a 32-bit integer, SHALL leave the
element as it is without one. A disabled form control and a hidden input SHALL be no stop, whatever their `tabindex` says.
A disabled `fieldset` SHALL take the form controls in it out of the walk, but for the ones in its first `legend`.

#### Scenario: A tabindex that holds no value

- **WHEN** a `Focus` wraps a `div` whose `tabindex` is `"abc"`
- **THEN** the `Focus` is a stop of its own, on the server's markup and after hydration, as Tab passes over the `div`

#### Scenario: A disabled button with a tabindex

- **WHEN** a scroll view holds only a disabled `button` whose `tabindex` is `"0"`
- **THEN** the scroll view is a stop of its own, as the browser focuses no disabled button

#### Scenario: A disabled fieldset

- **WHEN** a disabled `fieldset` holds a button in its first `legend` and another after it, and Tab walks the page
- **THEN** the button in the `legend` has the keyboard, and the other never does
