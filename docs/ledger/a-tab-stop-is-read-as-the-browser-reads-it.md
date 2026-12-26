- **2026-12-22 · A Tab stop is read as the browser reads it, and Photon shows where a surface types**: what takes the
  keyboard was read by four hand-written copies of one rule, two in the runtime and two on the server, and each differed
  from the browser. A `tabindex` that holds no value, a disabled control with a `tabindex`, a hidden input, a
  `contenteditable` of an unknown value and the controls of a disabled `fieldset` were taken for stops, so a `Focus` or a
  scroll view around one had no stop of its own. Each side has one rule now, over one table of 30 cases the runtime, the
  server and an end-to-end test in Chromium and Firefox all read
  ([#2124](https://github.com/eQuantic/equantic-ui/issues/2124)). On Photon, a code editor or a sheet taller than its view
  was brought into view by one of its ends, and is now by its caret or its active cell; and every scroll view around what
  takes the keyboard is scrolled, the innermost first, where only the innermost was
  ([#2400](https://github.com/eQuantic/equantic-ui/issues/2400)). Proposed and archived through OpenSpec
  (`openspec/specs/focus-traversal`).
