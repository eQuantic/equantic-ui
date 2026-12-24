# Design

## Prior art

- **Flutter** builds a route's content when it opens and gives its `FocusScopeNode` the focus as the route is pushed. The
  transition is painted by `FadeTransition`, whose opacity changes no focus: a subtree at opacity 0 takes the focus. Only
  `Offstage`, `Visibility` and `ExcludeFocus` take it away, and a route on its way in is in none of them.
- **Blazor** leaves both to the app: `FocusAsync` is the element's own `focus()`, which the browser refuses while the
  element is hidden.
- **.NET MAUI** pushes a modal page and the platform moves the focus. Its fade is the platform's own.

What follows from Flutter is that a layer on its way in is there from its first frame, and only what is closed is out.

## Decisions

**The opening style has no `visibility` in its transition.** CSS takes a transition from the style an element changes to,
so the open style says how the layer comes in and the closed one how it leaves. Without `visibility` in the open one the
layer is visible in the frame it opens in, at opacity 0, and both places that ask for the focus ask once, as they do for a
layer with no motion.

Asking again until the browser accepts was the alternative. It needs a bound, a way to know that the person focused
something else meanwhile, and one that the layer closed. None of those questions exists when the first ask is accepted.

**A closed panel is inert.** The focus driver reads which controls are stops from attributes, never from a style, since
reading one costs a layout. A closed overlay already said it was out with `inert`, and a closed panel said nothing.

**One wait.** The mount hook and the driver each waited a frame, and only the hook had a timer for a tab that draws none.
Both use `inTheNextFrame` now, so the hook's focus still comes before the layer's own.
