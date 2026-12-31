# On Photon, a photograph stands the way up its file says

Closes #3072, a sub-issue of the native track's roadmap.

## Why

A camera stores what its sensor read and states, in the file, how it was held. A browser turns the picture by it. On Photon the
platforms' decoders answer the pixels as they are stored and say so, and no loader of ours asked, so a photograph taken with the
phone upright was drawn on its side on Apple, Windows and Android, its width and its height exchanged. `Images` has stated the size
it is shown at since #682, so on Photon the place was one shape and the picture another. A picture the user picked said the stored
size too, where the web says the shown one.

## What changes

For a developer, nothing to write. A JPEG and a PNG that state an orientation are drawn upright by every shell, the four mirrored
ones included, and so are a HEIF, which is how an iPhone stores a photograph, and an AVIF, on Apple and on Android where the device
decodes them. The size of the picture is the one it is shown at, wherever it is stated.

- `ImageHeader.OrientationOf` and `ImageOrientation` in the engine: the one reading of an orientation, which the three loaders, the
  build and a picked picture's size take. `ExifOrientation` in the build, which said only whether a picture lies on a side, goes.
- `RgbaImage.Turned`: the one turn of the pixels.
- `DataUri.BytesOf`: the bytes behind a source, which the three loaders each read their own way.

They are added to the native track's declared API. Nothing leaves it.

## What stays

- A WebP is drawn as it is stored, as Chrome and Firefox show it and as `Images` states it.
- On Windows a HEIF and an AVIF need an extension from the store, and are drawn as it answers them. No machine at hand has one to
  measure what it does with a turn.

## Principles

*The SDK resolves the platform's details itself*: the app names a picture and learns nothing of EXIF. *One concept is written once*:
one reading and one turn, where the build had half of the first. *Both targets show the same*: what a browser shows is what is asked
of the shells.
