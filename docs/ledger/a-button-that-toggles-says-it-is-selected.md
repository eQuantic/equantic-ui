- **2026-12-21 · A button that toggles says whether it is on, to a test and to Photon's screen readers**: a filter
  chip or a toggled icon button states `Pressable.Selected`, and only the web's markup said it, as `aria-pressed`.
  The test harness read `aria-selected`, `aria-expanded` and `aria-checked` and never that one, and Photon's
  semantics walk answered null for a button while the member's own documentation promised the state, so a chip that
  was on was a plain button to VoiceOver, TalkBack and Narrator. Both now answer the vocabulary's word, `Selected`:
  true, false, or null for a button that toggles nothing. On Windows the button is UI Automation's Toggle, as
  Core-AAM maps `aria-pressed`, and `PhotonTester.Semantics` lists what Photon announces, so one test asks both
  targets the same question ([#2624](https://github.com/eQuantic/equantic-ui/issues/2624)). Proposed and archived
  through OpenSpec (`openspec/specs/component-testing`, `openspec/specs/native-accessibility`).
