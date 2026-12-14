# Proposal

Closes #1061, a sub-issue of #1038 (The document and its faces come from the theme). The Apple half came with the issue's first change, and the Windows half with
#2169. This change is the last one, Android's.

## Why

A shipped variable font sets every weight on its `wght` axis. The web, Apple and Windows draw a SemiBold heading in such a face at 600. Android drew every weight from the file's default instance.

Measured on an Android 15 emulator (API 35), with the variable test face that `FontWeightPhotonTests.AlongTheAxis` holds the other shells to:

- **Before the change:** "Handgloves" at 17 dp measured 170 at Thin, Light, Regular, Medium, Bold and Black alike, 1.000 em every time.

## What Changes

- `AndroidTextService.PaintFor` sets a variable file's `wght` axis on the paint (`Paint.setFontVariationSettings`, API 26). The weight asked is clamped to the range the family's catalog gives the file, as DirectWrite and CoreText clamp it.
- The typeface is asked for at the weight it reads in the file, its default instance. minikin compares the weight asked with that one, and would otherwise lay a fake bold over the instance the axis sets.
- Below Android 9 the typeface is asked for without the bold style, for the same reason.

For a developer: a theme whose family ships a variable file draws each weight at that weight on Android too, with nothing to declare.

## Capabilities

### Modified Capabilities

- `font-faces`: one requirement added, "Android sets a variable face on its weight axis", beside Windows'.

## Impact

- **Code:** `eQuantic.UI.Native.Shell.Android` alone. No public surface moves.
- **Docs:** the wiki's DesignSystem page gains a marked subsection in its five languages.
- **Principles:** 4 (one rule on every shell) and 6 (the browser's answer to an `@font-face` range).
