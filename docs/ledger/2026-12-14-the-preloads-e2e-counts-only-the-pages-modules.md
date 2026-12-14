- **2026-12-14 · The preloads e2e counts only the page's modules.** Since #2352 the head links a named culture's format
  data as a deferred classic script of the shell's, `/_equantic/shell/culture.<name>.<hash>.js`, which the
  `served-document` spec makes classic by design, and `document-preloads.spec.ts` took every `.js` under `/_equantic/`
  for a module of the page's graph, so it failed on main expecting a `modulepreload` for it. A script a classic
  `<script src>` of the document fetched is now set apart from the modules, by the element and not by the extension,
  and the case runs asked in en-US and in pt-BR, checking the culture's script is linked deferred, fetched once and
  named by no link. A chunk of the graph fetched with no link naming it still fails the case in both cultures
  ([#2391](https://github.com/eQuantic/equantic-ui/issues/2391)).
