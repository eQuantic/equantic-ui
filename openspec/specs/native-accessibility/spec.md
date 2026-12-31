# native-accessibility Specification

## Purpose
How Photon's semantics tree reaches the platforms' screen readers: what role each node is, the
words VoiceOver on macOS and iOS and TalkBack on Android hear for it, and where its state rides,
so a component is announced on every target as the web announces it.

## Requirements

### Requirement: Every pressable role reaches the native tree as its own role

Every `PressableRole` SHALL reach the native semantics tree as a `SemanticRole` of its own, with its
state where the web puts it: a radio's check as `Checked` (the web's `aria-checked`), a tab's and an
option's selection as `Selected` (`aria-selected`), whether a button that toggles is on as
`Selected` too (`aria-pressed`) and null for one that toggles nothing, a destination's place as
`Current` (`aria-current`), and nothing for a menu item. A pressable that lends itself to the button
it holds SHALL lend it the `Selected` it states, over the button's own. A role appended to
`PressableRole` SHALL fail the build until the walk names it.

#### Scenario: A picked tab

- **WHEN** a `Pressable` with `Role = PressableRole.Tab` and `Selected = true` is laid out on Photon
- **THEN** its semantic node's role is `SemanticRole.Tab` and its `Selected` is true, where the
  node's role was `Button`

#### Scenario: A chosen radio

- **WHEN** a `Pressable` with `Role = PressableRole.Radio` and `Selected = true` is laid out
- **THEN** its role is `SemanticRole.Radio`, its `Checked` is `On`, and its `Selected` is null

#### Scenario: The current destination

- **WHEN** a `Pressable` with `Role = PressableRole.Destination` and `Selected = true` is laid out
- **THEN** its role is `SemanticRole.Destination` and its `Current` is true

#### Scenario: A button that toggles

- **WHEN** a `Pressable` of the role `Button` is laid out with `Selected` true, with it false and with none
- **THEN** its semantic node's `Selected` is true, false and null, and its `Checked` is null in all three

### Requirement: Each platform hears a pressable role in its own words

The bridges SHALL announce each pressable role with the platform's own role, AppKit's and Android's
taken from the W3C Core-AAM for the same ARIA role unless the row says why not: a radio as
`AXRadioButton` and `android.widget.RadioButton`; a tab as `AXRadioButton` with the `AXTabButton`
subrole and `android.view.View`; a menu item as `AXMenuItem` and `android.view.MenuItem`; an option
as `AXMenuItem` and `android.view.View`; a destination as `AXButton` and `android.widget.Button`. On
UIKit each SHALL carry the button trait, with the Selected trait for what is picked or current, and
for a chosen radio, whose check UIKit SHALL hear as Selected rather than as a toggle's value. No
pressable role SHALL be announced as static text on any platform.

#### Scenario: A tab on macOS

- **WHEN** the macOS bridge builds the accessibility element for a `SemanticRole.Tab` node, outside a
  running app
- **THEN** AppKit reads `AXRadioButton` as the element's role and `AXTabButton` as its subrole

#### Scenario: A radio on Android

- **WHEN** the Android bridge describes a `SemanticRole.Radio` node
- **THEN** its class name is `android.widget.RadioButton`, which TalkBack names a radio button, and
  it is checkable and checked as the radio is

#### Scenario: A chosen radio on iOS

- **WHEN** the iOS bridge describes a `SemanticRole.Radio` node whose check is `On`
- **THEN** `NativeRole` asks UIKit for the Selected trait and no value, so VoiceOver says the radio is
  selected rather than reading a "1"

### Requirement: A tab strip and a radio group are containers a reader walks into

A tab strip and a radio group SHALL reach the native semantics tree as a container of their own role,
`TabBar` and `RadioGroup`, carrying the label the author gave the group, with no value and no range,
followed by each of their tabs and radios as a stop of its own that says whether it is picked or
checked, in the order the control draws them. The container SHALL stay the control's one keyboard
stop, whose arrows still step the pick, and each tab and radio SHALL run the handler a tap runs when a
reader activates it. A slider SHALL stay one stop that carries its value.

#### Scenario: A tab strip

- **WHEN** a `Tabs` of "Overview", "Activity" and "Settings" with "Activity" picked is laid out on
  Photon
- **THEN** the tree holds a `TabBar`, then a `Tab` "Overview" not selected, a `Tab` "Activity"
  selected and a `Tab` "Settings" not selected, where it held one unnamed `Slider`

#### Scenario: A labelled radio group

- **WHEN** a `RadioGroup` labelled "Shipping" with "Express" chosen is laid out
- **THEN** the tree holds a `RadioGroup` named "Shipping", then each option as a `Radio` whose check is
  `On` for "Express" and `Off` for the others

#### Scenario: A reader activates a tab

- **WHEN** a reader activates the third tab of a strip
- **THEN** the strip's select handler runs with index 2, and the strip remains the only keyboard stop

### Requirement: A combobox's field and a dialog are announced as what they are

The pressable a listbox panel hangs from SHALL reach the native tree as a `ComboBox`, with `Expanded`
saying whether its list is open, the rule the web applies to the anchor's root. It SHALL be named by its
author's label, and by nothing without one, and what its field shows SHALL be its value, as the web reads a
select-only combobox, which is never named from its content. A menu's trigger SHALL
stay a button. An open modal layer SHALL reach the tree as a `Dialog` named by its label, or as an
`AlertDialog` when it interrupts, as the web's `role="dialog"` and `role="alertdialog"` do. An anchored
panel SHALL be a dialog only when it is one, and its stop SHALL be the panel itself, after the scrim's
dismiss button, as the web's `role="dialog"` is the panel and its scrim stands outside it. A menu's, a
listbox's or a tooltip's panel SHALL be no stop at all.

#### Scenario: A select, closed and then open

- **WHEN** a `Select` showing "Lisbon" is laid out, and its field is then activated
- **THEN** the field is a `ComboBox` with no name whose value is "Lisbon" and whose `Expanded` is false, and after the press it
  is true and is followed by the dismissing scrim and the `Option`s, with no dialog or group between
  them

#### Scenario: A destructive confirm

- **WHEN** a `Dialog` titled "Delete card?" whose confirming action is destructive is laid out
- **THEN** its layer is an `AlertDialog` named "Delete card?", followed by its title, body and actions

#### Scenario: A date picker's calendar

- **WHEN** a `DatePicker`'s calendar is opened
- **THEN** the opener stays a button, followed by the scrim's dismiss button, one `Dialog`, and the calendar's
  days

#### Scenario: A labelled combobox

- **WHEN** an anchored listbox hangs from a pressable labelled "Country" whose field shows "Brazil"
- **THEN** the field is a `ComboBox` named "Country" whose value is "Brazil", on Photon as on the web

### Requirement: Each platform hears the containers and the combobox in its own words

The bridges SHALL announce a tab bar as `AXTabGroup` and `android.widget.TabWidget`, a radio group as
`AXRadioGroup` and `android.widget.RadioGroup`, a dialog as `AXGroup` with the `AXApplicationDialog`
subrole and `android.app.Dialog`, and an alert dialog as `AXGroup` with the `AXApplicationAlertDialog`
subrole and `android.app.AlertDialog`, the W3C Core-AAM's words for the same ARIA roles. A select-only
combobox SHALL be `AXPopUpButton` and `android.widget.Spinner`, each platform's select-only drop-down, and
an editable combobox SHALL be `AXComboBox` and `android.widget.EditText`, Core-AAM's pair for a text field
with a list under it. On UIKit the containers and the editable combobox SHALL carry no trait and the
select-only combobox the button trait. The containers SHALL be neither activatable nor adjustable on any
platform, and both comboboxes SHALL be activatable.

#### Scenario: The macOS bridge reads back real components

- **WHEN** the macOS bridge builds the accessibility elements for a page holding a `Tabs`, a labelled
  `RadioGroup`, a `Select` and a destructive `Dialog`, outside a running app
- **THEN** AppKit reports an `AXTabGroup` described as "tab group" before its tabs, an `AXRadioGroup`
  named "Size" described as "radio group" before its radios, an `AXPopUpButton` described as "pop up
  button" that is not expanded, and an `AXGroup` whose subrole is `AXApplicationAlertDialog`

#### Scenario: The web and Photon agree

- **WHEN** a `Tabs`, a `RadioGroup`, a `SegmentedControl`, a `Select` closed and open, a `TimePicker`,
  an open `Menu`, an open `DatePicker` and a `Dialog` are each lowered to the DOM and laid out on
  Photon
- **THEN** the tablist, tab, radiogroup, radio, combobox, option, menuitem, dialog and alertdialog
  elements of the DOM and the matching stops of the tree are the same list of roles, names and states
  in the same order

#### Scenario: The macOS bridge reads back an editable combobox

- **WHEN** the macOS bridge builds the accessibility elements for a `TextEntry` holding "al", labelled "Go to",
  that an open listbox hangs from, outside a running app
- **THEN** AppKit reports an `AXComboBox` named "Go to", described as "combo box", whose value is "al" and which
  is expanded

### Requirement: Tables, grids, cells and headers in each platform's words

A table and a grid SHALL reach the native tree as roles of their own, and so SHALL a cell, a grid cell,
the header of a column and the header of a row, each in the words its platform uses: on macOS a table
and a grid are `AXTable` and their cells and headers `AXCell`, with the cell's row and column index
ranges set; on Android a table and a grid are `android.widget.GridView` and a cell carries its row and
column; on iOS a header carries the header trait and a grid cell the button trait, as a calendar day
does. A table, a grid and a table's cell SHALL be neither activatable nor adjustable, and a grid cell
and a header SHALL be activatable, since activating one selects it. A new role SHALL fail the build
until every platform names it. The tree stays flat in this change: a cell is not nested inside its row
or its table.

#### Scenario: A grid on macOS

- **WHEN** a grid viewport holds the cell of row 3 and column 2 and is realized in the macOS shell
- **THEN** AppKit reads an element whose role is `AXTable`, and one whose role is `AXCell` with the row
  index range starting at 3 and the column index range starting at 2

#### Scenario: Headers on iOS

- **WHEN** a grid's row 0 holds the headers of its columns and is realized in the iOS shell
- **THEN** each header's element carries the header trait

### Requirement: A reader's activation of a cell lands where a tap would

A reader's activation of a grid cell or of a header that has no handler of its own SHALL be a primary
press and release at the centre of its bounds, delivered as a tap there would be, so that the surface
under it answers as it answers a tap.

#### Scenario: A cell under a surface

- **WHEN** a reader activates a grid cell drawn inside a surface that handles the pointer
- **THEN** the surface receives a press and a release at the cell's centre, and nothing else is pressed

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

### Requirement: A mixed check on Android is announced without a state

The Android shell SHALL make a checked or unchecked check checkable, with its state, and SHALL leave a mixed
check uncheckable, so TalkBack announces it with no state rather than as off. From Android 16 the node SHALL
carry its state as `CheckedState`, a mixed check as partial.

#### Scenario: TalkBack on Android 16

- **WHEN** TalkBack focuses three checks, on, off and mixed, on the Android 16 emulator
- **THEN** it reads "checked", "not checked", and the mixed one with its name and role and no state

### Requirement: Android's nodes come from the constructors current from API 30

The Android shell SHALL create its accessibility nodes, range information and events with the constructors
Android added in API 30, and with the `Obtain` factories only below API 30.

#### Scenario: TalkBack walks the screen

- **WHEN** TalkBack's next-item key walks a screen from its first node on the Android 16 emulator
- **THEN** it reads every node in tree order with the same words as before this change

### Requirement: A text field a listbox hangs from is an editable combobox

The first `TextEntry` in tree order of an `Anchored` node's anchor, wherever it sits in the anchor, when the
panel is a `Listbox`, SHALL reach the native tree as an `EditableComboBox`, named by its label or by its placeholder without
one, whose value is the text it holds and whose `Expanded` says whether its list is open, as the web's text control
under that anchor carries `role="combobox"`. A field under a menu, or with no anchored panel, SHALL stay a
`TextField`. The field SHALL be one of the controls a merge's stop becomes, as a text field is. The option the
keyboard is on, the item row `Anchored.ActiveIndex` counts to in tree order, SHALL be
announced politely from the field each time it changes, the option marked selected having no part in it. A list
that is closed or has no active row SHALL say nothing, so the option it shows is announced again when it opens or
the keyboard comes back to it. On the host's first frame nothing SHALL be announced.

#### Scenario: The go-to field, open and closed

- **WHEN** a `TextEntry` holding "al", labelled "Go to", anchors an open listbox of three options
- **THEN** it is an `EditableComboBox` named "Go to" whose value is "al" and whose `Expanded` is true, followed by
  the three `Option`s, and with the list closed its `Expanded` is false

#### Scenario: A field beside a word, and a second field

- **WHEN** an open listbox hangs from a row holding a text "Find", a field labelled "Place" and a field labelled
  "Note"
- **THEN** "Place" is the `EditableComboBox`, the option the keyboard is on is announced from it, and "Note" is a
  `TextField`, on the web and on Photon

#### Scenario: A field under a menu, and a field alone

- **WHEN** the same field anchors a menu, or anchors nothing
- **THEN** it is a `TextField`

#### Scenario: A label merged with the field

- **WHEN** a `MergeSemantics` holds a text "Destination" and the field, its list closed
- **THEN** one `EditableComboBox` named "Destination Go to" is announced, on the web and on Photon

#### Scenario: The keyboard walks the list

- **WHEN** the active row of the field's open list moves from "Alpha" to "Beta", and later to "Gamma"
- **THEN** the host announces "Beta" and then "Gamma", politely, each from the field's node, and announced nothing
  on its first frame

#### Scenario: The list opens again

- **WHEN** the list closes and opens again with the keyboard on "Alpha", or its active row goes to none and comes
  back to "Alpha"
- **THEN** nothing is announced while it is closed or has no active row, and "Alpha" is announced when it comes back

#### Scenario: The picked option is not the active one

- **WHEN** "Alpha" is the option marked selected and the active row moves to "Gamma"
- **THEN** the host announces "Gamma"

#### Scenario: The web and Photon agree

- **WHEN** the field with its list open, and with it closed, is lowered to the DOM and laid out on Photon
- **THEN** the DOM's combobox input and options and the tree's stops are the same list of roles, names, values and
  states in the same order

### Requirement: VoiceOver walks into a Photon window on the Mac and hears where the keyboard is

The macOS bridge SHALL keep one accessibility element per semantics node for as long as the node lives, found
by the id of the node's position at every read and told what the node says now, taking away a value, a pick
or an open list the node no longer has. It SHALL release an element only when its node leaves the tree, and
SHALL give a position that holds another kind of node a new element. The content view SHALL be an `AXGroup`
element that the window lists and that its elements name as their parent. Its focused element SHALL be the
element of the node that holds the keyboard, or the view itself when none does, and the bridge SHALL post
`NSAccessibilityFocusedUIElementChangedNotification` on it when the keyboard moves, once an assistive app has
read the tree.

#### Scenario: An element an assistive app holds

- **WHEN** an assistive app reads the window's group, holds one of its elements, and reads the group again
- **THEN** the element it holds still answers, and is the element the second read lists

#### Scenario: A node that changes, leaves, or becomes another kind

- **WHEN** a field's text changes, a button leaves the tree, and a button's position comes to hold a checkbox
- **THEN** the field keeps its element, which holds the new text, the button's element is gone, and the
  checkbox has an element of its own

#### Scenario: What a node stops saying

- **WHEN** a tab that was picked, open and valued is read again with none of the three
- **THEN** its element has no value, is not selected and is not expanded

#### Scenario: The window's tree and its focus

- **WHEN** an assistive app reads the PhotonDesktop window, and a press moves the keyboard to a field
- **THEN** the window lists the content's group beside its title bar's buttons, each element names the group
  as its parent, the application's focused element was the group and is now the field's element, and an
  observer of the focused element hears the change

### Requirement: A navigable grid is read as a grid whose header row heads its columns

Photon SHALL announce a `Navigable` as a `Tree` when its role is a tree and as a `Grid` otherwise, named by its
label, as the web writes `role="tree"` or `role="grid"`, and a reader SHALL walk into it. When the grid says its
first row heads the columns, each direct child of that row SHALL be a `ColumnHeader` named by the words it holds,
and the grid's other rows SHALL be read as they are.

#### Scenario: A calendar's month

- **WHEN** a `Calendar` showing July 2026 is laid out on Photon
- **THEN** it is a `Grid` named "July 2026", followed by seven `ColumnHeader`s in the culture's day names, and then
  the month's days as `GridCell`s, with no day name read as plain text

#### Scenario: The web and Photon agree

- **WHEN** a `Calendar`, and a `DatePicker` with its calendar open, are lowered to the DOM and laid out on Photon
- **THEN** the grid, its column headers and its cells are the same roles and names on both targets

### Requirement: An anchored panel is read right after its anchor

On Photon, the stops of an open anchored panel (a menu, a select's list, an editable combobox's list, a date
picker's calendar) SHALL follow its anchor's stops, before whatever follows the anchored node on the page, as the
web lowers the panel inside the anchor's markup and as Flutter attaches an `OverlayPortal`'s child to the portal's
semantics. An anchored node the walk does not reach SHALL have its panel read after the page, as before.

#### Scenario: An open menu in the middle of a page

- **WHEN** a text "Before", a menu triggered by "More" holding "Rename" and "Delete" and open, and a text "After"
  are laid out on Photon
- **THEN** the reader hears "Before", the "More" button, the "Rename" and "Delete" menu items, then "After"

#### Scenario: A dialog panel

- **WHEN** a dismissible anchored dialog panel holding "July 2026" hangs from a "Pick" button between "Before" and
  "After", open
- **THEN** the reader hears "Before", "Pick", the "Dismiss" button, a `Dialog`, "July 2026", then "After"

#### Scenario: The web and Photon agree on an open date picker

- **WHEN** a `DatePicker` with its calendar open is lowered to the DOM and laid out on Photon
- **THEN** both read the field, the opener, the dismiss button, the dialog, the calendar and then the field's
  message line, in that order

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

The Windows bridge SHALL offer Toggle for a check and for a button that states whether it is selected,
SelectionItem for a radio's check and a pick, ExpandCollapse for an open-or-closed node, RangeValue for a range,
Value for a field's text, Grid and GridItem for a grid's size and a cell's place, and Invoke for an activatable
node no other action pattern carries. A tab SHALL carry no Invoke, and no node SHALL carry both Toggle and
Invoke. Toggling, selecting, expanding, collapsing and invoking SHALL run the node's `Activate`, and setting a
range SHALL step it once toward the value through `Adjust`.

#### Scenario: A checkbox toggled through UI Automation

- **WHEN** a client toggles an unchecked checkbox through its Toggle pattern and the next frame draws
- **THEN** the checkbox's handler ran once and its toggle state reads On

#### Scenario: A tab

- **WHEN** a client asks a tab for its patterns
- **THEN** it has SelectionItem, whose selection is the tab's pick, and no Invoke

#### Scenario: A button that toggles, through UI Automation

- **WHEN** a client asks a button whose node is selected for its patterns
- **THEN** it has Toggle, whose state reads On, and neither Invoke nor SelectionItem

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

### Requirement: A field's node says where its selection stands

`SemanticNode.Selection` SHALL hold where the selection stands in the node's `Value`, in UTF-16 code units, its two ends equal for a caret. A code surface's node SHALL carry its model's `Reading` anchor and focus, and, when that reading is only a part of the model's text or a line of the text is drawn on no row, `SemanticNode.Whole`, the model's `ReadWhole`: the whole text, the selection counted in it, and the spans of it no row draws, as the lines under a folded header. The node of the text field being edited SHALL carry the host's anchor and caret. Every other node, a text field nobody is editing included, SHALL carry none. A password field's value SHALL be one dot for each UTF-16 code unit of its text, the dots it draws, and never the text.

#### Scenario: A field the keyboard landed in

- **WHEN** a host lands on a text field holding "Ada", presses Home, and extends the selection twice with Shift and the right arrow
- **THEN** the field's node says a selection from 0 to 2, and another field on the page says none

#### Scenario: A code surface

- **WHEN** a code surface is drawn
- **THEN** its node's selection is its model's `Reading` anchor and focus

#### Scenario: A code surface longer than the lines around its caret

- **WHEN** a code surface holds 40 lines and its caret stands on line 26
- **THEN** its node's value is the lines 16 to 36, and its `Whole` is the 40 lines with the caret at the start of line 26

#### Scenario: A code surface no longer than them

- **WHEN** a code surface holds one line
- **THEN** its node carries no `Whole`, since its value is all there is

#### Scenario: A code surface with a fold

- **WHEN** a code surface of nine lines has the five under its second line folded
- **THEN** its node's `Whole` is the nine lines, with the span the five take, and folding changed nothing else in it

#### Scenario: A password field

- **WHEN** a password field holds a six-letter secret, and the keyboard lands in it and moves one character back
- **THEN** its node's value is six dots, and its selection a caret at 5

### Requirement: Narrator reads a field's caret through UI Automation's text pattern

On Windows, a text field, an editable combobox and a code field SHALL offer UI Automation's `Text` pattern.

- Its document range SHALL be the field's whole text: the node's `Whole` when it carries one, and its value otherwise. Its selection SHALL be one range where the selection stands in that text, or none when the node has none. Its value SHALL be that text too.
- Its visible range SHALL be the lines the node's value holds.
- A range SHALL expand and move by character, as a grapheme, by word, line and paragraph, at the text's line breaks, and by document.
- Selecting a range SHALL move the field's selection through the host.
- The bridge SHALL raise `TextSelectionChanged` when a field's selection changes and `TextChanged` when its text does.

#### Scenario: A client reads the caret and moves it

- **WHEN** a UI Automation client puts the keyboard on a field holding "Ada", reads its selection, moves that range one character back, grows it to the character, and selects it
- **THEN** the selection was a range of nothing at the end of the text, the grown range reads "a", and the next frame's selection reads "a"

#### Scenario: The caret moves

- **WHEN** the caret of a field a client holds moves one character and the frame draws
- **THEN** the bridge raises `TextSelectionChanged` on the field's element, and no property-changed event

#### Scenario: A client holds a span while the caret moves down long code

- **WHEN** a UI Automation client finds "line 3" and "line 30" in a code field of 40 numbered lines, and the caret moves down to line 26
- **THEN** the two ranges still read "line 3" and "line 30", each move raised `TextSelectionChanged` and neither `TextChanged` nor a property-changed event, and the visible range reads the lines 16 to 36

### Requirement: A password's field is said to be one

`SemanticNode.Obscured` SHALL be true for a text field whose `TextEntry.Obscure` is set, and false for every other node. The Windows bridge SHALL answer UI Automation's `IsPassword` true for such a node and raise a property change when it changes. The Android bridge SHALL set the node's password state. The macOS bridge SHALL give such a node's element AppKit's `AXSecureTextField` subrole, on the same element as the node changes, and take it away when the node is no longer a password's.

#### Scenario: A password field read through UI Automation

- **WHEN** a UI Automation client reads a password field holding "1234" and a name field
- **THEN** the password field's `IsPassword` is true and its document reads four dots, and the name field's `IsPassword` is false

#### Scenario: The dots are shown

- **WHEN** a password field a client holds comes to show what it holds and the frame draws
- **THEN** its element stays the same, and the bridge reports `IsPassword` changed from true to nothing and the value changed to the text

#### Scenario: A password field on Android

- **WHEN** the accessibility tree of a Photon window holding a password field is dumped on Android
- **THEN** the field is an `EditText` whose password state is true and whose text is its dots

#### Scenario: A password field read through AppKit

- **WHEN** AppKit is asked for the elements of a page holding a password field and a name field
- **THEN** the password field's element is an `AXTextField` with the `AXSecureTextField` subrole, which AppKit describes as "secure text field", and the name field's has no subrole

#### Scenario: The dots are shown on the Mac

- **WHEN** a password field comes to show what it holds and AppKit asks for the elements again
- **THEN** the field's element is the same one, and it has no subrole

### Requirement: TalkBack hears a field's caret and its edits

The Android bridge SHALL set a field's text selection from the node's selection, and SHALL mark a field a person types into, and that is not disabled, as editable. After a frame that changed the semantics tree, it SHALL report, for each such field with a selection found again by its id:

- a text-changed event when the field's whole text changed, with the text before, where the change starts, and how many code units went and came, never splitting a surrogate pair;
- a selection-changed event when the field's selection moved in that text, with its two ends and the text's length.

A field's whole text SHALL be the node's `Whole` when it carries one, and its value otherwise. The node and the events SHALL hold it all when it is no longer than 32,000 code units, a length at which the events of two keystrokes fit together in what Android carries at once whatever the script. A longer text SHALL be handed as a page of at most that many, which starts at a line where one starts near by, holds the caret away from its ends, and is the same page while the caret moves inside it. When the caret moves to another page, the bridge SHALL first report where the caret stood, counted in the new page, over a text that holds nothing at that place, and then the move.

A move over lines no row draws, as a caret's over a fold, SHALL be heard as what is drawn between its two places. The bridge SHALL first report the caret as far from where it stands now as that text is long, over a text that holds nothing at that place, and then the move, over a text that holds the drawn text between the two.

An edit of a field that does not hold the keyboard SHALL be reported only when the field's caret moved with it and stands where it ends, as a formula bar's does while a cell is typed into. After any other edit of such a field that moved its caret, the bridge SHALL report where the caret stands now over a text that holds nothing at that place, and neither the edit nor the move, so a reader that speaks what lies between two reports counts the next one from there. A field with no selection, as a sheet's surface is, SHALL have neither event.

A field a person types into SHALL say its value as its text, with its name as the hint, and SHALL carry no content description, whether or not it has a caret. Any other node that has a value SHALL say its name as the content description and its value as its state, and on an Android older than 11, which has no state, the content description SHALL say both.

#### Scenario: Typing into a field and moving its caret

- **WHEN** a person lands in a field holding "Ada", types "m", and presses the left arrow twice, while an accessibility service listens
- **THEN** the service receives a selection change to 3–3, then a text change from "Ada" starting at 3 with one code unit added and none removed, then a selection change to 4–4, then 3–3, then 2–2

#### Scenario: A code field's window slides

- **WHEN** the caret of a code field of 40 numbered lines moves down from line 1 to line 26, a line at a time, and the lines its value holds are others after each move
- **THEN** each move is one selection-changed event, counted in the 40 lines, and what lies between two of them is the line the caret left, and no text-changed event is reported

#### Scenario: An edit away from the caret

- **WHEN** a replacement changes a code field's text far from where its caret stands
- **THEN** a text-changed event says where, and how much went and came

#### Scenario: Code longer than a reader is handed

- **WHEN** the caret of a code field of several hundred thousand characters moves onto the next page of its text
- **THEN** the caret's last place is reported counted in that page, over a text that does not reach it, and then the move, so a reader that speaks what lies between two reports speaks what the caret moved over

#### Scenario: Over a fold

- **WHEN** the caret of a code field stands on the header of a folded region of 500 lines, and moves down to the line under the fold
- **THEN** what lies between the two reports is the rest of the header and the start of that line, and none of the 500 lines, and moving back up says the same

#### Scenario: Another file opened while the keyboard is elsewhere

- **WHEN** the caret of a code field stands on line 21, the field is given another text while another control holds the keyboard, and the person then goes into the field and moves the caret down a line
- **THEN** no text-changed event is reported, the caret's place is reported counted in the new text over a text that does not reach it, and what lies between that report and the next is line 21 of the new text

#### Scenario: A slider's value

- **WHEN** the accessibility tree of a Photon window holding a slider at 40% is dumped on Android
- **THEN** the slider's content description is its name, and its state description is "40%"

#### Scenario: Moving through a sheet

- **WHEN** the active cell of a sheet moves from one that holds 5 to one that holds 7, and its formula bar shows the 7
- **THEN** no text-changed event is reported, for the sheet's surface or for the formula bar

#### Scenario: An emoji replaced by another

- **WHEN** a field's text goes from "a😀b" to "a😁b"
- **THEN** the change starts at 1, and two code units go and two come

### Requirement: A screen reader on Android reads the screen as it is

The Android shell SHALL answer a screen reader's questions from the screen of the last frame drawn, whether or not a
reader was listening when it was drawn. A frame drawn while none listens SHALL NOT walk the screen's semantics.

#### Scenario: A reader turned on again

- **WHEN** a reader reads a form, stops listening, the phone is turned on its side, and a reader asks again
- **THEN** each field and button is told where it stands now

#### Scenario: Many questions between two frames

- **WHEN** a reader asks for every node of a screen, one at a time, with no frame drawn between
- **THEN** the screen's semantics are walked once
