- **2026-12-21 · Two keyed lists that did not keep what their keys keep**: on the web, a keyed child whose element
  changed tag in a rebuild that also reordered its list was replaced and then put back, so the parent held one child too
  many, and an insertion before it threw. The reconciler mapped the key to its element before the patch that replaces
  it. #2994 maps it after, and the cases that hold it are here
  ([#2565](https://github.com/eQuantic/equantic-ui/issues/2565)). The rows of a navigable grid
  are lowered inside a `role="row"` element that carried no key, so a reorder rebuilt every row with the focus and the
  state in it. A stack's layers and a custom layout's children had the same defect, in the elements those containers
  lower them inside, and both producers write the child's key on that element now
  ([#2566](https://github.com/eQuantic/equantic-ui/issues/2566)). The review of the pull request found that the keyed
  diff matched every sibling of a repeated key to the last new one and left the others in the parent: each is
  matched to one now, in order. Reading the walk that ids a grid's cells found three more. A row that is a component lost
  the ids and the header roles the grid wrote into it whenever it drew again by itself, until the page drew whole
  ([#2691](https://github.com/eQuantic/equantic-ui/issues/2691)). A calendar open in a grid's cell had its days counted as
  the grid's cells, so neither named its active one, and on Photon the menu key asked a day for the menu of the grid's
  cell ([#2706](https://github.com/eQuantic/equantic-ui/issues/2706)). And a
  component that was a cell and drew something else kept the cell's id
  ([#2707](https://github.com/eQuantic/equantic-ui/issues/2707)).
