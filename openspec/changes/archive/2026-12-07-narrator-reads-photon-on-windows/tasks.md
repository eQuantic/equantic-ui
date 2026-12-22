# Tasks

## 1. The words

- [x] 1.1 `UiaControlType` and the UI Automation column of `NativeRole`, a row per role in Chromium's words or saying why not
- [x] 1.2 The pattern rules, the property values and the coordinates, decided from a semantic node on any OS
- [x] 1.3 Tests on any OS: no role but static text is a Text, the containers' and the headers' words, each pattern's rule (a tab has no Invoke, nothing has Toggle and Invoke), each property, the transform both ways. Each fails against the most plausible wrong row or rule

## 2. The bridge

- [x] 2.1 The providers through `ComWrappers`: the fragment root, one element per node kept by id with a serial runtime id, the eight patterns, the vtables in the order the Win32 metadata gives
- [x] 2.2 The window answers `WM_GETOBJECT` with the root, and its frame loop tells the bridge a frame drew
- [x] 2.3 After a frame, once read and while a client listens: focus, property changes and live-region notifications; a gone node's element disconnected
- [x] 2.4 On Windows, a UI Automation client on another thread reads a real window over a real host's page: names, control types, patterns, a toggle the next frame reports, the element at a point, the focused element

## 3. Documentation

- [x] 3.1 The parity row for the bridges and the desktop plan's owed line
- [ ] 3.2 The wiki's Photon page, in every language it is written in
  Written in all five on the wiki branch `feat/narrator-reads-photon-on-windows`; this session could not push
  to the wiki, so the branch is pushed by hand before the merge.
- [x] 3.3 One entry under `docs/ledger/`

## 4. By hand on Windows

- [ ] 4.1 Narrator and Inspect over the wallet sample's desktop head: the elements VoiceOver reads on the Mac, and a checkbox, a tab and a field acted on through Narrator
  Owed, on a Windows machine. `UiaClientTests` passed on CI's `windows-latest`: a real UI Automation client read
  a real window's names, control types, patterns and focus, toggled a check and found the element at a point.
