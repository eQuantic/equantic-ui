## ADDED Requirements

### Requirement: Windows creates and signs with a passkey through the system's prompt

On Windows, `IPasskeys` SHALL run each ceremony through the platform's Web Authentication API, on a thread of its own, with the app's window as the owner of the system's prompt. A process with no window of its own SHALL lend the prompt the window in front, and never the desktop or the shell's window, over which the API ignores a cancellation and its prompt stays on the screen; with no other window the API refuses the ceremony. It SHALL read the relying party's JSON with the specification's defaults, and SHALL answer the same JSON a browser answers, writing the client data with `https://` and the relying party's id as its origin.

- Options that name no relying party id, and options that are not the relying party's JSON, SHALL end `Failed` without a prompt.
- A token already cancelled SHALL end `Cancelled` without a prompt, and a token cancelled while the prompt is open SHALL answer `Cancelled` at once, as a browser's promise rejects when its signal aborts, and SHALL ask the API to end the ceremony: a system that does not end it SHALL leave only the ceremony's own thread waiting, never the caller.
- The API's `NotAllowedError` SHALL be `Cancelled`, and its `InvalidStateError` from a creation SHALL be `AlreadyRegistered`.

#### Scenario: A creation cancelled while its prompt is open

- **WHEN** a Photon app on Windows creates a passkey and the token is cancelled three seconds later, its prompt open
- **THEN** the answer is `Cancelled`, and it came after the cancellation, not before

#### Scenario: A system that does not end the ceremony it was asked to cancel

- **WHEN** the token is cancelled and the system's call does not return
- **THEN** the caller's answer is `Cancelled` all the same, and only the ceremony's thread still waits for the system

#### Scenario: Options with no relying party id

- **WHEN** a sign-in's options carry a challenge and no `rpId`
- **THEN** the answer is `Failed` and nothing is asked of the person
