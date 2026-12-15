# Proposal

Part of #1020 (D38, Passkeys on Windows). This change realizes `IPasskeys` in the Windows shell and proves it against the system's API, the round trip a person answers included. One thing stays open on the issue: the relying party id an app's options leave out. A browser takes the page's domain for it, and a desktop app would take the domain it declares, as Apple's associated domain (#1018) will.

## Why

#1017 gave a component one passkey contract, realized in the browser. A Photon app on Windows that took an `IPasskeys` received none: the shell registered no realization, so a sign-in page could not run there at all.

## What Changes

- **`WindowsPasskeys`** realizes `IPasskeys` over the platform's Web Authentication API (`webauthn.dll`). Its prompt reaches Windows Hello, a security key and a phone. `WindowsCapabilities` registers it.
- **`WebAuthn`** transcribes the header (`webauthn.h`, Windows SDK 10.0.19041, API version 2) in one place, at the structure versions that header declares:
  - the creation options at version 3, which carries the credentials to exclude;
  - the request options at version 4, which carries the credentials to allow.
- **`PasskeyJson`** reads the relying party's JSON into what the API asks, with the specification's defaults, and writes the `RegistrationResponseJSON` and `AuthenticationResponseJSON` back from what it answers.
  - The client data is written as a browser writes it, with `https://` and the relying party's id as its origin.
  - Options that name no relying party id are refused: there is no page whose domain stands in.
- **The ceremony** runs on a thread of its own with the app's window as the prompt's owner, so the window keeps drawing. A process with no window gives the prompt the window in front, since the API refuses a ceremony with no owner, and never the desktop or the shell's window, over which the API ignores a cancellation. A cancelled token answers the caller at once, as a browser's promise rejects when its signal aborts, and asks the API to end its ceremony.
- **The outcomes** keep their web meaning, read from the name the API gives its error: `NotAllowedError` is `Cancelled`, and `InvalidStateError` from a creation is `AlreadyRegistered`.

## Capabilities

### Modified Capabilities

- `device-passkeys`: Windows creates and signs with a passkey through the system's prompt.

## Impact

- **Code:** `eQuantic.UI.Native.Shell.Windows` (`Devices/Passkeys`, `WindowsCapabilities`, and four `user32` imports in `Win32`). No public API changes.
- **Docs:** the wiki's Capabilities page gains a marked "On Windows" subsection under Passkeys, in its five languages.
