## ADDED Requirements

### Requirement: A wiki section is written on the page of its kind

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, which wiki page a
section goes on now that the longest pages are split: Components SHALL hold the component model, a base
of the app's own and the catalog; what the components share SHALL go on Interaction and Accessibility,
Fields and Styles, Lists and Data, or Layout, Links and Overlays, by its kind; and Code Editor and Photon
SHALL say what an app writes, with how each draws on Code Editor Internals and Photon Engine Internals.
It SHALL say that a wiki branch cut before a page was split carries its change, whole and in every
language, to the page its section moved to.

#### Scenario: A session documents a component's keyboard behaviour

- **WHEN** a pull request documents how a component answers the keyboard or what a screen reader hears
- **THEN** its section goes on Interaction and Accessibility, in the five languages, and not on Components

#### Scenario: A branch cut before the split rebases on master

- **WHEN** a wiki branch that edited a section of Components which moved, as
  `feat/buttons-fields-and-revealed-actions-take-the-developers-glyph` edited what a list row and a
  dialog show in place of a string, rebases on master
- **THEN** the rebase conflicts on Components, and its change goes on the page the agreement names for
  the section, Interaction and Accessibility, whole and in every language

#### Scenario: A page grows a section about how the SDK draws

- **WHEN** a pull request documents how the code editor or Photon draws, measures or lays out
- **THEN** the section goes on Code Editor Internals or Photon Engine Internals, and the guide page keeps
  what an app writes
