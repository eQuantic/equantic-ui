## MODIFIED Requirements

### Requirement: A modal layer gives the focus back when it closes

When a modal layer opens, the one traversal SHALL record the control that had the focus, on every target, and
SHALL move the focus into the layer unless it is inside already: to the first `Focus(autofocus: true)` of the layer
that may take it, else to the layer's first stop, else to the layer itself where it can hold the focus. In the browser
the focus SHALL enter the layer in the frame after the pass that wrote it, so the key that opened a layer never presses
the control the layer starts on. A focus that lands behind the topmost layer SHALL be brought back into it the same way.

When the layer closes, whatever closed it, the focus SHALL go back to that control. When that control
is gone, or may no longer take the focus, the focus SHALL go to the control that now stands at its place among those Tab
reaches in the layer that control stood in, or on the page when it stood in none. When the layer on top by then is another
one, the focus SHALL go into that layer, where it starts, and SHALL NOT go to the control that happens to stand at that
place in it. When the layer that control stood in is open and the window hides it, the focus SHALL go where that layer
would give it back. A control disabled while its layer is open, by the change that opened it or by a later one, SHALL get the
focus back when it may take it as the layer closes. On the web, so SHALL an element the browser focuses with no attribute
that says so, a scroller or a custom element, and one the browser refuses by then SHALL count as gone.

On every target, a layer that closes while the focus is on a control outside every layer closing in that pass SHALL
leave the focus there. Of layers that close together, the focus SHALL be given back from the lowest whose recorded
control can take it, and from the lowest of all when none can. A `RequestFocus()` made in the same change SHALL win over
the return when it lands on a stop, and SHALL leave the return standing when it lands on none. On the web, a control
inside an adaptive arm the window hides SHALL count as gone.

A layer that opens as another closes, in its place, and one that stays open over the layers that close, however many,
SHALL give the focus back where the lowest that closed would have. A layer that opens beneath another SHALL start, once it
is the one on top, as if it opened then. A layer opened again SHALL start as it started the first time. A layer
that opened with nothing focused SHALL, when it closes, leave the focus in the layer still open beneath it.

A menu's item SHALL leave the keyboard where it is when it is pressed, so a layer an item opens records
the control that had the focus before: the menu's trigger, which keeps it while the menu shows.

#### Scenario: Cancel

- **WHEN** a row's Delete opens a confirm dialog, and its Cancel closes it
- **THEN** the focus is on that row's Delete, on the web and on Photon

#### Scenario: The row the dialog deleted

- **WHEN** a row's Delete opens a confirm dialog, and its Delete removes that row and closes it
- **THEN** the focus is on the next row's Delete, on the web and on Photon

#### Scenario: The last row deleted

- **WHEN** the last row's Delete opens the dialog that removes it
- **THEN** the focus is on the Delete of the row before it

#### Scenario: A dialog over a dialog

- **WHEN** a control of a dialog opens a second dialog, which removes that control and closes
- **THEN** the focus is on the control now at its place in the first dialog, never on the page behind

#### Scenario: A row removed after the dialog closed

- **WHEN** the confirm closes first, and the row goes in a later pass, when the server answers, with the
  focus still on the row's Delete
- **THEN** the focus is on the next row's Delete; had the user moved the focus meanwhile, it stays where
  they moved it

#### Scenario: Two dialogs closing together

- **WHEN** a confirm opened from a settings dialog closes both at once
- **THEN** the focus is on the settings dialog's opener, on the web and on Photon

#### Scenario: Two dialogs opened by one change

- **WHEN** a button opens two dialogs in one change, each with a safe action that is not its first, and the upper one is
  closed, then the lower one
- **THEN** the focus is on the upper's safe action, then on the lower's, then on the button, on the web and on Photon

#### Scenario: Two dialogs closing under a third

- **WHEN** a button opens a dialog, whose second control opens another, which opens a third, and the first two close
  together before the third does
- **THEN** the focus is on the button, on the web and on Photon

#### Scenario: A dialog opened from a menu item

- **WHEN** a row's menu is opened, its Delete item chosen by a pointer or by the keyboard, and the confirm
  it opened closed with Cancel
- **THEN** the focus is on the menu's trigger, on the web and on Photon

#### Scenario: A dialog a page's render opens

- **WHEN** a page's render opens a confirm in the browser, and no later pass comes
- **THEN** the confirm is trapped and holds the focus, and its Cancel gives the focus back to the opener

#### Scenario: A hidden drawer that closes

- **WHEN** a drawer opened from the compact arm's menu is open at 1024, the user focuses a control of the wide
  arm, and the drawer closes
- **THEN** the focus stays on that control

#### Scenario: A dialog opened from a drawer the window hides

- **WHEN** a menu opens a drawer in the compact arm, a control of the drawer opens a dialog, the window widens so that the
  drawer is hidden, and the dialog closes
- **THEN** the focus is on the control now at the menu's place on the page

#### Scenario: A hidden drawer and a dialog on screen closing together

- **WHEN** a drawer opened at 700 stays open in the compact arm, the window widens to 1024, a dialog opens from
  the wide arm's second control, and one pass closes both
- **THEN** the focus is on the wide arm's second control, not at the place of the hidden menu

#### Scenario: A dialog a shortcut opens

- **WHEN** a key's shortcut opens a confirm whose Cancel is the control it starts on
- **THEN** Cancel has the focus and has not been pressed

#### Scenario: The focus moved while the layer closed

- **WHEN** a handler closes a dialog and asks for the focus on the node of another control of the page
- **THEN** that control has the focus, on the web and on Photon

#### Scenario: The next step of a wizard

- **WHEN** a button opens a dialog whose Next closes it and opens another in one change, and that one is closed
- **THEN** the focus is on the button that opened the first, on the web and on Photon

#### Scenario: A dialog with a field to type in

- **WHEN** a button opens a `Dialog` whose content is a text field with `autofocus` and whose actions hold a safe one
- **THEN** the field has the focus, on the web and on Photon

#### Scenario: A wizard's step that starts in a field

- **WHEN** the dialog a Next opens in the place of the first starts in a text field with `autofocus`, and is closed
- **THEN** the focus is on the button that opened the first, on the web and on Photon

#### Scenario: A layer kept mounted while closed

- **WHEN** an `Overlay` with a motion, closed at first, holds a `Focus(autofocus: true)` that is not its first control,
  and is opened, closed and opened again
- **THEN** it starts on that control both times, and while closed it takes no `autofocus` of the page's

#### Scenario: A layer that closes before the driver has loaded

- **WHEN** a layer of an app's own markup opens in the browser and closes before the focus manager's driver arrives
- **THEN** the focus is on what opened it, and a layer opened later gives the focus back to its own opener

#### Scenario: A dialog drawn in the flow

- **WHEN** a page shows a `Dialog` inside `InFlow`
- **THEN** nothing in it asks for the focus, and the page's own focus stays where it is

#### Scenario: A layer that replaces another before the driver has loaded

- **WHEN** a layer of an app's own markup opens in the browser and another takes its place before the focus manager's
  driver arrives, and that one closes
- **THEN** the focus is on what opened the first

#### Scenario: A button disabled while its dialog is open

- **WHEN** a button opens a dialog and is disabled by the same change, and the confirm that closes the dialog enables the
  button and adds a row above it
- **THEN** the focus is on the button, on the web and on Photon

#### Scenario: A dialog opened after a panel that stopped being modal

- **WHEN** a modal panel that opened with nothing focused is docked by a control inside it, which its own press disables,
  and a dialog opens later and closes
- **THEN** the focus does not go to the control that stands on the page at the place the disabled one had in the panel

#### Scenario: A dialog that outlives the layer its opener stood in

- **WHEN** a button opens a dialog with no other control and a panel over it, the panel is docked by its one control, which
  that press disables, a second dialog opens, and the first one closes before it
- **THEN** closing the second gives the focus back to the button, on the web and on Photon

#### Scenario: A focused scroller

- **WHEN** a shortcut opens a dialog in the browser while a scroller with no `tabindex` has the focus, and the dialog
  closes
- **THEN** the focus is on the scroller

#### Scenario: An opener that became disabled

- **WHEN** a button opens a dialog whose confirm disables that button and closes
- **THEN** the focus is on the control now at the button's place, on the web and on Photon
