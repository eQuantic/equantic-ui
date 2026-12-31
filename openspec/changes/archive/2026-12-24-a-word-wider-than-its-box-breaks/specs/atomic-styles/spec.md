## ADDED Requirements

### Requirement: A declaration the stylesheet selects by has its name first

A rule of the theme's stylesheet MAY select an element by a declaration the element says, and SHALL name it by the class
that declaration has on every page. The declarations it selects by SHALL be a list both producers hold, and each SHALL own
the name its hash proposes before a page names anything: a key of any other declaration that hashes to the name SHALL take
its next one, whichever the page draws first. A rule that asks for the class of a declaration that is not on the list SHALL
fail when the stylesheet is written.

#### Scenario: An image source that hashes to the name of a width

- **WHEN** a render writes an image source whose declaration hashes to the name of `width:100%`, and then, on another
  element, `width:100%`
- **THEN** the second element carries the name the stylesheet selects a filled width by, the first carries another, and the
  runtime names the two as the server did
