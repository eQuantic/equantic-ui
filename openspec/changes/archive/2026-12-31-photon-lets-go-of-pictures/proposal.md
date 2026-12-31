# Proposal

Closes #3421 and #3422, two Bugs under #3395.

## Why

`PhotonHost` kept every picture it decoded, whole and in RGBA, until the app closed. A photograph of 1536 by 1024 is six
megabytes of pixels whatever its file weighs, so a list of them grew with each one scrolled past and gave nothing back:
135 photographs held 935 MB on the iPhone simulator, and a phone closes an app long before that. The tiles a pattern is
drawn from have had a budget since #1553, and the pictures they are cut from had none.

A picture that fills a round box with `Clip` showed square corners there (#3422), and the web shows them round. A clip inside
another kept the corners of the innermost alone, and a picture that covers its box clips itself to it, with the corners it was
given, which are none.

## What Changes

- **A Photon host keeps decoded what its screen shows, and up to 100 MiB of the pictures it drew last**, 1,000 sources at
  most. What was drawn longest ago goes first, and is decoded again when it is drawn again.
- **A picture no part of the window shows is neither decoded nor drawn.** The walk paints a scrolled page whole, so without
  this every picture of a long page would count as drawn at every frame. A list of photographs also opens with the ones at
  its top, where it decoded all of them first.
- **The renderer keeps uploaded no more than 32 MiB of what left the screen**, beside the thirty frames it already kept it for.
- **What fades out draws its own texts and pictures.** An exit drew again the commands of an earlier frame, and a command names its
  texture by its place in that frame's table. Found while #3421 was proved: a picture that leaves the window moves the table.
- **A clip inside another has, at each corner, the rounder of the two**, and a box that clips does it inside its border, as the web
  does. The selected line of a menu, of a formula's list and of a code list ran over the round frame's inner edge, and no longer does.
- `PhotonRealizer.Realize` takes a `DecodedImageCache` where it took a dictionary, and how much of the window a keyboard covers.

An app writes nothing for it. One that calls `PhotonRealizer.Realize` with a cache of its own hands it `new DecodedImageCache()`.

## Impact

The Photon engine and its component realizer (`eQuantic.UI.Native.Engine`, `eQuantic.UI.Native.Components`), and through them the
macOS, iOS and Windows shells, which decode pictures. The Android shell decodes none yet (#302) and gets the same limit with the
decoder. The web is not touched: a browser keeps its own pictures. The public surface of the native track moves, which is
experimental (#324), and the developer surface does not.

Rules followed (docs/PRINCIPLES.md): the developer sets nothing, the SDK bounds what it holds by itself; how Flutter solves it is
where the design starts; the old signature goes. None is bent.

## Out of scope

- A picture decoded at the size it is drawn at, not its file's (#3071), which makes each one smaller and leaves this limit as it is.
- Letting go when the system says memory is short.
- A corner whose radius is more than half of its box beside a square one, which the shaders draw with a step at the middle, whether it
  is a fill's or a clip's.
