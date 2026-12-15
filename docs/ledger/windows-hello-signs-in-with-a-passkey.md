- **2026-12-14 · A Photon app on Windows creates and signs with a passkey**: `WindowsPasskeys` realizes `IPasskeys`
  over `webauthn.dll`, with its header transcribed in one place, and the relying party's JSON is read and written as a
  browser does, its origin `https://` and the relying party's id. Calls against the real API show it available,
  refusing bad options before any prompt, and cancelling an open prompt through the token. A cancelled token answers
  the caller at once, because a suite once waited eight hours on a cancellation the system logged and never ended,
  and the prompt is never owned by the desktop or the shell's window, over which the cancellation is ignored. A
  shifted structure crashes the call, so the passing tests hold the header's layout. A person created a passkey at Windows Hello and
  signed with it, and the signature verified with the key the creation returned. The relying party id an app's
  options leave out stays on [#1020](https://github.com/eQuantic/equantic-ui/issues/1020). Proposed and archived through OpenSpec
  (`openspec/specs/device-passkeys`).
