## MODIFIED Requirements

### Requirement: The format culture travels with every page

The server SHALL write the request's format culture on every page it renders
(`window.__EQ_CULTURE__.format`): the number symbols, separators, group sizes, digits and patterns, and
the date patterns, separators, era, first day of the week and names the browser reads, from .NET's own
`NumberFormatInfo` and `DateTimeFormatInfo`, whether or not the app has a string to translate. Boot SHALL
install it before hydration. The invariant culture's format, which the runtime boots in and installs for a format
culture with no name, SHALL NOT be written. A culture switch with no reload SHALL fetch the same document for the
culture it switches to from `/_equantic/culture/{name}.json`, and a name .NET does not know SHALL be
not found.

#### Scenario: An app with no string catalog

- **WHEN** a page renders in pt-BR for an app that has no `.resx`
- **THEN** `__EQ_CULTURE__` carries pt-BR's format data, and the hydrated page writes `1,5` where the
  server wrote `1,5`

#### Scenario: The invariant culture

- **WHEN** a page renders in the invariant culture
- **THEN** `__EQ_CULTURE__` names an empty format culture and carries no `format`, and the hydrated page writes
  `1,234.50` where the server wrote it

#### Scenario: A culture switch

- **WHEN** `/_equantic/culture/de-DE.json` and `/_equantic/culture/xx-XX.json` are requested
- **THEN** the first answers de-DE's format document and the second is not found
