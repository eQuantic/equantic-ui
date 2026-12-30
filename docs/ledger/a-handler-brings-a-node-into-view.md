- **2026-12-28 · A handler brings a node into view** ([#676](https://github.com/eQuantic/equantic-ui/issues/676)): a form of
  four steps shows the next one, and on a phone it starts below the fold, with nothing in C# that could move the page to it.
  `GlobalKey.EnsureVisible` asks for the node that carries the key, which Flutter names the same way, and every scroll view
  around the node moves, the innermost first, and then the page. Flutter gives its one alignment to every view around the
  node, so a tab put in the middle of its strip takes the page along: here each axis has its own, and one the call leaves out
  moves the least. The browser's `scrollIntoView` was not the way there, because it keeps one margin for every view it moves,
  and a page's floating bar and a panel's own header need two. The distance is written once (`ScrollReveal`) and run by both
  targets. Two asks of one handler are worked out one after the other before anything moves: sent as they came, the second
  measured a page the first had only begun to move, and ended its glide. A table scrolls its grid through a model of its own,
  so the model now says how far it goes and takes a place to go to, and its End key, which counted from where a glide was
  taking the grid and not from where the grid stood, and so stopped short, reaches the end. Two things that waited for a
  render in the browser, an ask for the focus and this one, would each have seen a write coming in the other and waited a
  frame after a frame, so what waits is no pending render any more.
