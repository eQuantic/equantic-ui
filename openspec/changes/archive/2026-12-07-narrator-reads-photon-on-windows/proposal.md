# Proposal

Closes #310, a User Story under #307 (Desktop, Track W).

## Why

The Windows shell landed (#92) with UI Automation owed. Photon draws every pixel, so Windows sees one HWND
and nothing in it: Narrator, NVDA and Inspect find a window with no content, while the same page answers
VoiceOver on macOS and iOS and TalkBack on Android through the one semantics tree (`PhotonHost.Semantics()`).
A person who reads the screen cannot use a Photon app on Windows at all.

## What Changes

- **The window answers `WM_GETOBJECT` with a UI Automation fragment root**, whose fragments are the frame's
  semantic nodes in reading order, one element per node for as long as the node lives, as the macOS bridge
  keeps them (#1111). Each element says its name, its control type, whether it is enabled and focusable, where
  it stands on the screen, its help text, and the patterns its state gives it.
- **Each role reaches UI Automation in Core-AAM's words**, the ones Chromium's and Flutter's Windows nodes
  expose for the same ARIA role: a button is a Button, a link a Hyperlink, a field an Edit, a tab a TabItem
  inside a Tab, a dialog a Window whose `IsDialog` is true, a grid a DataGrid of DataItems. `NativeRole` gains
  the column, so a role appended to the vocabulary stops the build until Windows names it too. Where the
  table departs from Core-AAM, the row says why.
- **The state rides the patterns UI Automation defines for it**: a check is Toggle, a radio's check and a
  tab's or an option's pick are SelectionItem, an open-or-closed list is ExpandCollapse, a slider's and a
  progress bar's numbers are RangeValue, a field's text is Value, a grid's size and a cell's place are Grid
  and GridItem, a pressable is Invoke. Acting on a pattern runs the same `Activate` and `Adjust` VoiceOver and
  TalkBack run.
- **The heading level, the live setting, the tree item's place and a field that fails its validation** reach
  their properties (`HeadingLevel`, `LiveSetting`, `Level`, `PositionInSet`, `SizeOfSet`,
  `IsDataValidForForm`).
- **Narrator hears what changes**: the focus moving, a check, a pick, an open list or a value changing, and
  what a live region says, which is raised as a UI Automation notification with its urgency. Nothing is
  raised before an assistive app has asked for the tree, or while none is listening.
- **The Main the SDK writes is a single-threaded apartment** (`[STAThread]`), as every Windows UI thread is:
  .NET joins a Main that says nothing to the multithreaded apartment before its first line, and UI Automation
  answers a reader on the window's own thread only in a single-threaded one.

A developer writes nothing different: the same page is read on Windows as it is on the other three shells.
`NativeRole`, a public type of the experimental native track, gains a parameter; no developer surface moves.

## Impact

- `eQuantic.UI.Native.Components`: `NativeRole` gains the UI Automation control type, and the new
  `UiaControlType` names them.
- `eQuantic.UI.Native.Shell.Windows`: the accessibility bridge (new), the window procedure and the frame loop.
- `eQuantic.UI.Native.Generators`: the generated `Main` carries `[STAThread]`.
- The macOS, iOS and Android bridges are not touched.

## Principles

- **5, the vocabulary speaks no target's language**: the UI Automation words live in the shell and in
  `NativeRole`, the table whose whole purpose is to hold each platform's words; nothing in the vocabulary
  moves.
- **6, how Flutter solves it**: Flutter's Windows embedder exposes its semantics tree through Chromium's
  `AXPlatformNodeWin`, the provider that speaks Core-AAM's words; the roles here are those words.
- **9, the mechanism .NET already has**: the providers are exposed through `ComWrappers`, .NET's own way to
  hand a managed object to COM, which keeps them trimmable and AOT-compatible, rather than an IUnknown
  written by hand.
- **14, a gap is reported**: what UI Automation can ask and this bridge cannot answer yet (setting a field's
  text, a selection's container, a table's headers) answers `UIA_E_NOTSUPPORTED` or nothing, never a guess.
