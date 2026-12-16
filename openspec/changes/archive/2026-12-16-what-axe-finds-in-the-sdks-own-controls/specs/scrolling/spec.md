## ADDED Requirements

### Requirement: A scroll view with nothing to focus is a Tab stop that scrolls by keys

A scroll view whose content holds nothing that takes the keyboard SHALL be a Tab stop itself, on the web and on Photon,
so a person without a pointer can scroll it. Focused, it SHALL scroll a line with the arrows along its axis, a page
(seven eighths of its viewport) with Page Up, Page Down and the space bar, Shift going back, and to its ends with Home
and End. Tab SHALL still move the focus on. A scroll view whose content holds a control SHALL take no stop of its own.
The stop SHALL be decided from the tree, before layout, on both targets alike: the web writes the page before anything
is measured, so whether the content overflows cannot be known there, and Photon, which could know it, SHALL decide the
same, so a person meets the same stops on both. A scroll view whose content fits, or is still empty, is a stop too.

#### Scenario: A page of words

- **WHEN** a scroll view holding only words is drawn
- **THEN** it is the one Tab stop, carrying `tabindex="0"` on the web and a focus stop on Photon

#### Scenario: The keys of a focused scroller

- **WHEN** a focused scroll view of 500dp of content in 200dp takes ArrowDown, then PageDown, then End, then Home
- **THEN** its content stands at 40, then 215, then 300, then 0dp scrolled

#### Scenario: A scroll view holding a control

- **WHEN** a scroll view holding a button is drawn
- **THEN** the button is the one Tab stop

#### Scenario: A scroll view whose content fits

- **WHEN** a scroll view of 200dp holding one short word, or an empty column, is drawn
- **THEN** it is one Tab stop on the web and on Photon, as a view that overflows is
