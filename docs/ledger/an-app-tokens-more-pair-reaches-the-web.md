- **2026-11-29 · An app token's More pair reaches the web**: an app's own `ColorToken` with a More pair stepped up on
  Photon and never on the web, which wrote it with its Standard pair and flipped the contrast toggles only when a theme
  token differed at More. A token with a More pair is now written with both pairs behind the toggles, on the server and in
  the runtime's twin, and the stylesheet flips them under `prefers-contrast: more` whatever the theme states. A theme
  colour is still read through its variable, so its class does not change. A text and a tile tinted by one app token
  step up on both targets, measured in Chrome ([#1951](https://github.com/eQuantic/equantic-ui/issues/1951)). Proposed
  and archived through OpenSpec (`openspec/specs/design-system`).
