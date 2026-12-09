- **2026-12-09 · A declaration's class is never named as an adaptive gate's**: `height:38px` hashed to `vc191n`,
  and the browser read `eq-vc191n` as a compact gate's name, so a `Pressable`'s content was lifted in the browser
  and not on the server, and the page failed to hydrate as served. Both atomizers now write a hash that starts
  `vc`, `vm` or `vx` after an underscore (`eq-_vc191n`), and the runtime reads a class as a gate only when it is a
  gate's name as the producers spell one ([#2133](https://github.com/eQuantic/equantic-ui/issues/2133)).
  Proposed and archived through OpenSpec (`openspec/specs/adaptive-layout`).
