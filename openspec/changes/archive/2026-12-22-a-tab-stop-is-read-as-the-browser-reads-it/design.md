## Prior art

**Flutter.** A widget is a stop because it holds a `FocusNode`, and `Focusable` content outside Flutter does not exist, so
it has no rule that reads markup. When a text field takes the focus it shows its caret
(`EditableTextState._scheduleShowCaretOnScreen`), whatever its height: the field asks its ancestors to show the caret's
rectangle, and its own box is not what is revealed. That is the answer Photon takes here.

**Blazor and .NET MAUI.** Blazor writes markup and leaves the walk to the browser. MAUI hands it to each platform's own
controls, which bring their own insertion point into view.

**The HTML standard and the browsers.** The standard says how a `tabindex` is parsed (the rules for parsing integers), that
a disabled form control is not focusable, and that a disabled `fieldset` disables its controls except in its first
`legend`. It leaves the range of the integer to the implementation: Chromium and Firefox both read a value past a 32-bit
integer as no value.

## Decisions

**Measured, not derived.** Each case was asked of Chromium 145 and Firefox 146, and both give the same answers. One
question they answer differently, a disabled `fieldset` with a `tabindex` of its own, is left out of the table. The
end-to-end test asks again on every run, so a browser that changes its mind fails it.

**The rule answers three ways, not two.** A stop of Tab, an element only a script or a pointer focuses, or neither: the
driver needs the second to know that a scroller around it is not one the browser puts in the walk by itself.

**The driver reads candidates by a broad selector, then the rule.** A selector cannot read an attribute as an integer, so
keeping the decision in the selector is what made it wrong.

**The rule takes a reader of attributes, not an element.** The document, the runtime's nodes and the server's elements
hold attributes in three shapes, and the rule is the same over each.

**A frame keeps the scroll views it draws nothing of.** The frame recorded only the ones on screen, which is what a
pointer needs. A code editor below the fold has a scroll view of its own, and bringing its caret up starts by scrolling
that one, so a frame keeps the ones off screen in a list of their own, which the pointer never reads.

**The fieldset is the caller's to know.** The rule reads one element. Whether a fieldset around it is disabled comes from
the walk down the tree in the lowering, and from `closest` in the document.
