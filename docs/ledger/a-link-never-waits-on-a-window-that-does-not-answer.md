- **2026-12-22 · A link opens something even when the Windows app already open is stuck**: the process
  Windows starts for a link handed it to the running window with `SendMessageW`, which waits for the
  other window's answer for good, so a click on a link did nothing while the app was stuck. It waits five
  seconds now, not at all for a window Windows calls hung, and then opens its own window with that link.
  The running window answers before its app handles the link, so an app that is slow with one is not
  opened twice ([#2734](https://github.com/eQuantic/equantic-ui/issues/2734)). And that window comes to the
  front, out of the taskbar if it was minimized, where before it took the link behind the browser
  ([#2742](https://github.com/eQuantic/equantic-ui/issues/2742)). It does so for its own app's message alone, which
  carries a mark, since any program may send it one, and a file dialog belongs to the window now, so it stays over it.
  Every native call of the
  Windows shell is a `[LibraryImport]`, and a `[DllImport]` that comes back fails the build
  ([#2735](https://github.com/eQuantic/equantic-ui/issues/2735)). Proposed and archived through OpenSpec
  (`openspec/specs/deep-links`).
