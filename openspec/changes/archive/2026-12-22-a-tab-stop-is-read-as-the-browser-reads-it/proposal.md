## Why

Closes #2124 and #2400, two bugs under #2498 found while the focus nodes were built (#1897, #1898).

What takes the keyboard was read by four hand-written copies of one rule: the focus manager's driver in the document
(`dom/focusables.ts`), the runtime's lowering of a `Focus` (`lowering/focus.ts`), its twin on the server
(`WebLoweringVisitor.Focus.cs`), and what decides whether a scroll view needs a stop of its own (`lowering/focusables.ts`
and `Focusables.cs`). They disagreed with the browser and with each other:

- a `tabindex` that holds no value (`""`, `"abc"`, a number past an integer's range) counted as a stop, where the browser
  reads the element as if it had none;
- a disabled control, or a hidden input, with a `tabindex` counted as a stop, where the browser focuses neither;
- a value `contenteditable` does not know (`"foo"`, `"FALSE"`) counted as an editor;
- no copy read a disabled `fieldset`, which disables the controls in it but for the ones in its first `legend`.

So a `Focus` or a scroll view around one of them got no stop of its own and could not be reached, and the walk could
decide on an element the browser refuses.

On Photon, a stop is brought into view whole when the keyboard reaches it. A code editor or a sheet taller than its view
was shown by the end nearest to where the walk came from, and its caret, or its active cell, could stay off screen. The
browser scrolls to where it types. Two more followed from the same code: only the innermost scroll view was scrolled, so a
button in a strip below the fold took the keyboard off screen, and a caret two scroll views hold moved the outer one by
where it stood before the inner one scrolled.

## What Changes

- **One rule on each side**: `shared/tab-stops.ts` in the runtime, `Focusables.IsTabStop` on the server. The driver, the
  lowering of `Focus` and what decides a scroll view's stop all ask it, and the other copies are gone.
- **One table both sides read**, `tab-stops.fixture.json`: 30 cases, each with what Tab does. The runtime's suite and
  the server's run every case, and `tests/e2e/tests/tab-stops.spec.ts` asks Chromium and Firefox the same, so the table
  is the browser's answer and not ours.
- **Photon brings a code surface and a sheet into view where they type**: the caret, or the active cell when no cell is
  edited. Every other stop is still brought into view whole.
- **Photon scrolls every view around what takes the keyboard**, the innermost first, each one measuring where the ones
  inside it left it, as the browser and Flutter's `showOnScreen` do. A scroll view nothing of is on screen takes part.

For an app: nothing to write. An app that writes raw markup through the escape hatch gets the stops the browser gives,
and on a phone or a desktop app Tab into a long editor shows the caret.

No public surface moves, and no developer surface. The change reaches the web realizer, the runtime and the Photon
host. Of docs/PRINCIPLES.md it follows "one concept is written once", and the rule that a claim about a platform is
measured on that platform.
