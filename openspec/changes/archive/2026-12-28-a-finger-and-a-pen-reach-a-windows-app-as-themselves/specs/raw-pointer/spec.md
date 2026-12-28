## ADDED Requirements

### Requirement: A finger and a pen on Windows are heard as what they are

The Windows shell SHALL report a finger as `PointerKind.Touch` and a pen as `PointerKind.Stylus`, its down as it touches the surface and its up as it lifts, and SHALL let neither become a mouse's message.

- A finger SHALL never hover. A pen SHALL hover while it is over the surface without touching it, and its hover SHALL end when it leaves the window or the digitizer's range.
- A press of a pen with its barrel button held SHALL ask for a context menu at its lift, and SHALL press nothing.
- A pointer Windows takes away SHALL be a cancel, once: by its lift, by another window taking it, or by the system ending the window's mode. An owner whose lift never arrives SHALL end as a cancel when the next first pointer of its kind touches, or when the mouse does something and Windows no longer knows that owner.
- One pointer SHALL own the window at a time: the first to touch, until it lifts or is taken away. While it does, another finger and the mouse SHALL be heard by nobody. While the mouse's button is held, a finger and a pen SHALL take nothing, and a pen SHALL hover nothing.
- A touch SHALL bring its window to the front, as a click does.

#### Scenario: A finger touches, moves and lifts

- **WHEN** a finger touches a listener in a Windows app, stays for a quarter of a second, moves and lifts
- **THEN** the listener hears a touch's down while the finger is still there, then its moves and its up, and no hover

#### Scenario: A finger held still over a context target

- **WHEN** a finger is held still over a `ContextTarget` for longer than `ContextTarget.HoldMs`
- **THEN** the target hears its request while the finger is still down, and the lift presses nothing

#### Scenario: A pen over a listener

- **WHEN** a pen moves over a listener without touching it, then draws a line on it
- **THEN** the listener hears a stylus hover, then a stylus down, its moves and its up

#### Scenario: A second finger

- **WHEN** a finger touches while another is down, moves, and lifts
- **THEN** the app hears only the first finger, until its own up
