- **2026-12-26 · A browser spec waits for the page before it acts on it.** What is on screen when a page has loaded is the
  server's markup, with no handler behind it: `/i18n` hydrates 43 to 65 ms later on an idle Mac, and long after that on a busy one.
  Thirteen of the browser specs pressed, typed or moved the pointer in between. They failed under load with nothing wrong in the SDK,
  and a case that says nothing happens could pass because nothing listened yet. Each waits for the page to say what it did with that
  markup, and with the page's modules held back 300 ms the two specs that failed most pass ten times in a row. Six more
  already waited, or only read the page, and now wait the same way. CI runs no browser spec, so a unit test reads them and names the
  line that opens a page nobody waits for. It named eight in the first spec `main` brought after it was written, seven of which fail
  with the modules held, and three specs in the seventy commits after them. A page opened with scripts off never hydrates, and it asks
  nothing of one ([#2968](https://github.com/eQuantic/equantic-ui/issues/2968)).
