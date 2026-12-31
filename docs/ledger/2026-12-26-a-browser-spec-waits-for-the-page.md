- **2026-12-26 · A browser spec waits for the page before it acts on it.** What is on screen when a page has loaded is the
  server's markup, with no handler behind it: `/i18n` hydrates 43 to 65 ms later on an idle Mac, and long after that on a busy
  one. Thirteen of the browser specs pressed, typed or moved the pointer with no word from the page that it was live: five
  waited for nothing, and eight for the network to go quiet, which is only usually after it. Two of them failed under load
  with nothing wrong in the SDK, and a case that says nothing happens could pass because nothing listened yet. Each waits for
  the page to say what it did with that markup, and with the page's modules held back 300 ms the two specs that failed most
  pass ten times in a row. Six more already waited, or only read the page, and now wait the same way. A pull request's own run
  runs none of these specs, so a unit test reads the specs and names the line that opens a page nobody waits for. `main`
  brought the same wait to ten of them while this was open, and three more specs that did not wait for it, of a layer's
  motion, of a field's lines and of a theme's borders. A page opened with scripts off never hydrates, and the test asks
  nothing of one ([#2968](https://github.com/eQuantic/equantic-ui/issues/2968)).
