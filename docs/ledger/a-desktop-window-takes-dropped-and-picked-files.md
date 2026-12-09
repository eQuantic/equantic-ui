- **2026-12-09 · A Photon window on Windows takes the files a person drops on it and chooses**: the Windows half of a
  Task under #1212 ([#1216](https://github.com/eQuantic/equantic-ui/issues/1216)). On Photon a page that took files in
  a browser took none: `IFilePicker` resolved to `null`, and a `DropTarget` drew its child behind a door `EmitVisitor`
  left open. The door is closed for every shell: each `DropTarget` is registered where it was drawn (`DropRegion`), and
  `PhotonHost` answers `DragFilesOver`, `DragFilesLeft` and `DropFiles` by the rules the browser's half keeps (every
  target under the files is over them, the innermost takes the drop, a disabled one refuses it and nothing around it
  takes it). On Windows the window registers an OLE `IDropTarget` (through `ComWrappers`, as the UI Automation bridge
  does) that hands the host the CF_HDROP paths of a drag from the file manager, and `IFilePicker` is answered by
  `DialogFilePicker` over the native open dialog, each file a `PathPickedFile` that reads its content when asked,
  typed as Windows types its extension and never exposing its path. Proved through the real `IDropTarget` with a shell
  data object, and by the desktop sample on Windows 11, where OLE took the window's target. macOS stays open on #1216.
