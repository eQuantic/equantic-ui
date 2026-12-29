# Tasks

- [ ] 1.1 The two classes in the theme's stylesheet, and the margin in each role's rule. Verify: `ThemeStylesheetTests`
- [ ] 1.2 The margin from a style, alike on both sides. Verify: `TypeCssTests` and `type-css.spec.ts`, the same literals
- [ ] 1.3 Both lowerings write the class, and a style of the text's own writes its margin. Verify: the parity and style-coverage fixtures
- [ ] 1.4 The ink measured in Chromium and Firefox: whole where the text fits, none of the next line where it is cut. Verify: `clamped-text.spec.ts`, which fails with the old clip and with no clip
- [ ] 1.5 Photon draws the same heading's tails. Verify: a native case over the platform's rasterizer
- [ ] 1.6 A text that inherits the type of its box (#3010) says the margin itself. Verify: `PopulatedStateRealizerTests` and `populated-state.spec.ts`
- [ ] 1.7 The ledger entry citing #3139
