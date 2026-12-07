- **2026-12-07 · Narrator reads a Photon window on Windows, through UI Automation over the one semantics tree**: a
  User Story under #307 ([#310](https://github.com/eQuantic/equantic-ui/issues/310)). The Windows shell landed with
  the semantics tree built and nothing on Windows reading it. The window now answers `WM_GETOBJECT` with a fragment
  root whose children are the tree's nodes, one element per node kept by its id, with a control type pinned beside
  AppKit's, UIKit's and Android's words in `NativeRole` (`UiaControlType`, the words Chromium's Windows provider
  gives the same roles) and the patterns its state gives it: a check is Toggle and never Invoke beside it, a radio and
  a pick are SelectionItem, a tab carries no Invoke, a field is Value, a slider RangeValue, a disclosure
  ExpandCollapse and a table's cell a GridItem, so a reader is never handed two ways to press one thing. Focus moves,
  each pattern's new state and the live regions (`UiaRaiseNotificationEvent`, assertive as the most important) are
  raised after the frame that changed them, and only once a reader has asked and still listens; a position that comes
  to hold another kind of node is another element, as on the Mac. The providers are .NET's own `ComWrappers` over
  vtables laid in the Win32 metadata's order, answering on the window's thread so a reader never races a frame. That
  thread had never been a single-threaded apartment: .NET puts a `Main` that declares none in the multithreaded one,
  so the shell's own request for one was refused, and UI Automation would have stayed off in every real app. The
  `Main` the native SDK writes now says `[STAThread]`, as WinForms' and WPF's do, and a window whose thread is still
  not one says UI Automation is off rather than answer from another thread. `PhotonHost.LandOn` focuses a stop
  without pressing it, which `SetFocus` needs. The pattern and property rules are tested on every OS, each against
  its most plausible wrong rule; `UiaClientTests` asks UI Automation itself, on Windows, what it reads in a real
  window. Narrator heard by a person on the wallet sample's desktop head is still owed. Proposed and archived through
  OpenSpec (`openspec/specs/native-accessibility`).
