- **2026-12-29 · A page over a library's screen hydrates, and a side bar is no header**: two Bugs under #3142
  ([#3346](https://github.com/eQuantic/equantic-ui/issues/3346),
  [#3347](https://github.com/eQuantic/equantic-ui/issues/3347)), both found on the first page of an app whose screens are in a
  library and whose navigation is a rail. The page's module wrote the type of a value its base holds in a private field, and
  imported it only where its own syntax named it, so it hydrated into "Entry is not defined" with the build silent. The
  record of what the writers wrote, by symbol, was there since #830 and answered what an import means, never whether there
  is one. And the room a bookmark keeps was the height of the tallest thing pinned at the top, a rail as tall as the window
  among them: a page opened at a bookmark stayed at its start. Chrome counts now where it is over the bookmark's column, which
  is Flutter's answer too, whose pinned slivers obstruct what follows them in the same viewport and nothing beside it.
