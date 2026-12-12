- **2026-12-11 · The Mac and the iPhone report where the app is, as every other target does**: `IAppLifecycle`
  resolves on macOS and iOS ([#1566](https://github.com/eQuantic/equantic-ui/issues/1566)), so a component that stops
  its clock at `Hidden` stops it under a minimized Mac window and in a phone's background. The iOS scene delegate
  reports the scene's own callbacks and only the scene that connected last may speak, as only the front activity does
  on Android; the Mac window reads the application's activation and hiding with the window's miniaturizing and
  occlusion together, says nothing before the window first appears and nothing after it closed. Measured on an iOS 27
  simulator (home: `Inactive`, `Hidden`, `Paused`; back: `Hidden`, `Inactive`, `Resumed`) and on a real Mac window
  driven by the system's own calls, which also found that the window's loop ended whenever its application was
  hidden or the window minimized, taking the process with it. The `WidgetsBindingObserver` row of the parity audit
  reads SAME. Proposed and archived through OpenSpec (`openspec/specs/app-lifecycle`).
