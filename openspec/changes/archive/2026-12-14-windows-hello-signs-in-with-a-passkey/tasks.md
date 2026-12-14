# Tasks

## 1. The relying party's JSON

- [x] 1.1 `PasskeyJson`: the creation and request options, the specification's defaults, the client data, and the two responses. Verify: `PasskeyJsonTests` covers:
  - a creation read whole, and the same creation under `publicKey`;
  - the defaults, and each resident-key form;
  - six options refused;
  - a request, and one with no relying party id;
  - the client data, byte for byte;
  - both responses parsed back;
  - every outcome of a refusal

## 2. The system's API

- [x] 2.1 `WebAuthn`: the header transcribed, and `WindowsPasskeys` over it, registered in `WindowsCapabilities`. Verify: `WindowsPasskeysTests`, against the real API:
  - it is available;
  - bad options and an already cancelled token ask nothing of the person;
  - with `EQ_PERSON_PRESENT=1`, since the prompt is drawn on the screen of whoever runs the suite, a creation and a request whose prompt the system opened end `Cancelled` through the token, after it, not before, and the system then ends its call.

  A field added to the creation options' layout crashes the call (0xC0000005), so the test passes only on the header's layout
- [x] 2.2 A person creates a passkey and signs with it, and the signature verifies with the key the creation returned: `APasskey_IsCreatedAndSignsTheRelyingPartysChallenge`, run with `EQ_PERSON_PRESENT=1` and answered at Windows Hello on 2026-12-14 (API version 9)
- [x] 2.3 The prompt's owner in a process with no window is the window in front: the API refuses a ceremony with none before it prompts, which the first run of 2.2 met. Never the desktop or the shell's window: over either the API ignored the cancellation and the prompt stayed on the screen. Verify: `ThePromptsOwner_IsTheAppsWindow_ElseTheWindowInFront_NeverTheDesktop`
- [x] 2.4 A cancelled token answers the caller at once: a run of the whole suite waited eight hours on a creation whose cancellation the system logged and never ended. Verify: `ASystemThatNeverEndsTheCeremony_StillAnswersTheCancelledToken` times out without the immediate answer

## 3. Documentation

- [x] 3.1 The wiki's Capabilities page, in its five languages: "On Windows" under Passkeys, under the mark of 0.3.0-preview.2
- [x] 3.2 One ledger entry under `docs/ledger/` citing #1020
