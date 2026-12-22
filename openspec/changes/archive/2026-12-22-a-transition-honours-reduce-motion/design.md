# Design

## Prior art

- **Flutter** answers the setting where the time is counted. `AnimationController` reads `SemanticsBinding.disableAnimations` in `_animateToInternal` and runs at 5% of its duration, unless the controller asks for `AnimationBehavior.preserve`, which an unbounded one does by default (`animation_controller.dart`).
- **.NET MAUI** answers it in `AnimationManager`: when the ticker says the system's animations are off, every running animation is forced to its end, and a new one is not run.
- **Blazor** has no motion of its own. A page writes its CSS and its own media query.

Photon already answers as MAUI does: `TransitionClock` returns the target and forgets the track. The web takes the same answer, so a screen is one screen. Flutter's 5% is a jump that still asks for frames, and it would make the two targets differ.

## Decisions

### 1. The time carries the setting

Every time the SDK writes on a transition is multiplied by `--eq-motion`, which the token sheet declares as 1 and brings to 0 under `prefers-reduced-motion: reduce`. A custom property is read where it is used, so an open page follows the setting with no render, and the server writes the same bytes whatever the person chose, which it cannot know.

Rejected:

- **`* { transition: none !important; }` under the query.** It is one line, and it reaches the transitions a page writes itself through `HtmlElement`, where the page has no way to refuse it. Code that waits for a `transitionend` of its own would wait for ever.
- **A class on every element with a transition**, as `.eq-loop` is. The transition is an atomic class of the same weight in a later sheet, so the rule needs `!important` anyway, and eight lowerings on each side would each have to remember the class.
- **Reading `reducedMotion()` in the lowering.** The server does not know the answer, so the first page would move, and hydration would find other bytes.

### 2. The delay goes with the duration

A delay left in place would hold the old value on the screen for its length and then jump. Photon returns the target at once, whatever the delay says.

### 3. The named durations carry it too

`--eq-motion-fast`, `--eq-motion-base` and `--eq-motion-slow` hold the same product, so what reads them follows. A presence under Reduce Motion keeps its own short crossfade, which the sheet states in milliseconds of its own.

## Risks

- **A page's document grows** by 26 bytes for each time in its atomic sheet, before compression. The document budget says by how much.
- **A test or a tool that reads the text of a transition** sees the `calc()`. The computed style reads as before.
