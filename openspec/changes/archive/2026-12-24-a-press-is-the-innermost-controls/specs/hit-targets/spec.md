## ADDED Requirements

### Requirement: A press is the innermost control's under it

A press SHALL be that of the innermost control under it, on the web and on Photon, and no control around that one SHALL
run or be followed. A control is what takes a press of its own: an enabled `Pressable` with an `OnPressed`, a `Link` or a run
of text that links, a field, a code surface, a sheet surface and an input shape of a drawing that is a control. It SHALL
hold for a pointer, a tap, a key on the focused control and a reader's activation. A control that takes no press, disabled or
with nothing to run, SHALL leave it to the innermost control it stands in. A pressable whose content is one control is that
control, and both run (`screen-reader-parity`); one whose content is one `Link`, through whatever holds nothing else, SHALL
run when that link is followed, before the navigation, unless it is disabled. A run of text that links SHALL be followed
alone. What a panel hangs from is more than one thing, whether the panel is open or not, so a menu's trigger SHALL be pressed
alone. What is drawn behind a control SHALL have no part in its press. The pointer's shape over a control that takes no
press SHALL be that of the control that takes it there. A link or a field drawn in front of a control that is not around it, a
dialog's over the scrim that closes the dialog, SHALL take its own press and that control none. In a browser an element an app
writes by hand SHALL hear every click, as the DOM sends it, and a box the browser ticks, or a field that opens a chooser, SHALL
keep what the browser does with it, though a link holds it.

#### Scenario: A button at the end of a row

- **WHEN** a pressable row holds a text and a button, and the button is pressed, and then the text
- **THEN** the button runs alone, and then the row alone, on both targets

#### Scenario: A link in a card

- **WHEN** a pressable card holds a text and a link, and the link is pressed
- **THEN** the link is followed and the card does not run, on both targets

#### Scenario: A pressable around one link

- **WHEN** a pressable that closes a menu holds one link and nothing else, and the link is pressed or tapped, or either of
  the two is activated by Enter or by a reader
- **THEN** the pressable runs and the link is followed, on both targets, and nothing around the two runs

#### Scenario: A sentence that is all a link

- **WHEN** a pressable holds a text whose one run links, and the run is pressed
- **THEN** the link is followed and the pressable does not run, on both targets

#### Scenario: A button in a link

- **WHEN** a link holds a text and a button, and the button is pressed, and then the text
- **THEN** the button runs and the page stays, and then the link is followed, on both targets

#### Scenario: A field in a link or in a card

- **WHEN** a link or a pressable card holds a text and a field, and the field is pressed
- **THEN** the field has the caret, and nothing is followed or run, on both targets

#### Scenario: A disabled button in a link

- **WHEN** a link holds a text and a button that is disabled or has nothing to run, and the button is pressed
- **THEN** the link is followed, on both targets, as the row around such a button runs

#### Scenario: A disabled button over a link it is not in

- **WHEN** a disabled button is drawn over a link by a stack that holds both, and is pressed on Photon
- **THEN** nothing is followed

#### Scenario: The scrim of a dialog in a row

- **WHEN** a dialog or a bottom sheet that a press on its scrim closes is declared in a pressable row, a link or a column, and
  its scrim is pressed
- **THEN** it is told to close, and nothing is run or followed around it, on both targets

#### Scenario: A menu that is all a pressable holds

- **WHEN** a pressable holds a menu and nothing else, and the menu's trigger is pressed
- **THEN** the menu opens and the pressable does not run, on both targets

#### Scenario: A link in a dialog

- **WHEN** a dialog that a press on its scrim closes holds a link and a field, and the field is pressed, and then the link
- **THEN** the field has the caret, and then the link is followed, and the dialog is never told to close, on both targets

#### Scenario: A row over a page's field

- **WHEN** a pressable row that holds a text and a link is drawn over a field of the page, and the link is pressed, and then
  the text
- **THEN** the link is followed, and then the row runs, on both targets, and the field never has the caret

#### Scenario: A panel open in a link

- **WHEN** a link holds a text and an anchored panel that is open, and the panel is pressed, and then the text
- **THEN** nothing is followed, and then the link is, on both targets
