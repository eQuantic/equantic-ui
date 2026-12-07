# Design

## How Flutter does it

Flutter's Windows embedder hands its semantics tree to Chromium's accessibility code: each
`SemanticsNode` becomes an `AXPlatformNodeWin`, which implements the UI Automation provider interfaces and
speaks Core-AAM's words for the ARIA role the node maps to. So the words a Flutter app says on Windows are
Chromium's, and the words here are the same ones, read from `ax_platform_node_win.cc`'s
`GetUIARoleProperties` rather than remembered. Where Chromium names a role with a localized string it ships
(a column header is a DataItem whose localized type is "column header"), this framework ships no words, and
the row picks the control type UI Automation names in the reader's own language instead (a HeaderItem), the
rule `NativeRole` already follows for Android's tab.

## The tree

Flat, as the other three bridges build it (#1105 is where it nests): the window's fragment root, and under it
one fragment per semantic node in reading order. `Navigate` answers the root as every fragment's parent, the
neighbours in reading order as its siblings, and no children. The root answers no properties of its own: the
HWND's host provider (`UiaHostProviderFromHwnd`) gives the window's name and type, and UI Automation merges
the two.

**One element per node, for as long as the node lives**, found by the node's id, as the macOS bridge keeps them
(#1111). A position that comes to hold another kind of node (another role, or a heading that stops being one)
gets a new element, because UI Automation would otherwise keep reading the old control type. The runtime id
is `[UiaAppendRuntimeId, serial]`, a serial the bridge gives each element, never the node's id: the same id
under two kinds of node would be two elements with one identity. An element whose node left the tree is
disconnected (`UiaDisconnectProvider`) and answers `UIA_E_ELEMENTNOTAVAILABLE`.

**The semantics are read once per frame**, on the first query after a frame drew, not on every property get:
a reader asks a dozen properties of each of a hundred elements, and `Semantics()` walks the frame.

## COM: `ComWrappers`, not an IUnknown by hand

The shell calls COM by hand (`Com.Method(instance, slot)`), which is right for CALLING: a slot is a pointer
read. A provider is the other direction: COM holds the object, counts its references across apartments and
processes, and asks it for interfaces. .NET's `ComWrappers` does exactly that for a managed object, trimmable
and AOT-compatible, and the shell supplies only the vtables: a static `[UnmanagedCallersOnly]` function per
slot, the slot order read from the Win32 metadata (`Windows.Win32.winmd`), one class per COM type. Writing
`QueryInterface`, `AddRef` and `Release` by hand, with a `GCHandle` per object, is the mechanism .NET already
has, done again.

Every provider is created with `ProviderOptions_ServerSideProvider | ProviderOptions_UseComThreading`, so UI
Automation calls it on the window's thread, between two of its messages. The host is not thread-safe, and this
is what makes it safe to read: no lock, and no call arrives while a frame is being drawn.

That holds only on a single-threaded apartment, and the window's thread was not one: .NET joins a `Main` that
declares no apartment to the multithreaded one before its first line, so `Com.EnsureInitialized`'s request
for a single-threaded apartment met `RPC_E_CHANGED_MODE`, which it tolerates, and UI Automation would have
called the providers from its own threads. The `Main` the SDK writes now says `[STAThread]`, as WinForms' and
WPF's do; every platform but Windows ignores it. A window whose thread is still multithreaded (a test, a host
that opened the window itself) keeps UI Automation off and says so, rather than race the frame.

## The patterns

Decided from the node, by rules that run on any OS (the tests read them on Linux), following Chromium and
the Accessibility Insights rules it cites:

| Pattern | When | Acting on it |
|---|---|---|
| Toggle | a checkbox or a switch with a check | `Activate` |
| SelectionItem | a radio with a check; a tab, an option, a tree item, a grid's cell or a header with a pick | `Select` activates an unpicked one |
| ExpandCollapse | a node that is open or closed | `Expand` activates a closed one, `Collapse` an open one |
| Invoke | an activatable node that no pattern above carries, and that is not a field | `Activate` |
| Value | a field, a combobox, or a node with a value and no range or check | read-only: setting text is not offered yet |
| RangeValue | a node with a range | `SetValue` steps once toward the value, through `Adjust`; the step is the Adjustable's own, so `SmallChange` and `LargeChange` are NaN, as UI Automation allows |
| Grid | a table or a grid with an extent | `GetItem` finds the cell the frame built at that place, or nothing |
| GridItem | a cell or a header with a place, after a table or a grid | its containing grid is the nearest table or grid before it in reading order |

A tab carries no Invoke (UI Automation's TabItem never does), and nothing carries both Toggle and Invoke.
Not offered, and answered `UIA_E_NOTSUPPORTED` or nothing: setting a field's text, a selection's container, a
table's headers (Table and TableItem), and the Window pattern of a dialog.

## Events

Raised only once an assistive app has asked for the tree, and while `UiaClientsAreListening` says one
listens, so a person with no assistive app pays nothing:

- **Focus.** After a frame, when the host's `FocusedId` moved: `UIA_AutomationFocusChangedEventId` on the
  element of the node that holds the keyboard.
- **State.** After a frame, for each element an app has been handed: a name, a value, a check, an open list, a
  pick or a range that changed raises `UiaRaisePropertyChangedEvent` with the old and the new value, which is
  how Narrator says "checked" after a Space.
- **Live regions.** The region's element carries `LiveSetting` (polite or assertive), and what it says is
  raised as `UiaRaiseNotificationEvent`, the label and the text joined as the macOS bridge joins them, with
  `NotificationProcessing_ImportantMostRecent` for an assertive region and `NotificationProcessing_MostRecent`
  for a polite one. Not `UIA_LiveRegionChangedEventId`: Narrator reads the raising element's name on it, and a
  region's element is named by its label, with its words in nodes that are its neighbours in a flat tree, so
  the event would say "Upload status" where the notification says "Upload status: Upload complete". The
  notification is what Narrator and NVDA speak since Windows 10 1709.

## Coordinates

A node's bounds are client dp. UI Automation speaks physical screen pixels (the process is per-monitor-v2
aware): the bridge multiplies by the window's scale and adds the client area's screen origin
(`ClientToScreen`), read at each query because the window moves. `ElementProviderFromPoint` inverts the same
transform and answers the smallest node that contains the point, the last in reading order among equals, which
is the one drawn on top. The tree holds scrolled-out nodes on purpose (linear reading reaches below the fold), and
a node carries no word of what covers it, so a scrolled-out row whose bounds lie under a bar drawn over the list
can answer for the bar: Android's explore-by-touch reads the same bounds the same way. Telling them apart needs
the host to say which node the pointer would reach at a point, for both bridges, and is a change of its own.

## Proof

- On any OS: the `NativeRole` column, the pattern rules, the property values and the coordinates, read
  through the same code the COM layer calls.
- On Windows (`WindowsFact`, CI's `test (windows-latest, rest)`): a UI Automation CLIENT
  (`CUIAutomation`) on another thread reads a real window whose `WM_GETOBJECT` the bridge answers, over a page
  laid out by a real host: each element's name, control type and patterns, a toggle through the Toggle pattern
  that the next frame reports, the element at a point, and the focused element.
- By hand on a Windows machine: Narrator and Inspect over the wallet sample's desktop head.
