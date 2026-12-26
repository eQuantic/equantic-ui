## ADDED Requirements

### Requirement: The document asks the browser for the system's text size

The document every page is served in SHALL carry `<meta name="text-scale" content="scale">`, before
its viewport tag, so a browser that supports the opt-in sets the root's font size from the system's
text size and stops enlarging text by its own heuristics. An app SHALL write nothing for it. A
browser that does not know the tag SHALL ignore it, and the page SHALL then follow the browser's own
font size.

#### Scenario: A served page

- **WHEN** the server renders any page of an app
- **THEN** its head holds `<meta name="text-scale" content="scale">` once, before `<meta name="viewport"`

#### Scenario: Chrome on Android at a larger font size

- **WHEN** a served page is opened in Chrome 146 or later on an Android device whose font size is set above the default
- **THEN** the root's computed font size is above 16px, and a Body text under Photon's theme is larger than 17px by the same ratio, up to the role's ceiling
