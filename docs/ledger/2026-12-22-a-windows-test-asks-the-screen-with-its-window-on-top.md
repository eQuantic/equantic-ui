- **2026-12-22 · A Windows test asks the screen only with its window on top, and the contrast test ends when Windows
  has**: the accessibility test that asks UI Automation what stands under a button failed once in the merge queue,
  saying only "found False". The failure names what answered now, by its element, its window, its class and its
  process, and on a runner it named `sethc`: the program Windows changes the contrast theme with, which covers the
  whole screen for about half a second after the call that asked for the change returned. The test of the contrast
  setting ended inside that half second, so 46 of 48 point tests run right after it failed. It waits for the program
  to finish, the point tests put their window on top first, and a window of the test's own over the button proves both
  halves. Closes [#2628](https://github.com/eQuantic/equantic-ui/issues/2628).
