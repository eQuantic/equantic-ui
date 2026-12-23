## 1. The hand-over (#2734)

- [x] 1.1 `SendMessageTimeoutW` with `SMTO_ABORTIFHUNG` and `WindowsDeepLinks.HandOverLimit`. False, and a line in the log without the URL, when nobody took the link. `SendMessageW` leaves the bindings.
- [x] 1.2 `PhotonWindow` answers `WM_COPYDATA` with `ReplyMessage` once it has copied the text, before `OnCopyData`.
- [x] 1.3 `WindowsLinkHandOverTests`, on real windows: one whose thread takes no messages, and the shell's own with an app that is slow with the link.
- [x] 1.4 Check on a Windows runner (run 51169369473, 2026-12-22): both pass. Over main's `SendMessageW` the first fails, after waiting 8 seconds and being let go by the test. Without the `ReplyMessage` the second fails: the process that has the link takes the running app for one that does not answer.

## 2. The window comes to the front (#2742)

- [x] 2.1 The process that has the link calls `AllowSetForegroundWindow` for the window's own before it hands it over. The window restores itself when it is minimized and calls `SetForegroundWindow`, after its answer and before `OnCopyData`.
- [x] 2.2 `WindowsLinkHandOverTests` minimizes a real window, hands it a link and reads, where the app hears it, that the window is restored and in front.
- [x] 2.3 Check on a Windows runner (same run): it passes, and fails without the restore and over main's window. Without the front it passes, since Windows brings a window it restores to the front; 2.4 is what holds that part.
- [x] 2.4 Check on a Windows runner with the PhotonDesktop sample, two real processes and a real click (same run): minimized, behind another window, and maximized then minimized, the window ends in front, and maximized in the last. Without the front, and without the permission the second process gives, it stays behind the other window. Over main it stays in the taskbar. With the app stuck the second process opens a window of its own after 5.8 seconds, and over main it had opened none after 25.

## 3. One way to declare a native call (#2735)

- [x] 3.1 The twelve `[DllImport]` of `ShellOpen`, `WindowsFileDialogs`, `WindowsLinks`, `WindowsNetworkStatus`, `WindowsSecretStore` and `WindowsWorkspace` are `[LibraryImport]`, each with the entry point and the encoding it had.
- [x] 3.2 SYSLIB1054 is an error in the project.
- [x] 3.3 Check of the guard (2026-12-22): the shell's sources compile with it. With main's `ShellOpen.cs` and `WindowsWorkspace.cs` in their place the compiler refuses all four imports by name, and without the guard it accepts them and says nothing.
- [x] 3.4 Check on a Windows runner (same run): the shell's own tests pass, 127 of them. They call four of the twelve functions, the three of the secret store and the one that asks who opens a scheme.
- [x] 3.5 `WindowsNativeImportsTests` binds every function the shell declares, called by a test or not. On a Windows runner (run 51239569983, 2026-12-23) it passes, and with `AssocQueryStringW` left without its `W` it fails and names `shlwapi.dll AssocQueryString`.

## 4. What says it

- [x] 4.1 The ledger's entry.
- [x] 4.2 equantic.tech (`../equantic-web`, `src/` on its origin/main, bb30914) says nothing of a link into a Windows app.
