- **2026-12-23 · A component a layout makes during a navigation waits for its own data**: a Bug under #2736
  ([#2770](https://github.com/eQuantic/equantic-ui/issues/2770)). A navigation moves the address before it brings the
  next page's data, so a layout that built in between made the next item's bar where the last one stood, and the bar took
  the last one's data and kept it, its constructor's argument included. The rule of #2677, that an entry goes to a
  component handed what it was loaded for, answers it. What was missing was the proof: the runtime's cases, and the
  dashboard's `/stock/{item}` in a browser, whose test holds the next page's data until the layout has built
  (`openspec/specs/hydration-contract`).
