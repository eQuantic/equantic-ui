# Proposal

Closes #2771, a Bug.

## Why

A page that loads data on the server and keeps its navigator in a field did not start in the browser. The server's HTML
was right, and then the whole tree was replaced with the message of a component that failed, its layout included.

Every member of a component that prefetches crosses to the browser, except a delegate and an interface the browser
resolves for itself. A `Navigator` is neither. It is a hand of the host: the one a context answers moves the page it
stands in, and the browser has its own. The server's crossed as the one property a serializer could write, and the
browser rebuilt it on a class its runtime does not have.

The navigator is the case that throws, and it is not alone. A form's controller, an editor's, a focus node, a node of
the tree and a component kept in a field crossed the same way, as their public properties, over the object the browser's
own field had just made. An editor lost its document and a form its fields, and nothing said so.

## What Changes

- **What a component holds that is no data stays with the side that made it.** A class of the SDK's that anyone can fill
  in or build from what it answers, a parsed `MarkdownBlock`, is data and crosses, and so are a record and a struct.
  Every other class of the SDK's stays, and so do an app's class that derives from one, a list, a set, a dictionary, an
  array or a tuple of them, and a class or a record always given one (`record Entry(string Title, VisualNode Icon)`). A
  member computed from the others says nothing against its type: the browser computes it again.
- **What the server's code writes into one fails the build**, with EQ2117: a page that filled an editor's controller in
  `PrefetchAsync` would be drawn with its text and then start without it. The message names the page, the member and the
  place, and says what to do: keep what was loaded in a field of its own, and use it in `Build`.

## Impact

- `eQuantic.UI.Generators`: the hydration manifest, which the server and eqc both read.
- `eQuantic.UI.Compiler`: the description of a generic record that holds itself with a longer argument ends.
- `openspec/specs/hydration-contract`
- An app whose prefetch filled in a controller or built nodes of the tree now fails its build, where the browser drew
  something else or nothing.
