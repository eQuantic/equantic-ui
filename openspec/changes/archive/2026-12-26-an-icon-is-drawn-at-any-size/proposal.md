# An icon is drawn at the size its language states

## Why

Closes #2571, slice 5 of feature #2452 (under #2451), epic #1035.

An `Icon` and a `Spinner` are 16, 20, 24 or 32 dp, or they throw ("is not on the §07 whitelist"), and so does a
box's `Content.IconSize`. The four sizes are Photon's own design system's rule, applied to the whole vocabulary:
Material draws its icons at 18 dp in a button, a chip and a segmented button, so `eQuantic.UI.Material` says three
times that it draws 20 where Material states 18.

## What Changes

- `Icon(glyph, size)`, `Spinner(size)` and `ContentStyle.IconSize` take **any finite size above zero**, in dp. Zero,
  a negative number, `NaN` and infinity are refused when the node is built, with one message on the server, on
  Photon and in the browser. The browser's `Spinner` refused nothing, and now refuses the same.
- `IconSize` (`Sm`, `Dense`, `Md`, `Lg`) stays: it is Photon's four steps, which `PhotonTheme` states as its values
  and the components fall back to.
- The `[AllowedValues]` on `Icon`'s `size` goes, so the build no longer reports EQ3106 for an icon of 18. EQ3106
  stays for an app's own marked parameters.
- `MaterialTheme` states 18 for the button's, the chip's (and its remove glyph's) and the segmented slot's icons.
- Photon rasterizes a glyph on the device pixels its box covers and keeps it by those pixels, as it already does: no
  change there, and tests now hold it for sizes off the four steps.

Migration: none. No signature moves; a size that used to throw now draws.

## Impact

- `eQuantic.UI.Primitives` (`Icon`, `Spinner`, `ContentStyle`, `IconSize`, the slot records' documentation),
  `eQuantic.UI.Components` (`UI.Icon`'s mark), the runtime's twins, `eQuantic.UI.Material`. eqc, the SDKs, the
  templates and the developer surface outside C# do not move. An email refuses an icon as it did.
- Principles: the vocabulary speaks no target's language and no design system's (a design system's sizes are its
  theme's values); one rule written once per side.
