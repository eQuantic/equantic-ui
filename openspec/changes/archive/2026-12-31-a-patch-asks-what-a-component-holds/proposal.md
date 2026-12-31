# Proposal

Closes #3383, a Bug.

## Why

A component's `setState` lowers that component alone in the browser, and what its parents wrote on its root is done again.
A node may decide its own element by something deeper than that root: a scroll view and a `Focus` are Tab stops while nothing
in them is one, a `Pressable` is a `button`, or a `span` around the control it holds, and a code surface takes every stop out
of the text it draws. None of them was asked again when a component inside changed, so the page kept the first answer:

- a scroll view whose only button went was reached by no key, and one that gained a button had two stops where one is owed;
- a pressable whose text became a button was a `button` with a `button` inside it, which HTML does not allow and a screen
  reader reads as one control;
- a `Focus` with `autofocus` marked no field that came to stand first in it;
- a button drawn into code was a stop of the keyboard inside what a reader is told is not there.

The server's page and a whole render were right, so the page changed under a gesture and mended itself at the next one.

Every kind of node was then drawn around a component that changes what it draws, and the page each change leaves compared with
the one a whole render draws: 24 of 265 cases differed, all in those readers, and the code surface was found by that suite.

## Prior art

- **Flutter** has a parent say what it reads: `child.layout(constraints, parentUsesSize: true)` makes the child's change mark
  the parent for layout, and without it the child is a relayout boundary and is laid out alone. A semantics update climbs to the
  nearest semantics boundary the same way.
- **Blazor** renders a component alone too, and a parent's markup does not depend on what its child rendered: what a parent
  decides by comes as a parameter, a cascading value or a callback, so the framework has no such reader of its own.
- **.NET MAUI** invalidates the measure up the tree (`InvalidateMeasure`), and its accessibility tree is the platform's.

We keep what #1455 gave, one component lowered for one component's change, and take Flutter's rule for the rest: a reader
says what it read. Flutter marks the parent whenever the child changes. Here the parent's QUESTION is kept with each component
its answer came through, and it is asked again of what the component draws now, so a counter in a scroll view still lowers
alone and only a component that changes the answer lowers the page.

## What Changes

- **A node asks what it holds through `ask`** (`lowered-records.ts`), and each component on the way keeps the question and its
  own answer. A component lowered alone that answers another way lowers the page whole.
- The scroll view, `Focus`, `Pressable` and the code surface ask so. A field `autofocus` marks, and a stop the code takes out,
  are written into, as the ids of a grid's cells are.
- **A suite holds every kind of node to it** (`patched-as-whole.spec.ts`): a kind the vocabulary gains fails until it stands in
  the suite, around a component or among the nodes that hold none.

No signature moves, and the page the server writes is the same.

## Impact

The browser's lowering: `lowered-records.ts`, `lowering/{focusables,interaction,styles,walk}.ts`. Photon lays the whole tree
out each frame and reads what is there.
