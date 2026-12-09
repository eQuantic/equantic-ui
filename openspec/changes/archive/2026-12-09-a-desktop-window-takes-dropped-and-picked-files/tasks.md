## 1. The host

- [x] 1.1 `DropRegion`, registered by `EmitVisitor` for each `DropTarget`, kept by `FrameRegions` and handed to the
  frame; `PhotonHost.DragFilesOver`, `DragFilesLeft` and `DropFiles`.
- [x] 1.2 Check: `DropTargetHostTests` — a drop on a target, nowhere, on nested targets, over once each way, a drop
  ending every over, a disabled inner target, an empty drop.

## 2. Windows

- [x] 2.1 `OleDragDrop` (the OLE calls, CF_HDROP), `WindowsFileDrop` and `FileDropComWrappers` (the `IDropTarget`
  vtable), registered by `PhotonWindow` on its single-threaded apartment and revoked when the window is destroyed.
- [x] 2.2 `DialogFilePicker` and `PathPickedFile` in `Native.Hosting`; `WindowsMimeTypes`; `IFilePicker` registered
  by `WindowsCapabilities`.
- [x] 2.3 Check: `WindowsFileDropTests` through the real `IDropTarget` with a shell data object carrying CF_HDROP,
  and the picker over a temporary folder; the desktop sample run on Windows 11, where OLE took the window's target.

## 3. Records

- [x] 3.1 The wiki's Capabilities page in five languages (the `IFilePicker` row of the shells' table, the scope
  note); the ledger entry; #1216 keeps its macOS half.
- [x] 3.2 Check: the shell and wiki guards, `check-openspec.sh`.
