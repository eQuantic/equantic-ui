## ADDED Requirements

### Requirement: A trackpad's gesture has an arena

Two fingers on a trackpad SHALL open an arena, as a pointer's down does, whose members are the recognizers under the cursor whose `IsPanZoomAllowed` answers true, innermost first, and after them the scroll view there that can scroll along the movement. A recognizer SHALL want none by default. Those that joined SHALL hear the gesture's updates and its end through `HandleEvent`, with the phases `PanZoomUpdate` and `PanZoomEnd`, and `AcceptGesture` or `RejectGesture` once. The scroll view SHALL accept at the first movement along it, and a recognizer that won SHALL keep it from moving until the gesture ends. A `Listener` SHALL hear the gesture whoever wins it.

#### Scenario: A recognizer that says nothing of a trackpad

- **WHEN** two fingers swipe over a detector whose recognizer does not override `IsPanZoomAllowed`
- **THEN** it hears nothing, and what is under the cursor scrolls

#### Scenario: A recognizer that takes a pinch

- **WHEN** a recognizer that wants it accepts on the first update that scales, inside a scroll view
- **THEN** it hears `AcceptGesture`, and a swipe later in the same gesture moves nothing under it
