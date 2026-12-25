## MODIFIED Requirements

### Requirement: A page the server does not render shows a placeholder the SDK styles

Until its module mounts, a page the server does not render SHALL show the SDK's placeholder, written
with the class `eq-loading` by both the shell and `boot.ts`, and the theme's stylesheet SHALL centre it
in the window, so no app writes CSS for it.

#### Scenario: A client-only page

- **WHEN** a visitor asks for a page marked `ServerRendering = false`
- **THEN** the page holds `<div class="eq-loading">`, and the head holds the theme's `.eq-loading` rule
