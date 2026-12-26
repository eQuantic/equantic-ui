- **2026-12-24 · A scroll glides after a pause, and the browser hands C# singles at every seam**
  ([#2861](https://github.com/eQuantic/equantic-ui/issues/2861), [#2862](https://github.com/eQuantic/equantic-ui/issues/2862)):
  on Photon the first notch of a wheel after a pause put the list at its new place on the next frame, because the glide's
  clock counted the pause as one step. A glide now starts from its own first frame, as a table's scroll did. In the browser a
  frame's delta, a motion sample and the pointer's place over the code, the sheet and the table reached C# as doubles where C#
  says `float`: they are rounded now, and `FloatSeamsTests` derives those seams from the vocabulary's interfaces. Proposed and
  archived through OpenSpec (`openspec/specs/scrolling`, `openspec/specs/transpiler-vocabulary-values`).
