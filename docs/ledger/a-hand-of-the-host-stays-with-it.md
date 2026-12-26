- **2026-12-24 · A page may keep its navigator in a field**: a page with a prefetch sends its fields to the browser, and one
  of them could be an object each side makes for itself: the navigator, a form's or an editor's controller, a node. What
  crossed was the public properties a serializer writes of it, over the browser's own, so a page that kept the navigator did
  not start, and one that kept an editor's controller drew an editor with no document. Such an object stays with the side
  that made it now, told by what its type is and not by a list of names, and a page that fills one in on the server fails its
  build with EQ2117, since the browser never sees what was written there
  ([#2771](https://github.com/eQuantic/equantic-ui/issues/2771)).
