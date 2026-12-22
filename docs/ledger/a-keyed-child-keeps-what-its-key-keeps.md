- **2026-12-21 · Two keyed lists that did not keep what their keys keep**: on the web, a keyed child whose element
  changed tag in a rebuild that also reordered its list was replaced and then put back, so the parent held one child too
  many, and an insertion before it threw. The reconciler mapped the key to its element before the patch that replaces
  it, and maps it after now ([#2565](https://github.com/eQuantic/equantic-ui/issues/2565)). The rows of a navigable grid
  are lowered inside a `role="row"` element that carried no key, so a reorder rebuilt every row with the focus and the
  state in it. A stack's layers and a custom layout's children had the same defect, in the elements those containers
  lower them inside, and both producers write the child's key on that element now
  ([#2566](https://github.com/eQuantic/equantic-ui/issues/2566)). The review of the pull request found that the keyed
  diff matched every sibling of a repeated key to the last new one and left the others in the parent: they are matched in
  order now, as the element engine matches them.
