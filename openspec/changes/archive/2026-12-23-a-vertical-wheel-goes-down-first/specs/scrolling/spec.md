## MODIFIED Requirements

### Requirement: A wheel and a trackpad move a scroller on the axis they move

On Photon a trackpad's horizontal movement and a mouse's horizontal wheel SHALL reach the scroller
under the pointer on the horizontal axis, on macOS and on Windows. Shift with a vertical wheel SHALL
scroll horizontally on Windows, as the platform leaves that to the app; macOS already turns it into a
horizontal movement. A vertical wheel SHALL go to what scrolls vertically under the pointer, a scroll
view or a table, from the topmost out, and SHALL NOT move a scroller that only scrolls horizontally and
stands inside one of those or around it, at its end included. It SHALL move a horizontal scroller
sideways where nothing around it or inside it, under the pointer, has anywhere to go vertically. What
scrolls in the page behind a dialog SHALL NOT keep a strip of the dialog from moving sideways.

#### Scenario: A horizontal swipe on a Mac trackpad

- **WHEN** a trackpad swipes left over a horizontal scroll view on macOS
- **THEN** the scroll view moves right by the swipe's distance

#### Scenario: The tilt wheel on Windows

- **WHEN** a mouse wheel tilts right over a horizontal scroll view on Windows
- **THEN** the scroll view moves right

#### Scenario: Shift and the wheel on Windows

- **WHEN** the wheel moves down with Shift held over a horizontal scroll view on Windows
- **THEN** the scroll view moves right

#### Scenario: Code wider than its view

- **WHEN** a wheel moves 100 down eight times over a `CodeEditor` of 200 lines of 200 columns, in a window of 700 by 400
- **THEN** the code is at 800 down and 0 across, and a wheel past its last line moves nothing across

#### Scenario: A strip in a page

- **WHEN** a wheel moves 60 down over a horizontal scroll view in a page that scrolls
- **THEN** the page moves by 60 and the strip stays, and in a page that fits its window the strip moves by 60

#### Scenario: A column in a board

- **WHEN** a wheel goes on moving down over a column at its end, inside a board that scrolls horizontally
- **THEN** the board stays, and it moves when the wheel is over the board beside the column
