## MODIFIED Requirements

### Requirement: One traversal decides Tab, Shift+Tab, NextFocus and PreviousFocus

Tab, Shift+Tab, `NextFocus()` and `PreviousFocus()` SHALL move the keyboard by one rule on both targets: the
traversable stops of the innermost focus scope around the focused stop, in each target's tree order (Photon's
paint order, the web's document order), entering at the first stop going forward and at the last going back
when no stop of the scope has the keyboard. Past a scope's last stop (or before its first) its edge behaviour
SHALL decide: `ClosedLoop` wraps inside it, `Stop` leaves the keyboard where it is, `ParentScope` goes on in
the enclosing scope from the scope's place. At the outermost scope Photon SHALL wrap, and the web SHALL let
the browser take the keyboard out of the page. On the web, a Tab with nothing focused and no modal layer up SHALL
go from the browser's own starting point, in document order, never landing on a stop the walk skips. A Tab a focused control consumed (a code editor's indent)
SHALL NOT move the keyboard. On the web, content the manager does not own (an `HtmlElement`'s native
focusables, an `iframe`, a native form control) SHALL stay reachable by Tab in the browser's order, a box that
scrolls SHALL be a stop where the browser's own Tab makes it one, and Tab SHALL enter an `iframe` as the browser's
own does, whatever the walk skips before it.

#### Scenario: NextFocus and Tab agree

- **WHEN** a page holds buttons A, B and C, A has the keyboard, and a handler calls `NextFocus()` on A's node
- **THEN** B has the keyboard, the stop a Tab from A reaches, on the web as on Photon

#### Scenario: The first Tab on the web goes from where the person is

- **WHEN** nothing has the keyboard and no modal layer is up, a person clicks a paragraph in the middle of a page
  whose next control after it skips traversal, and presses Tab
- **THEN** the control the walk would land on after that paragraph has the keyboard: not the page's first control,
  and not the skipped one

#### Scenario: A walk asked before the one before it lands

- **WHEN** a page holds buttons A, B, C and D, A has the keyboard, and `NextFocus()` is called three times before
  the write that follows the first (three arrows pressed faster than the page draws)
- **THEN** D has the keyboard, where three Tabs from A land: each walk goes on from where the one before it lands,
  as Flutter's does, whose `primaryFocus` already holds the requested node by the next key; and the same backwards
  for `PreviousFocus()`

#### Scenario: A closed-loop scope

- **WHEN** a `FocusScope` (by default `ClosedLoop`) holds buttons B and C between buttons A and D, and Tab is
  pressed from C
- **THEN** B has the keyboard, and D is not reached

#### Scenario: A parent-scope edge

- **WHEN** the same scope says `ParentScope`, and Tab is pressed from C
- **THEN** D has the keyboard, and Shift+Tab from B gives it to A

#### Scenario: A stop edge

- **WHEN** the same scope says `Stop`, and Tab is pressed from C
- **THEN** C keeps the keyboard

#### Scenario: The page's last control

- **WHEN** no scope is declared and Tab is pressed from the page's last control
- **THEN** on Photon the page's first control has the keyboard, and on the web the browser's own Tab takes
  the keyboard out of the page

#### Scenario: Content the manager does not own

- **WHEN** a web page holds a button A, then an `HtmlElement` whose raw markup holds an `input` and a link,
  then an `iframe`, then a native `select`, then a button B, and Tab is pressed from A repeatedly
- **THEN** the keyboard reaches the `input`, the link, the `iframe`'s content, the `select` and B in that
  order, the order the browser's own Tab takes over the same page

#### Scenario: A node that skips traversal

- **WHEN** B is wrapped in `Focus` with `skipTraversal: true`, and Tab is pressed from A
- **THEN** C has the keyboard, and `RequestFocus()` on B's node still gives B the keyboard

#### Scenario: A node that may not take the keyboard

- **WHEN** B is wrapped in `Focus` with `canRequestFocus: false`
- **THEN** Tab from A gives C the keyboard, and `RequestFocus()` on B's node moves nothing

#### Scenario: A box that scrolls, in Firefox

- **WHEN** a page in Firefox holds a button A, a `ScrollView` with more than it shows around a button B, and Tab is
  pressed from A twice
- **THEN** the `ScrollView` has the keyboard after the first, so the arrow keys scroll it, and B after the second

#### Scenario: A box that scrolls, in Chromium

- **WHEN** the same page is open in Chromium, and then one whose `ScrollView` holds only a control with
  `tabindex="-1"`
- **THEN** Tab from A gives B the keyboard on the first page, and the `ScrollView` on the second

#### Scenario: One box that scrolls inside another, in Chromium

- **WHEN** a `ScrollView` with more than it shows holds another with more than it shows and no control, and Tab enters
- **THEN** the inner one has the keyboard, and the outer one is no stop

#### Scenario: A frame past a control the walk skips

- **WHEN** a control that skips traversal stands between a button A and an `iframe`, a person has pressed the frame's
  second control, and Tab is pressed from A
- **THEN** the frame's first control has the keyboard, after the frame's page where the browser stops at it, and the
  control between them was never reached

#### Scenario: A frame a stylesheet hides

- **WHEN** an app's stylesheet hides the `iframe` between a button A and a button B, a control that skips traversal
  stands on each side of it, and Tab is pressed from A
- **THEN** B has the keyboard, and neither control was reached on the way

#### Scenario: A frame a stylesheet hides, last in a closed loop

- **WHEN** a `FocusScope` whose edge is `ClosedLoop` ends with a control that skips traversal and an `iframe` an app's
  stylesheet hides, and Tab is pressed from its last button
- **THEN** the scope's first control has the keyboard, and nothing past the scope was reached

#### Scenario: A skipped control alone in a box that scrolls, at the page's edge

- **WHEN** the page's last stop has the keyboard in Chromium, a `ScrollView` after it holds one button that skips
  traversal, and Tab is pressed
- **THEN** the keyboard leaves the page, and neither the button nor the `ScrollView` has it on the way
