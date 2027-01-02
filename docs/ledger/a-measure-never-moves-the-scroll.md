- **2027-01-02 · A box measured in a scroll view moves nothing**: on the web a form scrolled near its end jumped up at every
  build when a `LayoutBuilder` stood above, and the first press after typing in it reached no control. The room of a builder
  is read with its box emptied, so what stands after the box moved up, the view had less to scroll over than where the reader
  was, and the browser cut the offset, 680 to 348 in Chromium, Firefox and WebKit alike. A custom layout did the same. While a
  box is measured, an element out of the flow now stands past the end of every scroller around it that is away from its
  start, the page's own included, so none of them is ever shorter. Giving the offset back afterwards ends in the same place and was refused:
  Firefox and WebKit report it as a scroll, and a view whose `onScrolled` builds the page would measure and scroll again at every
  build. The browser suite reads a spec in WebKit where the spec asks for it, and this one is the first
  ([#3420](https://github.com/eQuantic/equantic-ui/issues/3420)). Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
