## ADDED Requirements

### Requirement: A stream goes by the app's clock

A stream SHALL count its lifetime and the quiet before its heartbeat on the `TimeProvider` the app registers, and on the
system's clock where the app registers none.

#### Scenario: A clock the test moves

- **WHEN** an app registers a clock that stands still, a page opens a stream, and the clock is moved past
  `MaxConnectionLifetime`
- **THEN** the stream ends, however little time has passed on the machine

#### Scenario: An idle stream on that clock

- **WHEN** nothing is published and the clock is moved past `HeartbeatInterval`
- **THEN** the stream carries a heartbeat
