# Design

## Prior art

- **Flutter**, `ImageCache` (`packages/flutter/lib/src/painting/image_cache.dart`): 1,000 images and 100 MiB, both of which an
  app can set, least recently used first. An image a widget is listening to is *live*: it stays, and is not counted. What is
  asked for is what a widget built, and `ListView.builder` builds what is near the window, so a long list never asks for all of
  it. An image larger than the whole budget is not kept at all. A failed load is not remembered.
- **.NET MAUI** hands an `Image` to the platform: Glide on Android, whose memory cache is sized from the screen, and a `UIImage`
  a view holds on iOS, which goes with the view.
- **Blazor** leaves it to the browser.

What they share is that a picture on the screen is held by what shows it, and the rest by a budget. What costs Flutter's users is
the part it leaves to them: every picture of a `Column` in a `SingleChildScrollView` is live, on the screen or not, and so none of
them is ever let go.

## Decisions

**One cache, with the frame as the listener.** A Photon host draws everything it shows in each frame, so "drawn in this frame" is
what "has a listener" is in Flutter, with nothing to attach or forget. `DecodedImageCache` stamps an entry with the frame that
asked for it, as `IconRasterCache` does.

**It lets go when a frame ends, never when a picture is added.** Within a frame the oldest entry may be the next one painted: a
page scrolled up brings a picture in at its top, painted first, and every other one on the screen is then older than it.
Letting go at that moment would decode them all again, in that frame and in each one after it.

**What the screen shows is never let go, and does count.** A screen that shows more than the budget keeps what it shows and nothing
else, where Flutter would keep 100 MiB more beside it. A phone's limit is one number for both.

**Off the screen is not drawn.** `DisplayListBuilder.Reaches` answers for a box under the transform, the clip and the blur of every
layer open: a blur outside the window can spread into it. The renderer already skipped such a command when it came to it, too late
for the memory. What is drawn apart and then moved, a carried item's copy and a `Hero` in flight, is drawn whole. What a phone's
keyboard covers counts as window, since it shows as the keyboard goes.

*Refused: building only what is near the window, as Flutter does.* `CustomScrollView` and `ListView` with an `itemBuilder` do, and a
`Column` in a `ScrollView` says that it wants all of its children.

**A source that cannot be read stays as such**, as it did, and is bounded by the number of sources. Forgetting it would read the
file again at each frame, since a frame is the only thing that asks.

**The renderer's own share.** An uploaded texture is held by the array it came from, so what the cache let go stayed in memory for as
long as the renderer kept it: thirty frames, and with a still screen no frame passes. Thirty photographs flung past are 180 MB, twice.
32 MiB is a judgment: some five photographs or a few screens of text, enough that what a frame leaves out for a moment is not sent again.

## What an app can set

Nothing, for now. Flutter's two numbers are settable, and nobody has asked this SDK for either: an app that needs another limit is
an issue, with what it measured.
