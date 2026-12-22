## 1. The hand-over (#2734)

- [x] 1.1 `SendMessageTimeoutW` with `SMTO_ABORTIFHUNG` and `WindowsDeepLinks.HandOverLimit`. False, and a line in the log without the URL, when nobody took the link. `SendMessageW` leaves the bindings.
- [x] 1.2 `PhotonWindow` answers `WM_COPYDATA` with `ReplyMessage` once it has copied the text, before `OnCopyData`.
- [x] 1.3 `WindowsLinkHandOverTests`, on real windows: one whose thread takes no messages, and the shell's own with an app that is slow with the link.
- [ ] 1.4 Check on a Windows runner: both pass, the first fails over main's `SendMessageW`, and the second fails without the `ReplyMessage`.

## 2. One way to declare a native call (#2735)

- [x] 2.1 The twelve `[DllImport]` of `ShellOpen`, `WindowsFileDialogs`, `WindowsLinks`, `WindowsNetworkStatus`, `WindowsSecretStore` and `WindowsWorkspace` are `[LibraryImport]`, each with the entry point and the encoding it had.
- [x] 2.2 SYSLIB1054 is an error in the project.
- [x] 2.3 Check of the guard (2026-12-22): the shell's sources compile with it. With main's `ShellOpen.cs` and `WindowsWorkspace.cs` in their place the compiler refuses all four imports by name, and without the guard it accepts them and says nothing.
- [ ] 2.4 Check on a Windows runner: the shell's own tests of the six capabilities pass.

## 3. What says it

- [x] 3.1 The ledger's entry.
- [x] 3.2 equantic.tech (`../equantic-web`, `src/` on its origin/main, bb30914) says nothing of a link into a Windows app.
