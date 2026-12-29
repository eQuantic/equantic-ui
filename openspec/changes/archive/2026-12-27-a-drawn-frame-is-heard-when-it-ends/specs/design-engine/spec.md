## ADDED Requirements

### Requirement: A frame is heard when its process ends, within the time the host gives it

The engine SHALL hear the process that draws a native frame when it ends, however busy the host's process is: reading what it
writes and waiting for its end SHALL need no thread of the thread pool. `DesignEngineOptions.FrameDeadline` SHALL be how long
that process has, from its start to its end, and SHALL be ten seconds unless the host says otherwise. A frame that is not drawn
by then SHALL be refused with a reason that names the time it had, and its process SHALL be ended. A session given no time, a
negative one, or more than a wait can hold SHALL NOT be built, so neither SHALL an engine: constructing or resolving one SHALL
throw, naming the option.

#### Scenario: A host whose threads are all taken

- **WHEN** every thread of the host's pool is busy for longer than a frame has, and a native frame is asked for of a page
  that is drawn at once
- **THEN** the frame is answered as soon as its process ends

#### Scenario: A page that never returns

- **WHEN** a host gives a frame a second and a half, and a native frame is asked for of a page whose `Build()` never returns
- **THEN** the answer is a refusal that says the frame did not finish within 1.5 seconds, and its process is ended

#### Scenario: An engine with no time for a frame

- **WHEN** a host sets `FrameDeadline` to zero, to `Timeout.InfiniteTimeSpan` or past what a wait can hold, and resolves the
  engine
- **THEN** the resolve throws, naming `FrameDeadline`
