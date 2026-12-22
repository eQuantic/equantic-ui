## ADDED Requirements

### Requirement: Reduce Motion draws a transition's new value at once

With Reduce Motion on, a transition that the SDK writes SHALL take no time and wait for no delay, for every channel,
colour included, on the web and on Photon. In a browser it SHALL follow the setting on the page that is open, both ways,
with no render, and the server SHALL write the same bytes whatever the person chose. A `transition` that a page writes
itself through `HtmlElement` SHALL stay as it was written.

#### Scenario: A page under Reduce Motion

- **WHEN** a browser that prefers reduced motion opens a page whose boxes carry a `Transition`, a progress bar and a
  draggable
- **THEN** the computed `transition-duration` and `transition-delay` of every one of them are 0

#### Scenario: The setting changes with the page open

- **WHEN** Reduce Motion is turned on, and then off, with that page open
- **THEN** the transitions take no time while it is on, and their own time after it is off

#### Scenario: A delay goes with the duration

- **WHEN** a box carries `new TransitionSpec(StyleChannels.Opacity, 100, 40)` and Reduce Motion is on
- **THEN** its new opacity is drawn at once, on Photon and in a browser

#### Scenario: A page's own transition

- **WHEN** an element of a page declares `transition: opacity 300ms ease-out` itself and Reduce Motion is on
- **THEN** its computed `transition-duration` is 0.3s
