- **2026-12-24 · A field's focus is a node, and no focus is decided outside the manager**: a text field, a code editor and a
  sheet still had focus systems of their own, one per realizer: `TextEntry.Autofocus` and `OnFocusChanged`, the models'
  `FocusVersion` and `FocusChanged`, the controllers' `RequestFocus()`, and what each host kept to serve them once. They
  are a `FocusNode`'s now. An entry takes its focus from the `Focus` around it, the ready-made fields take `focusNode` and
  `autofocus`, and `ICodeSurfaceModel` and `ISheetSurfaceModel` hold the node the realizers put in the chain of the stop
  that types into them. The manager learned three things from them: a stop that takes text, which an autofocus never
  takes the keyboard from; a window that lost the keyboard (`Suspend` and `Resume`), while which no node has the focus;
  and a stop a walk goes past and a request still reaches. In the browser the driver places a field's caret, selecting
  what a Tab reaches as each browser's own does, and the parse-time `autofocus` of the server's page is written for the
  one field that would take it. Proposed and archived through OpenSpec (`openspec/specs/focus-traversal`,
  `openspec/specs/text-entry`), [#1900](https://github.com/eQuantic/equantic-ui/issues/1900).
