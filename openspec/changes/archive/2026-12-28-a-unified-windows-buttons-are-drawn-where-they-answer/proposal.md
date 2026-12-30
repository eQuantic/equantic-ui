# Proposal

Closes #3262, a sub-issue of #307 (Desktop, Track W). Found while proving #3261, in the same pull request. A unified window's caption buttons are drawn where they answer, whatever the screen's scale.

## Why

Under `WindowChrome.Unified` the Windows shell draws the minimize, maximize and close buttons itself, after the page's frame. The frame applies the screen's scale and takes it off at its end, so the buttons were drawn with a dp as a pixel, while the hit test counted the scale. At 150% they stood in the middle of the window, too small, and answered to nothing. The CI's machine is at 100%, where the two agree.

## What Changes

- `CaptionButtons` holds the buttons' places once, and both the drawing and the hit test ask it. The drawing applies the screen's scale.

Nothing an app writes changes, and no public surface moves.

## Capabilities

### New Capabilities

- `window-chrome`: what a window draws and answers in place of the system's caption. It starts with the Windows caption buttons.

## Impact

- **Code:** `eQuantic.UI.Native.Shell.Windows` (`CaptionButtons`, `PhotonWindow`).
