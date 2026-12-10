# Tasks

## 1. The vocabulary

- [x] 1.1 `CodeSurface.Invalid` and `CodeSurface.Description`, documented as a text entry's, reached by the
      `UI.CodeSurface` factory's optional tail (#2155); the runtime's node twins; the `PublicAPI` lines; verify a build with zero warnings and
      `DeveloperSurfaceContractTests` unchanged

## 2. A code surface on the web

- [x] 2.1 The runtime's `lowerCodeSurface`: the door's `aria-invalid`, the hidden twin present from the first paint
      and `aria-describedby` to it, by the text entry's id rule; verify a runtime spec for the spec's "An invalid
      code surface on both targets", "A described code surface on both targets" and "No description", A/B
      against the lowering before it
- [x] 2.2 The server's `LowerCodeSurface` writes the same; a parity fixture case for an invalid code surface with a
      description; regenerate (`EQ_UPDATE_PARITY_FIXTURE=1`), review the diff, and verify
      `ComponentParityFixtureTests` and `component-parity.spec.ts`

## 3. A code surface on Photon

- [x] 3.1 `Visit(CodeSurface)` passes `Invalid` and `Description`; verify a semantics test for the same three
      scenarios on Photon and a `SemanticsParityTests` case comparing both targets, A/B against the walk before it

## 4. The name box says a Go To names nothing

- [x] 4.1 `SdkStrings.InvalidReference` in the default, `pt`, `pt-BR` and `es` resources, and the TypeScript twin
      (`EQ_UPDATE_SDK_STRINGS_TS=1`); verify the strings tests
- [x] 4.2 `NameBox` wraps its box in an always-open anchored panel holding a polite live region, which holds the
      balloon while `SheetNameBox.Invalid`, and sets the surface's `Invalid` and `Description`; regenerate the
      transpiled twins (`EQ_UPDATE_TRANSPILED=1`); verify on Photon (`SheetGoToTests` or `SpreadsheetComponentTests`)
      and in the runtime the spec's "A name that names nothing, in Portuguese" (announced once, never on the first
      frame), "Typing again" and "Escape", A/B against the component before it; and the spreadsheet bench holds
- [x] 4.3 The wiki's Components page (the name box) in its five languages, on a wiki branch named like this pull
      request's
- [x] 4.4 Check against the real thing: the dashboard's sheet in Chromium (after `B0` and Enter the name box's
      field is invalid and described, the balloon drawn over the grid, gone after a key), the macOS bridge read
      back through real AppKit elements (`AppKitAccessibilityTests`: `AXInvalid` and the help text of an invalid
      code surface; driving PhotonDesktop's window would take the keyboard's focus), and the announcement heard
      with VoiceOver when Edgar can turn it on, or named in the pull request as not heard

## 5. Integration

- [x] 5.1 The issue for Photon's text selection filed under the epic its parity work belongs to;
      `docs/SPREADSHEET-PLAN.md` marks #1078 done; a ledger entry under `docs/ledger/` citing #1078
- [x] 5.2 The full local suites, one at a time under the locks: the runtime, Web, Server, Native.Engine, Compiler
      and Conformance in its six shards; the four samples build; OpenSpec validates strictly
- [x] 5.3 Archive the change (`openspec archive a-code-surface-says-what-it-holds --yes`) before the pull request
      merges, and verify `openspec/specs` reads the new requirements
