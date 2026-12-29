# window-chrome Specification

## Purpose
What a Photon window draws and answers in place of the system's caption, when the app asks for a unified chrome.

## Requirements

### Requirement: A unified Windows window's caption buttons are drawn where they answer

Under `WindowChrome.Unified`, the Windows shell SHALL draw the minimize, maximize or restore, and close buttons at the end of the title strip, each 46 dp wide and 32 dp tall, at the screen's scale. The pixels of a button SHALL be the pixels it answers at, at any scale. A button SHALL light while the mouse or a pen is over it, and SHALL go out when the pointer moves on into the page.

#### Scenario: A screen at 150%

- **WHEN** the pointer is over the close button of a unified window on a screen at 100%, at 150% and at 200%
- **THEN** every pixel where the button answers is lit, and no pixel beside it

#### Scenario: A pen moves from the close button into the page

- **WHEN** a pen hovers the close button and then the page under it
- **THEN** the button is lit, and then it is not
