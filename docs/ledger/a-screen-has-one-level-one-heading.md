- **2026-12-24 · A list-detail on a wide window names the screen once.** `ListDetail` draws a bar over each pane, and a
  bar's title is a level-1 heading, so a wide window had two: two `h1` on the web, two level-1 stops on Photon, and a
  reader who jumps by heading heard two names for one screen. The list's title names the screen now and the detail's is
  one level under it, or keeps the first level where the list has no title. A phone, which shows one pane, reads as it
  did. `AppBar` and `SliverAppBar` take `headingLevel`, for two bars an app places side by side, and `ListDetail` takes it
  for one that stands under the app's own bar. A number outside 1 to 6 is refused where it is written, and nothing is
  drawn differently. On the web a level is the element's tag, so a title whose level changes is written as another
  element, and what it holds moves into it: a person on a link in the title stays on it, and a dialog they opened from
  there gives the focus back to it ([#2675](https://github.com/eQuantic/equantic-ui/issues/2675)).
