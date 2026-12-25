## ADDED Requirements

### Requirement: What a builder answers stands where the builder does

What a `LayoutBuilder` or an `AnimatedBuilder` answers SHALL be inside everything that holds the builder. On
Photon a chord of the subtree's own, a scroll view that brings a control into view and a wheel SHALL read it
as they read any other child, though it is built when the frame shows it, as a layer over the page is.

#### Scenario: A chord of the subtree's own

- **WHEN** a focus-scoped `Shortcut` holds a `LayoutBuilder` that answers a button, the keyboard is on that button, and the chord is pressed
- **THEN** the shortcut answers

#### Scenario: A control past the end of the view

- **WHEN** Tab reaches a button 600 down a scroll view 200 tall whose child is a `LayoutBuilder`
- **THEN** the view scrolls to the button
