# Proposal

Closes #2734 and #2742, sub-issues of #2736 (the bug sweep's part eight), and #2735, a sub-issue of #307. All three change the native calls the Windows shell makes, in the same files.

## Why

On Windows a link opened while the app runs starts a second process, which hands the link to the running window and ends. It handed it over with `SendMessageW`, which returns only when the other window's procedure has answered. When the running app was stuck, the new process waited for good: no window, no error, and a click that did nothing a person could see.

When the running app did take the link, nothing brought its window to the front. With the app minimized, or behind the browser the link was clicked in, it went to the right screen where nobody was looking.

The shell also declared its native calls in two ways: most with `[LibraryImport]`, whose marshalling is written at build time, and twelve in six files with `[DllImport]`, whose marshalling is written when the app runs.

## What Changes

- **The link is handed over with a limit.** `SendMessageTimeoutW` waits five seconds, the time after which Windows itself calls a window that takes no messages hung, and gives up at once on a window Windows already calls that. The limit is one constant, `WindowsDeepLinks.HandOverLimit`, with its reason beside it.
- **When nobody took the link, the new process opens a window with it**, as its launch URL, and the log says why. The URL is not logged, since a link may carry what a sign-in answered.
- **A window takes only a link the SDK handed it.** The process marks the message with a value of the SDK's own (`WindowsDeepLinks.LinkData`), and a `WM_COPYDATA` without it is refused before anything is raised or heard. Any program may send that message, and a window that now comes to the front must not do so for any of them. A window that refuses a link is said so in the log, as one that does not answer is.
- **The running window answers when it has the link, before its app handles it.** With a limit, an app that needs longer than that for a link it took would otherwise be given up on, and opened a second time with the same link.
- **A window that takes a link comes to the front**, out of the taskbar if it was minimized, before its app hears the link. The process that brings the link allows it to: Windows gives that right to the process a person's click started, and only that one can hand it on.
- **A file dialog is owned by the app's window.** The dialogs were shown with no owner, so a link that arrived while one was open put the main window over it. Owned, a dialog stays above the window, which takes no input while it is open, and what comes to the front for a link is the dialog (`GetLastActivePopup`).
- **Every native call of the Windows shell is a `[LibraryImport]`**, with the entry point and the encoding it had, and none of the twelve set the last error. .NET's own analyzer for this, SYSLIB1054, only suggests by default. It is an error in this project, so a `[DllImport]` that comes back fails the build. `SendMessageW` is gone from the shell's bindings.

What an app's developer writes: nothing. What its person sees: a link always opens something.

## Prior art

- **Flutter** has no deep link of its own on Windows. The plugin its apps use, `app_links`, hands the link to the running window with `SendMessageTimeout` and `SMTO_ABORTIFHUNG`, and starts a new instance when that fails (`app_links/windows/app_links_plugin_c_api.cpp`). It marks the message with an id of its own in `dwData`, and its window takes no other (`app_links/windows/app_links_plugin.cpp`).
- **Chromium** does the same for its own window, with twenty seconds (`chrome/browser/win/chrome_process_finder.cc`). It then asks the person whether to end the instance that does not answer. It notes that a window that did not answer is reported as `ERROR_TIMEOUT` or as 0, and this reads both.
- **Both bring the window to the front.** `app_links` restores a minimized window and calls `SetForegroundWindow` from the process that brought the link. Chromium calls `AllowSetForegroundWindow` for the running process before it hands over, and that process raises its own window. This follows Chromium: the window knows how it was placed, and does it before its app draws an answer.
- **.NET MAUI** leaves it to the app: `AppInstance.RedirectActivationToAsync`, which its Controls sample calls, redirects to an instance the app chose and states no limit.
- **Blazor** has no process to start.

What Windows does with a message whose sender gave up decides the second half. The window manager takes it back from a thread that had not received it, and lets a window procedure that had started finish ([Raymond Chen, 2011](https://devblogs.microsoft.com/oldnewthing/20110915-00/?p=9643)). So a link given up on is opened once, provided the window answers before its app starts on it. `ReplyMessage` is that answer.

Five seconds rather than Chromium's twenty: this opens a window of its own at the end, so a wait has nothing to protect past the point where Windows itself would say the window is not responding.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `deep-links`: what a second start on Windows does with a running window that does not answer, and what that window does when it takes the link.

## Impact

- **Parts reached:** the Windows shell. eqc, the runtime, the web realizer, the other shells, the SDKs and the templates are not reached.
- **Public surface and developer surface:** nothing moves. `ForwardToRunningInstance` keeps its signature and its answer. `PhotonWindow.OnCopyData` hears only the SDK's own hand-over, where it heard any `WM_COPYDATA` with text. The file dialogs of `IFileDialogs`, the file picker, the file saver and the photo library that use them included, are modal to the app's window.
- **Principles:** 9 (the mechanism .NET already has, and an instrument that fails), 11 (one way to declare a native call). It bends none.
