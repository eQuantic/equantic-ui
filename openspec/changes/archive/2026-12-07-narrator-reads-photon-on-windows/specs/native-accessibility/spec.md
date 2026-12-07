## ADDED Requirements

### Requirement: Narrator and every UI Automation client read a Photon window on Windows

The Windows shell SHALL answer the window's `WM_GETOBJECT` with a UI Automation fragment root whose fragments
are the frame's semantic nodes in reading order, one element per node for as long as the node lives, found by
the node's id, a position that comes to hold another kind of node getting a new element with a new runtime id.
Each element SHALL say its node's label as its name, whether it is enabled and keyboard-focusable, its bounds
in physical screen pixels, its description as its help text, its heading level, its live setting, a tree item's
level and place, and whether its value fails its validation. An element whose node left the tree SHALL answer
`UIA_E_ELEMENTNOTAVAILABLE`.

#### Scenario: A page read through UI Automation

- **WHEN** a UI Automation client reads the window of a page holding a heading, a button, a checkbox, a slider
  and a text field
- **THEN** it finds one element per semantic node in reading order, each named by the node's label, the
  heading a Text whose heading level is its level, and the element at the button's centre is the button

#### Scenario: An element whose node left

- **WHEN** a client holds a button's element and the next frame no longer has the button
- **THEN** the element answers `UIA_E_ELEMENTNOTAVAILABLE`

### Requirement: UI Automation hears each role in Core-AAM's words

`NativeRole` SHALL name each role's UI Automation control type, as Chromium's Windows provider names the same
ARIA role, unless the row says why not, and a role appended to the vocabulary SHALL fail the build until it is
named. No role but static text SHALL be a Text.

#### Scenario: The containers and the dialogs

- **WHEN** the Windows bridge describes a tab bar, a tab, a dialog and a grid's cell
- **THEN** their control types are Tab, TabItem, Window (with `IsDialog` true) and DataItem

#### Scenario: A header

- **WHEN** the Windows bridge describes a column header
- **THEN** its control type is HeaderItem, which UI Automation names in the reader's own language, where
  Chromium's DataItem relies on a localized type this framework does not ship

### Requirement: A node's state rides UI Automation's patterns, and acting on one runs the node

The Windows bridge SHALL offer Toggle for a check, SelectionItem for a radio's check and a pick, ExpandCollapse
for an open-or-closed node, RangeValue for a range, Value for a field's text, Grid and GridItem for a grid's
size and a cell's place, and Invoke for an activatable node no other action pattern carries. A tab SHALL carry
no Invoke, and no node SHALL carry both Toggle and Invoke. Toggling, selecting, expanding, collapsing and
invoking SHALL run the node's `Activate`, and setting a range SHALL step it once toward the value through
`Adjust`.

#### Scenario: A checkbox toggled through UI Automation

- **WHEN** a client toggles an unchecked checkbox through its Toggle pattern and the next frame draws
- **THEN** the checkbox's handler ran once and its toggle state reads On

#### Scenario: A tab

- **WHEN** a client asks a tab for its patterns
- **THEN** it has SelectionItem, whose selection is the tab's pick, and no Invoke

### Requirement: Narrator hears what changes in a Photon window

Once a client has read the tree and while one listens, the Windows bridge SHALL raise the focus-changed event on
the element of the node that took the keyboard, a property-changed event for each element whose name, value,
check, open state, pick or range changed, and a notification for each live-region announcement, with its label
and its text, processed as the most recent important one when assertive and as the most recent when polite.

#### Scenario: The keyboard moves

- **WHEN** a client has read the window and the keyboard moves to a text field
- **THEN** the focused element UI Automation reports is the field's element

### Requirement: UI Automation reads a Photon window on the window's own thread

The Windows bridge SHALL be answered on the window's thread, between two of its messages, and only where that
thread is a single-threaded apartment; the `Main` the native SDK writes SHALL declare one. A window whose thread
is not one SHALL keep UI Automation off and say so, rather than be called from UI Automation's threads while a
frame is drawn.

#### Scenario: The Main the SDK writes

- **WHEN** an app's program declares `CreateApp` and no `Main`
- **THEN** the `Main` the SDK writes is marked `[STAThread]`

## MODIFIED Requirements

### Requirement: A live region is heard on every shell

A live region whose text changes SHALL be announced by the macOS, iOS, Android and Windows shells alike, with
its urgency: macOS posts an announcement request, iOS posts the platform's announcement, Android marks the
region's node live and reports that its content changed, and Windows sets the region's live setting and raises
a UI Automation notification. A region that changes within a second of its last announcement SHALL be
announced when that second ends with its text at that time, once, however many times it changed in between,
and not at all if its text is back to what was last said.

#### Scenario: A change inside the quiet window

- **WHEN** a live region announces `B3, 1` at 0 milliseconds, says `C3, 2` at 300 and `D3, 3` at 600,
  and nothing after
- **THEN** `D3, 3` is announced on the first frame at or after 1 000 milliseconds, and `C3, 2` is never
  announced

#### Scenario: Back to what was said

- **WHEN** a live region announces `B3, 1` at 0 milliseconds, says `C3, 2` at 300 and `B3, 1` at 600
- **THEN** nothing more is announced

#### Scenario: Android

- **WHEN** a polite live region's text changes in the Android shell
- **THEN** its node is a polite live region and the shell reports a change of that node's content

#### Scenario: Windows

- **WHEN** an assertive live region's text changes in the Windows shell while a client listens
- **THEN** its element's live setting is Assertive and the shell raises a notification of its label and its
  text, processed as the most recent important one
