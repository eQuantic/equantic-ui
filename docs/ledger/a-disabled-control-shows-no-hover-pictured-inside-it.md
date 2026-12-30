- **2026-12-29 · A disabled control shows no hover pictured inside it**
  ([#3296](https://github.com/eQuantic/equantic-ui/issues/3296)): a `Simulated` hover inside a disabled control drew its box
  hovered on Photon, and on the web under a header's `Scrolled` and `Collapsed` looks, where the focus and the press were
  already left out. All three are now left out everywhere. The browser cases of #3187 that read a glide make it last a minute
  first: the sample's take a tenth of a second, and Firefox ran one to its end before a loaded runner asked for it. Proposed
  and archived through OpenSpec (`openspec/specs/interaction-states`).
