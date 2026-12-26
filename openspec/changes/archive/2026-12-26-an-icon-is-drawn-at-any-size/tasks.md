## 1. The vocabulary takes any size above zero

- [x] 1.1 Tests first: an icon, a spinner and a content look of 18 and 40 dp are built; zero, a negative number,
      `NaN` and infinity are refused with the one message; the web lowers each at its size
- [x] 1.2 `IconSize.Require`, read by `Icon`, `Spinner` and `ContentStyle`; the `[AllowedValues]` of `Icon` and of
      `UI.Icon` go; the documentation of the slot records and of the realizers says any size
- [x] 1.3 The runtime's twins (`Icon`, `Spinner`, `ContentStyle`) refuse the same, in the same words
- [x] 1.4 The instruments that leaned on a refused size: the analyzer's tests, the census's probe, the hydration
      fixture, the style sample's comment

## 2. Photon draws the glyph at the size asked

- [x] 2.1 Tests: the pixels the rasterizer is asked for at 18, 20 and 40 dp and at a render scale of 2, and one
      raster a size
- [x] 2.2 A golden of 18 beside 20 and 40 on both targets, with an assertion beside it, looked at

## 3. Material states 18

- [x] 3.1 The button, the chip and its remove glyph, and the segmented slot; the three notes go

## 4. Proof and documentation

- [x] 4.1 The suites on the Linux runner, both ways: the raster keyed without its size and the twin still refusing 18
      each fail a named test
- [x] 4.2 The served runtime's delta, the ledger entry, this repository's Markdown, the plan's section
