## ADDED Requirements

### Requirement: On Windows a link never waits on a window that does not answer

A process Windows starts with a link SHALL hand the link to the window the app already has open, and SHALL end when that
window took it. It SHALL wait for the window no longer than five seconds, and SHALL NOT wait for one Windows already calls
hung. When the window did not take the link, the process SHALL open a window of its own with that link as `Launch`, and
SHALL say why in the log without the URL. The window SHALL answer that it has the link before the app hears it, so that no
link is opened twice.

#### Scenario: A window whose thread takes no messages

- **GIVEN** a window of the app's class whose thread is held by a wait that takes no message
- **WHEN** a process is started with a link
- **THEN** within five seconds it goes on to open its own window, `Launch` answers the link, and the log says that the open
  window does not answer, without the URL
- **AND** the held window never receives the link, though its thread takes messages again

#### Scenario: An app that is slow with a link

- **GIVEN** a running window whose app needs longer than five seconds to handle a link
- **WHEN** a process is started with a link
- **THEN** the window takes it, and the process ends while the app still handles it

#### Scenario: No window is open

- **WHEN** a process is started with a link and no window of the app is open
- **THEN** it opens its window with that link as `Launch`, and the log says nothing of a window

### Requirement: On Windows a window that takes a link comes to the front

A window that takes a link SHALL be restored when it was minimized, to the size it had, and SHALL be brought in front of
the other windows, before the app hears the link. The process that brings the link SHALL allow it to. The app SHALL write
nothing for it.

#### Scenario: A minimized app

- **GIVEN** a running app whose window is minimized
- **WHEN** a process is started with a link
- **THEN** the window is restored and in front when the app hears the link

#### Scenario: An app behind another window

- **GIVEN** a running app whose window is behind the browser
- **WHEN** a link into the app is clicked in the browser
- **THEN** the app's window is in front, at the place and the size it had
