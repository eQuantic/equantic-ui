# device-passkeys Specification

## Purpose
What creating and using a passkey answers: on the web, what each outcome means and what the JSON carries
in and out, and what a host without passkeys answers, so a component writes the same C# wherever it runs.

## Requirements

### Requirement: A page creates a passkey from the relying party's options
`IPasskeys.CreateAsync` SHALL take the relying party's creation options as the W3C Web Authentication JSON
(`PublicKeyCredentialCreationOptionsJSON`, alone or under a `publicKey` member), create a passkey with the
browser's authenticators, and answer `Succeeded` with the new credential as that same JSON
(`RegistrationResponseJSON`: its binary members in base64url, its `response.clientDataJSON` and
`response.attestationObject` included). It SHALL never throw for what the browser refused: every refusal
is an outcome.

#### Scenario: A passkey is created
- **WHEN** a page passes creation options with a challenge, a relying party and a user, and the authenticator creates the credential
- **THEN** the answer is `Succeeded`, and its credential is JSON whose `id`, `rawId`, `response.clientDataJSON` and `response.attestationObject` are base64url and whose client data carries the options' challenge

#### Scenario: Options wrapped in `publicKey`
- **WHEN** a page passes the same options under a `publicKey` member
- **THEN** the passkey is created from them exactly as from the unwrapped options

#### Scenario: The device already holds a passkey for the account
- **WHEN** the options exclude a credential the authenticator holds, and the browser refuses the creation for it
- **THEN** the answer is `AlreadyRegistered`, with no credential

### Requirement: A page signs with a passkey from the relying party's options
`IPasskeys.AuthenticateAsync` SHALL take the relying party's request options as the W3C Web Authentication
JSON (`PublicKeyCredentialRequestOptionsJSON`, alone or under a `publicKey` member), sign with a passkey,
and answer `Succeeded` with the assertion as that same JSON (`AuthenticationResponseJSON`: its
`response.clientDataJSON`, `response.authenticatorData`, `response.signature` and, when the authenticator
gives it, `response.userHandle`, in base64url).

#### Scenario: A passkey signs
- **WHEN** a page passes request options with a challenge and the person uses a passkey
- **THEN** the answer is `Succeeded`, and its credential is JSON carrying the signature and the authenticator data in base64url, with client data carrying the options' challenge

### Requirement: Every way a ceremony ends is an outcome
A ceremony SHALL answer `Cancelled` when the person backed out or the browser let it lapse (Web
Authentication reports both alike, on purpose), `AlreadyRegistered` as above, `Unavailable` when this host
cannot create or use a passkey, and `Failed` for any other refusal, each with no credential. A cancellation
token cancelled before the ceremony ends SHALL abort it and answer `Cancelled`.

#### Scenario: The person backs out
- **WHEN** the person dismisses the browser's prompt
- **THEN** the answer is `Cancelled`, with no credential

#### Scenario: Options that are not JSON
- **WHEN** a page passes text that is not the options' JSON
- **THEN** the answer is `Failed`, with no credential, and nothing is asked of the person

#### Scenario: Cancelled by the page
- **WHEN** the page cancels the token while the prompt is open
- **THEN** the ceremony is aborted and the answer is `Cancelled`

#### Scenario: A result nobody filled in
- **WHEN** a component reads a `PasskeyResult` it never received, its default
- **THEN** its outcome is `Unavailable` and it carries no credential, never `Succeeded`

### Requirement: A host without passkeys says so
`IsAvailable` SHALL be `true` only where the host can run a ceremony: in a browser, a secure context with
the Web Authentication API. Where it is `false`, both methods SHALL answer `Unavailable` without asking
anything of the person. The server render SHALL resolve an `IPasskeys` whose `IsAvailable` is `false`, so a
component that takes one renders on the server as it does where it is missing.

#### Scenario: A page served over plain HTTP from another host
- **WHEN** a page outside a secure context calls `CreateAsync`
- **THEN** `IsAvailable` is `false` and the answer is `Unavailable`

#### Scenario: The server render
- **WHEN** a page that takes an `IPasskeys` is rendered on the server
- **THEN** it receives one whose `IsAvailable` is `false`, and `AuthenticateAsync` answers `Unavailable`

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
