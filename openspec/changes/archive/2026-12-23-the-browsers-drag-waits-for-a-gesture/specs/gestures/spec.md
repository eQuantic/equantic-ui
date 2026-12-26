## ADDED Requirements

### Requirement: The browser's own drag takes no press a gesture follows

On the web, while a gesture of the gesture core follows a press, or an app's recognizer competes for the pointer, the browser
SHALL NOT start its own drag of a picture, a link or selected text under it, from the press on. An element whose markup says
`draggable="true"` SHALL keep that drag, and so SHALL a field, whose selected text is moved by it. A picture or a link no
gesture follows SHALL keep it too.

#### Scenario: A card grabbed by a picture

- **WHEN** a mouse presses on a picture inside a sortable card and moves past the third card, a pixel at a time
- **THEN** in chromium and in firefox the card is carried there, and the page hears no `pointercancel`

#### Scenario: A card grabbed by a link

- **WHEN** the same is done on a link inside the card
- **THEN** the card is carried, and the link is not followed

#### Scenario: Under an app's recognizer

- **WHEN** a mouse presses on a picture under a `RawGestureDetector` whose recognizer has not decided
- **THEN** the browser's drag does not start, and once that pointer has ended it is the browser's again

#### Scenario: Selected text in a field

- **WHEN** a field stands in a sheet that a drag dismisses, and a mouse drags the text selected in it
- **THEN** the browser moves the text, and the sheet stays

#### Scenario: Markup that asks for the browser's drag

- **WHEN** the picture says `draggable="true"`
- **THEN** the browser drags it, and the card stays
