## MODIFIED Requirements

### Requirement: A refused client navigation is a 401 or a 403

A client navigation (`X-EQ-Navigate`) into a page the visitor may not open SHALL be answered 401 when
the visitor is not signed in and 403 when they lack the policy, marked with `X-EQ-Navigate`, and the
router SHALL load the route in full instead of rendering the page. An app that calls `AddUI` more than once SHALL
get the same answers.

#### Scenario: An anonymous navigation

- **WHEN** an anonymous visitor follows a link into a page that requires authorization
- **THEN** the navigation's request is answered 401 with the header, and the router loads the route in
  full, which the server challenges

#### Scenario: An app that calls AddUI twice

- **WHEN** an app calls `AddUI` twice, with or without an authorization result handler of its own registered before the
  first call or between the two
- **THEN** its result handler resolves, and a refused client navigation is answered 401 or 403 with the header, while
  every other refusal goes to the app's handler when it has one
