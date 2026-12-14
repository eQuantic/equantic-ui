## Why

Part of #1216, its Windows half, a Task under #1212 (choosing and dropping files). Slice A (#1213) realized
`IFilePicker` and the `DropTarget` node in the browser only. On Photon a page that lets a person choose or drop
files did neither: the picker resolved to `null`, and a `DropTarget` drew its child and took nothing, through a door
`EmitVisitor` left open for this issue.

## What Changes

- **The host takes dropped files (every shell's half).** `EmitVisitor` registers each `DropTarget` where it was drawn
  (`DropRegion`, as #1531 registers a `ContextTarget`), closing the door. `PhotonHost.DragFilesOver(point)`,
  `DragFilesLeft()` and `DropFiles(point, files)` answer a shell by the browser's rules (`dom/file-drop.ts`): every
  target under the files is over them, an outer one too and a disabled one as well, once each way; the innermost
  takes the drop; a disabled innermost refuses it, and no target around it takes it instead.
- **Windows takes files dropped from the file manager.** The window registers an OLE `IDropTarget`
  (`WindowsFileDrop`, its vtable through .NET's `ComWrappers` as the UI Automation bridge's are) on its
  single-threaded apartment. Only a drag that carries CF_HDROP counts; the cursor shows a copy where the host takes
  files and none elsewhere; the paths are read and handed to the host as `PickedFile`s.
- **Windows answers `IFilePicker`.** `DialogFilePicker`, in `Native.Hosting` beside `DialogFileSaver`, asks through
  the native open dialog `IFileDialogs` already drives and opens each chosen path as a `PathPickedFile`, which reads
  its content when asked and never exposes the path. Windows types a file by the `Content Type` its extension
  declares under `HKEY_CLASSES_ROOT`, as a browser on Windows does.

macOS (`NSDraggingDestination` and its `IFilePicker`) stays open on #1216, on the host and the two shared classes
this adds.

For a developer nothing is written: the page that takes files in a browser takes them in a Windows window. The
public surface of the native track (experimental) grows by the host's three members, `DialogFilePicker` and
`PathPickedFile`; the developer surface does not move.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `file-picking`: on Windows a person chooses files through the open dialog and drops them from the file manager;
  on Photon a `DropTarget` takes the files a shell hands its host.

## Impact

- `src/eQuantic.UI.Native.Components`: `DropRegion`, `EmitVisitor`, `InputSink`, `FrameRegions`, `PhotonRealizer`,
  `PhotonHost.Drop.cs`.
- `src/eQuantic.UI.Native.Hosting`: `DialogFilePicker`, `PathPickedFile`.
- `src/eQuantic.UI.Native.Shell.Windows`: `WindowsFileDrop`, `FileDropComWrappers`, `OleDragDrop`, `WindowsMimeTypes`,
  `WindowsCapabilities`, `PhotonWindow`.
- The wiki's Capabilities page, in five languages.
