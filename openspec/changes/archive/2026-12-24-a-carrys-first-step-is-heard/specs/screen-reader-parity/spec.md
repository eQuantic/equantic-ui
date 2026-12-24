## ADDED Requirements

### Requirement: The steps of a keyboard's carry are heard from the first one

On the web, the polite live region the steps of a keyboard's carry are said through SHALL be in the page, empty, from the
moment the focus is on an item the keyboard can carry, before the key that picks the item up. It SHALL stand inside the
modal dialog the item is in, and at the page's root for an item that is in none. An item that had the focus before the
page's code ran SHALL have its region, and the description that names its keys, once the page is alive.

#### Scenario: The first step

- **WHEN** the focus comes to card `a` of a sortable list, and the person presses Space
- **THEN** an empty region with `aria-live="polite"` was in the page before the key, and the same element says that `a` was
  picked up

#### Scenario: A list in a modal dialog

- **WHEN** a sortable list stands in an element with `aria-modal="true"`, the focus comes to its card `a`, and the person
  presses Space and ArrowDown
- **THEN** the steps are said through a region that is a child of that element, and the page's own region says nothing

#### Scenario: A card focused before the page is alive

- **WHEN** the person stands on a card the server drew, and the page's code runs after
- **THEN** the region is in the page, empty, and the card is described by its list's instructions
