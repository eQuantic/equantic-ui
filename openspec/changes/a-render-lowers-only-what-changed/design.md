# Design

## Prior art

**Flutter.** `Element.updateChild` keeps a child untouched when it is handed the very widget it holds
(`child.widget == newWidget`), and a `const` widget is one instance wherever it is written, so what is constant is never
built twice. Nothing below such an element is laid out or painted for the build. An app that draws rows from data keeps the
widgets in a field to get the same. There is no component for it.

**Blazor.** The diff does not hand a retained component its parameters again when `ParameterView.DefinitelyEquals` says
they are the same, by `ChangeDetection.MayHaveChanged`: a value of an immutable type it knows (a primitive, a string, a
date, an enum, an `EventCallback`) is unchanged when it is equal, and any other object may have changed. So a row that
takes a record renders again every time, and one that takes a callback does when the callback is a lambda over the row. A
component overrides `ShouldRender` to say otherwise.

**MAUI.** The question does not arise: a control is kept and changed, and a binding writes the one property that moved.

## What we do

**The rule in the browser is Flutter's, kept on through the drawing.** Our tree already skips the build of a component
handed the configuration it holds. What was missing is the other half, which Flutter has for free because its render
objects persist: here the drawing is markup, made again from the nodes. So the record a component's lowering keeps
(`lowered-records.ts`) says whether anything built at its position or below it since. When nothing did, everything in it
says all it has to say in its element, and it is lowered under the same inputs, its root is made again from the snapshot
and its children are the very ones it had. The reconciler returns on a node, or on a list of children, it already wrote.

**Which nodes stand is a list the strategy says** (`LoweringStrategy.stands`). A kind that declares something to the pass
(a shortcut, a panel, a family of faces) or names ids by its path does not, and a component that holds one is lowered
again. A new kind does not stand until someone looks, so what is forgotten is slow and never wrong.

**What moved stands too.** A path says where a node is among its siblings, so a component moved by a sort has another one,
and so has everything it holds. Each record keeps its path with the one of the record above it as they were, and it is the
way between the two that lasts: a component lowered alone after that finds where it stands from the ones above it. A sort
of a thousand rows lowered each of them again before this, although it built none.

**An ancestor writes on nodes of its own.** What stands is shared by the last tree and the new one. A walk that goes into a
child's subtree to write (a grid's ids, a named control) is given copies on its way down, and marks the component, which is
lowered again next time.

**`Memo` takes a value where Blazor compares what it can.** Comparing a component's parameters would answer for the simple
ones and give up on a lambda, which every row that can be pressed has. A value says it exactly, with .NET's own equality: a record, a
tuple. It is wrong only where the value leaves out something the builder reads, which is one line to read. The theme, the
density and the type scale are left out by everyone, so the memo asks for them itself, and a frame that builds everything
(a language, a hot reload) asks the builder again.

**`Memo` is a component, not a new node**, so no realizer and no pass learns of it: it answers the node it answered before,
and the engine's own rule does the rest.

**The table's two questions are two parameters.** What a row IS (`rowKey`) and what it is DRAWN FROM (`rowValue`) are
different: a selected row is the same row, drawn another way. Told neither, a table does what it did.

**The line between two rows is one instance** at every place, as a constant widget is one in Flutter. A `Divider` made for
each row was a component built and lowered for each row.

## What is not done

A component of the app's own that is handed equal parameters in a new instance still builds. Equality over the parameters
of any component needs the generator to write it, and the callbacks would leave most rows out. `Memo` around it is one word.
