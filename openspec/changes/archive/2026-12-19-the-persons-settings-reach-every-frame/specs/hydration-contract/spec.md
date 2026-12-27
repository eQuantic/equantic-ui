## ADDED Requirements

### Requirement: A served page hydrates with motion as the server wrote it, then settles

The server SHALL build a page with no request for less motion, since it cannot know the browser's.
Hydration SHALL build with the same answer, for every component's context and for everything of the
runtime that rests under the setting, so it adopts the served markup as it is. When the browser
reports that the person prefers reduced motion, the whole page SHALL then render once at that answer,
before its next painted frame. The SDK SHALL set no cookie for it.

#### Scenario: A page that composes by the setting, under a browser that asks for less motion

- **WHEN** a served page whose component shows one node under less motion and another without is
  hydrated in a browser that reports `prefers-reduced-motion: reduce`
- **THEN** hydration reports no difference from the served markup, and the page then shows the
  resting node

#### Scenario: An animated value on a served page, under the same browser

- **WHEN** a served page holding an `AnimatedBuilder` with `from: 0` and `value: 1` is hydrated in a
  browser that reports `prefers-reduced-motion: reduce`
- **THEN** hydration reports no difference from the served markup, and the builder is then handed 1

#### Scenario: A browser with no preference

- **WHEN** the same page is hydrated in a browser that reports no preference
- **THEN** the page renders once, and no cookie was set
