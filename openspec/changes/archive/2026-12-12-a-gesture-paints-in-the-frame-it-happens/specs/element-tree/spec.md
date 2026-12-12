## ADDED Requirements

### Requirement: The browser writes a state change in the task that asked for it

In the browser, a render that a state change asks for outside a render SHALL run in the microtask checkpoint that ends
the task which asked for it, so the DOM holds its result before the browser's next frame, whether or not a frame ever
comes. Every render one task asks for before that checkpoint SHALL run once. A render asked for while a render runs
SHALL wait for the next animation frame, or for a timer when frames stop, as SHALL one asked for after the task has
already run eight renders.

#### Scenario: A page's own state change

- **WHEN** a press on a page root's control changes the page's state, and no animation frame comes
- **THEN** the DOM shows the new state once the press's task has ended

#### Scenario: Three state changes of a nested component in one press

- **WHEN** a press calls a nested stateful component's `SetState` three times, and no animation frame comes
- **THEN** the DOM shows all three once the press's task has ended, and the component built once

#### Scenario: A state change asked for while building

- **WHEN** a component's build asks for another build of itself during the render a press asked for
- **THEN** the press's render is written in its task, and the build it asked for runs only when the next frame comes

#### Scenario: A build that asks again after every write

- **WHEN** a component asks for another build in a microtask after each of its renders
- **THEN** the task runs more than one render and at most eight, and the rest wait for animation frames, each frame
  running at most eight
