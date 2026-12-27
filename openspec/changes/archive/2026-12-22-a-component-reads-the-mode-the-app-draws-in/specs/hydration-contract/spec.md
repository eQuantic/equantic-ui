## ADDED Requirements

### Requirement: A served page hydrates in the mode the server answered, then settles

Hydration SHALL build with the mode the server built the page with: the one the page's `color-scheme` states, or light
when the page follows the system. When the page has hydrated, the components that read `context.AppMode` SHALL build once
at the browser's answer if it is another, before the page's next painted frame, and no other component SHALL build for
it. The page's colors SHALL be right from its first byte, since the browser resolves them.

#### Scenario: A first visit under a dark system

- **WHEN** a page that shows a switch built from `context.AppMode`, whose app declared no mode, is served to a browser in dark mode with no cookie
- **THEN** hydration reports no difference from the served markup, the switch then marks dark, and nothing else builds

#### Scenario: A visitor who chose

- **WHEN** the same page is served to a visitor whose cookie says dark, under a system in light mode
- **THEN** the served switch marks dark, and no component builds after hydration
