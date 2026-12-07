## MODIFIED Requirements

### Requirement: The server and the browser write a frame alike

The server's lowering of a `WebFrame` and the runtime's SHALL write the same `sandbox` and `allow`
for every value of `WebSandbox`, pinned by one fixture that the server's half writes and the
browser's half reads, so that a capability is never handed over before hydration and taken away
after it, or the other way round. Both halves SHALL write the frame's size alike, as a box's: a
fixed width or height, and the frame does not shrink (`flex-shrink: 0`); a fill, `100%`; and a
size of the window less an inset, `calc(100vh - …)` down and `calc(100vw - …)` across.

#### Scenario: A flag one half does not spell

- **WHEN** the runtime's lowering leaves out a flag the server's writes
- **THEN** `lowering.spec.ts` fails, naming the flag's value

#### Scenario: A frame a phone's width and as tall as the window less a bar

- **WHEN** a page frames a site 390 wide and `WindowMinus(240)` tall, and is hydrated in a test
- **THEN** the server writes `width: 390px`, `height: calc(100vh - 240px)` and `flex-shrink: 0`, as the browser
  does, and the page hydrates with no difference
