# Proposal

Closes #2914, a sub-issue of #2529.

## Why

`BoxStyle.Blur` is drawn on the web (`filter: blur()`) and nowhere on Photon: a glow made of a blurred disc is a hard disc on
every native target. It was a line of the coverage ladder, and it needs neither the brushes nor the filter vocabulary that
#2529 waits for.

## Prior art

- **Flutter** has `ImageFiltered(imageFilter: ImageFilter.blur(sigmaX, sigmaY))`: a widget around any child, whose picture is
  drawn into a layer and blurred by a Gaussian of those deviations. Impeller (`gaussian_blur_filter_contents.cc`) shrinks the
  picture by a power of two, down to a sixteenth, runs a separable Gaussian there and scales the result back. It pads the
  layer by the kernel's reach, so the blur is not cut where the child ends, and by what makes the size divisible by the power,
  so no row is lost. It draws no deviation past 500 pixels.
- **A browser** gives `filter: blur()` a Gaussian's standard deviation, and applies it to the element with everything it
  paints, before its `opacity` and before an ancestor clips it. Chrome draws it with Skia.
- **.NET MAUI** has no blur of an element, only `Shadow`. **Blazor** writes the CSS.

Photon takes Flutter's and the browser's meaning, a standard deviation over the whole layer, and keeps the pyramid it already
has for a backdrop instead of adding a separable Gaussian: the pyramid reads its tap offset from the draw's uniforms, so a depth
and an offset give any deviation with no shader of its own. The member stays on `BoxStyle`, where the web has it.

## What Changes

- A box with a `Blur` is drawn into a target of its own, blurred to the radius it states, and composited once, at the box's
  opacity and through what clips the box.
- The target is as large as what the box draws and its glow, and holds only what reaches the surface: a small glow on a large
  window costs its own size, and a box just past an edge still casts inside.
- The radius is a Gaussian's standard deviation at every size, up to 375 device pixels. The backdrop's blur keeps its four
  depths and draws what it drew.
- A `Transition` of `StyleChannels.Filters` glides the blur.
- **BREAKING** (experimental, `EQX0001`): `DisplayListBuilder.PushLayer` takes a blur, and `Blur.Apply` takes a `BlurKernel`
  where it took a radius.

For a developer: nothing to write. A `Blur` that was drawn on the web is drawn on the native targets too.

## Parts reached

- The native engine: `BlurKernel`, `BlurredLayer`, `DisplayList`, `Blur`, the RHI renderer and the Reference backend.
- The realizer: `EmitVisitor`, and a channel of `GlideChannel`.

Not in it: the filter vocabulary (`Filter`, its other functions, and a blur in a `StyleDiff`), which is #2529's. A
`BackdropBlur` inside a blurred box is left out, as inside any layer.
