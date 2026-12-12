- **2026-12-11 · The document preloads its page's module graph**: the last of the four changes of #2196 (under #2194 and
  #898). eqc's bundle worker reads each output's static imports with bun's own parser, and eqc writes
  `wwwroot/_equantic/modules.graph.json`: for each page and the layout, the app's modules it reaches and, through the
  set's graph the manifest now carries (`imports`), every module of the runtime's set behind them. The server writes one
  `<link rel="modulepreload">` per module of the core's closure (the dev runtime's where the dev loop runs) and of the
  page's and the layout's graph, with the page's nonce, after the import map, each by the URL the page then imports it
  by. A first load fetches its graph in one round, each module once, by its link; the bytes a page downloads did not move.
