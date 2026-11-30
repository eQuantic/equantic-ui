# Tasks

## 1. The dark artwork

- [x] 1.1 `EmitImage` draws `DarkSource` in dark mode and `Source` otherwise
- [x] 1.2 A test for each mode and one for the mode switched with the window open; the dark ones fail with `Source` alone

## 2. The buffer's count

- [x] 2.1 `RgbaImage.ByteCount` counts wide and refuses what an array cannot hold, with the size
- [x] 2.2 The CoreGraphics and WIC loaders ask it before they allocate
- [x] 2.3 The count at the limit and past it; the cases past it fail with the count in `int`
- [x] 2.4 Measured: ImageIO makes no image of a PNG that only claims a size from 10,000 by 10,000 pixels on, so the count is tested on its own
- [x] 2.5 Round 1 of the review: the pixel count is compared before the bytes are counted, as (2^63)² × 4 wrapped a UInt128 to 0; that case fails without it

## 3. Documentation

- [x] 3.1 The wiki's Image page in five languages
- [x] 3.2 The ledger entry, under `docs/ledger/`
