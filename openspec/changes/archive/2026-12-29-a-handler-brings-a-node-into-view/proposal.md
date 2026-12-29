# A handler brings a node into view

## Why

Closes #676, under "Flutter parity: the gaps that are work" (#190).

A handler cannot bring a node into view. A four-step form validates a step, shows the next one, and on a phone the next one starts
below the fold. A `Bookmark` and a link to it move the page, but the move is the link's: it writes an entry in the history, it jumps,
and a button that has work to do first is not one. A `ScrollView` takes an offset, which the app would have to measure, and the page's
own scroll takes nothing.

## What Changes

- `GlobalKey.EnsureVisible(vertical, horizontal, animated)`: the node that carries the key comes into view, in every scroll view
  around it and in the page. The component keeps the key in a field and hands it to the node, as it does to keep a node's state (#797).

  ```csharp
  private readonly GlobalKey _care = new();

  void Continue()
  {
      if (!_form.Validate()) return;
      SetState(() => _step = 2);
      _care.EnsureVisible(vertical: ScrollAlignment.Start);
  }
  ```

- `ScrollAlignment`: `Nearest` (the least move that shows it, and none when it is in view), `Start`, `Center`, `End`. One for each axis,
  `Nearest` where the call says nothing.
- The ask takes effect after the write that follows it, so a node the same handler adds is there to be shown.
- It glides, and goes there at once when the person asked for less motion or the call says `animated: false`.
- What is pinned over a view covers none of the node: the node lands below it.
- The same decision on every target, written once in C#: the browser and Photon measure and move, and neither decides where.

- A table around the node scrolls its grid to the cell: `ITableScrollModel` says how far it reaches and takes a place to go to.

The End key of a table reaches its end once a glide has begun, which it missed by what was left of the glide. Nothing else that exists
changes. The public surface grows by the enum, the method, the two members of `ITableScrollModel` and what the realizers read
(`eQuantic.UI.Primitives`), and the served runtime by what the walk weighs. No developer surface moves.

It follows `docs/PRINCIPLES.md`'s rule that a doubt starts with how Flutter solves it. It bends none.
