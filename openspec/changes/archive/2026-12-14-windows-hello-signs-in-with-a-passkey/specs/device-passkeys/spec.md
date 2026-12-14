## ADDED Requirements

### Requirement: Windows creates and signs with a passkey through the system's prompt

On Windows, `IPasskeys` SHALL run each ceremony through the platform's Web Authentication API, on a thread of its own, with the app's window as the owner of the system's prompt. It SHALL read the relying party's JSON with the specification's defaults, and SHALL answer the same JSON a browser answers, writing the client data with `https://` and the relying party's id as its origin.

- Options that name no relying party id, and options that are not the relying party's JSON, SHALL end `Failed` without a prompt.
- A token already cancelled SHALL end `Cancelled` without a prompt, and a token cancelled while the prompt is open SHALL cancel the ceremony, which ends `Cancelled`.
- The API's `NotAllowedError` SHALL be `Cancelled`, and its `InvalidStateError` from a creation SHALL be `AlreadyRegistered`.

#### Scenario: A creation cancelled while its prompt is open

- **WHEN** a Photon app on Windows creates a passkey and the token is cancelled three seconds later, its prompt open
- **THEN** the answer is `Cancelled`, and it came after the cancellation, not before

#### Scenario: Options with no relying party id

- **WHEN** a sign-in's options carry a challenge and no `rpId`
- **THEN** the answer is `Failed` and nothing is asked of the person
