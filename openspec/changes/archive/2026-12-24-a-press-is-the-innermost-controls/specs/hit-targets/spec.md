## ADDED Requirements

### Requirement: A press is the innermost control's under it

A press SHALL be that of the innermost control under it, on the web and on Photon, and no control around that one SHALL
run or be followed. A control is what takes a press of its own: an enabled `Pressable` with an `OnPressed`, a `Link` or a run
of text that links, a field, a code surface, a sheet surface and an input shape of a drawing that is a control. It SHALL
hold for a pointer, a tap, a key on the focused control and a reader's activation. A control that takes no press, disabled or
with nothing to run, SHALL leave it to the innermost control it stands in. A pressable whose content is one control is that
control, and both run (`screen-reader-parity`); one whose content is one `Link`, through the boxes, the components and the
pressables that only hold it, SHALL run when that link is followed, before the navigation, unless it is disabled. A run of
text that links SHALL be followed alone. In a browser an element an app writes by hand SHALL hear every click, as the DOM
sends it.

#### Scenario: A button at the end of a row

- **WHEN** a pressable row holds a text and a button, and the button is pressed, and then the text
- **THEN** the button runs alone, and then the row alone, on both targets

#### Scenario: A link in a card

- **WHEN** a pressable card holds a text and a link, and the link is pressed
- **THEN** the link is followed and the card does not run, on both targets

#### Scenario: A pressable around one link

- **WHEN** a pressable that closes a menu holds one link and nothing else, and the link is pressed, tapped, or activated by
  Enter or by a reader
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
