## Context

An `AnimatedBuilder` keeps its run at its position. On a frame of the ticker the browser asks the run for the value,
calls the builder, lowers what it answered under the same position and reconciles it under the node's wrapper. No
component is marked, which is the point of the node: a value that moves for 200 ms must not build a page twelve times.

A render of the page does more than lower. As the walk goes back up, what stands around a subtree acts on it: a control
lifts the first box it holds, a merged reading numbers and hides its parts, a label's id is written where a field reads
it. Then the pass ends: components are told they arrived or left, shortcuts become live, and what waits for the document
(a canvas to paint, a room to measure, a dialog's focus) is asked for. A frame did neither.

## Prior art

**Flutter.** `AnimatedBuilder` is a `StatefulWidget` whose tick is a `setState` (`AnimatedWidget._handleChange`,
`transitions.dart`). Its element is marked dirty, and the frame runs whole: `buildScope`, layout, paint, semantics, then
`finalizeTree` (`WidgetsBinding.drawFrame`). Each phase does only what was marked, so the cost is the subtree's, and
nothing an ancestor does to it can be missed, because ancestors act in layout, paint and semantics, which read the tree
as it is. There is no second path to keep in step.

**Blazor.** `StateHasChanged` puts the component in the render queue and the batch goes through the one renderer, with
`OnAfterRender` told for whatever the batch drew (`Renderer.ProcessRenderQueue`). It has no animation of its own.

**.NET MAUI.** An `Animation` sets a bindable property on a tick, and the property invalidates the measure or the paint
of its view, which the platform's own pass picks up.

**What this design takes.** The rule, from Flutter: a frame owes the page every phase, whoever asked for it. What it
cannot take is the mechanism. Flutter's ancestors act on a live tree, and ours act on the nodes a lowering just wrote,
once, as it returns. So what they did is remembered, and done again to what the frame drew.

## Decisions

### 1. The builder's position is recorded as a component's is

A component's position keeps what it lowered to and with what (#1455), so that it can be lowered alone. The builder's
position gets the same record. What is lowered in a frame then stands in the page as it does in a render: a shortcut
names the record it was declared in, and a component inside climbs to the builder and past it.

The alternative was to mark the component that holds the builder, which has a record already. It would build that
component on every frame, which the node exists to avoid.

### 2. What stands around is done again, node by node

`DrawnSubtree` keeps the page's own drawing twice: each node as the subtree's lowering left it, and the node itself,
which what stands around went on to change. The difference is laid on the node in the same place of the frame's drawing,
by the replay that a component lowered alone already uses for its root.

That is exact only while what stands around would do the same again. It decides by the kind of thing it finds: which
elements stand where, what each one says it is, whether it says anything, whether the box it hands its parent fills. So
the two drawings are compared by exactly that, and not by their look, which is what moves. They are compared even when
nothing around wrote on the page's: a scroll view that found a button inside took no Tab stop of its own, and writing
nothing is what it decided. The comparison is a walk of the builder's subtree, which the frame lowered a moment before.

Asking the page on every frame of such a builder was the alternative, and it is what is left when the drawings differ in
kind. It would make a label beside a slider cost a lowering of the page on every frame.

### 3. A frame that cannot stand alone hands itself to the page

The page is asked for the render its owners ask for: it builds what is marked, which is nothing, and lowers the nearest
component above that nothing reached into. It runs in the microtask after the frame's callback, so the browser paints the
value in the same frame. In a bridge no page renders again, the frame draws what it can.

Until that render comes, a builder that stands in the one that asked draws nothing of its own. The frame that asked
lowered it again on the way, so what it holds was never written, and a drawing compared with that would write the
difference over a document that shows the one before. Its end waits too, since the value it rests at is not on screen.

### 4. The names a subtree leaves open are part of what it lowered to

A label names the nearest field after it, wherever either stands, and the walk settles that as it goes up. What a
subtree leaves unsettled, its open labels and the controls one could name, is what the nodes above decided by. It is
kept in the record, and a lowering alone that leaves others is not enough. This is also what a component lowered alone
after its own `SetState` was missing.

Which element a label is drawn by counts as well, and the element says nothing that tells it from a box: an id written
again where the label was would name the field by whatever a frame put there. So the walk remembers each label's element,
and a frame that draws a label at another place of the page hands itself to the page.

### 5. One list of what follows a write

What a pass asks for once its tree is written moves to a module of its own, and the end of a pass and the frame both call
it. A node kind that needs the document adds itself there, and a frame has it from that day.

### 6. A frame of the engine ends when it is ended

`BuildOwner` counted frames in `Build` alone, so everything drawn between two builds belonged to the first, and a panel
closed there looked shown. `EndFrame` counts now too. Photon and the server build before every frame they end, so nothing
they draw changes.

### 7. The end of a run waits for a frame

A render can draw the resting value itself. The run then asks for no frame, and the frame was what told `onEnd`. The run
still takes one frame more, which draws nothing and tells the end, so a `SetState` in `onEnd` always comes after the
value was on screen.
