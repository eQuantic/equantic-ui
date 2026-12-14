- **2026-12-07 · A component holds a focus node, and one traversal moves it on every target**: a component
  could not hold the focus or move it from code; four counters each reached one kind of stop, and Photon and the
  web walked Tab by two orders nothing shared. `FocusNode` and `FocusScopeNode`, with Flutter's names
  (`RequestFocus`, `Unfocus`, `HasFocus`, `HasPrimaryFocus`, `NextFocus`, `PreviousFocus`, `Changed`), are
  held by a component and handed to the `Focus` and `FocusScope` nodes around any child. One `FocusManager`,
  written once in the vocabulary and transpiled into the runtime, decides where Tab, Shift+Tab and a request
  land on both targets, in each target's tree order, with Flutter's three scope edges (`TraversalEdgeBehavior`);
  a request is applied after the write that follows it and lands where the stop is, scrolling nothing, while a walk
  brings the stop it reaches into view, and a modal layer's Tab walk is a closed-loop scope. The walk is not the
  runtime's core: a page downloads it where it builds a `Focus`, or when its first modal layer opens. At
  the root Photon wraps and the web lets the browser's Tab leave the page; with nothing focused, the browser's Tab
  also enters it, from where the person is, past what the walk skips. Content the manager does not own (an
  `HtmlElement`'s input or link, an `iframe`, a native `select`) stays reachable in the browser's order.
  `Navigable.FocusVersion` is gone: `TreeView` holds a `FocusNode` and asks it for the keyboard, and doing so
  showed the web applying a request made inside a `SetState` before that state's write, which it no longer does
  ([#1897](https://github.com/eQuantic/equantic-ui/issues/1897), slice 1 of
  [#1565](https://github.com/eQuantic/equantic-ui/issues/1565)). Proposed and archived through OpenSpec
  (`openspec/specs/focus-traversal`).
