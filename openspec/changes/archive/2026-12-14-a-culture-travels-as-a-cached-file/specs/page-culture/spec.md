## MODIFIED Requirements

### Requirement: The format culture travels with every page

The server SHALL hand every page it renders the request's format culture: the number symbols, separators, group sizes,
digits and patterns, and the date patterns, separators, era, first day of the week and names the browser reads, from
.NET's own `NumberFormatInfo` and `DateTimeFormatInfo`, whether or not the app has a string to translate. A named
culture's data SHALL travel in the file the shell links for it, which sets `window.__EQ_CULTURE_FORMAT__` to the
culture's name and format, and `window.__EQ_CULTURE__` SHALL name the culture and carry no `format`. A request culture
whose data is not the data .NET ships under its name (one the app changed, a user override) SHALL link no file, and its
data SHALL travel in `__EQ_CULTURE__.format`, as the server formatted with it. Boot SHALL install
the data before hydration when its name is the page's format culture. The invariant culture's format, which the runtime
boots in and installs for a format culture with no name, SHALL be neither written nor linked. A culture switch with no
reload SHALL fetch the same data for the culture it switches to from `/_equantic/culture/{name}.json`, and a name .NET
does not know SHALL be not found.

#### Scenario: An app with no string catalog

- **WHEN** a page renders in pt-BR for an app that has no `.resx`
- **THEN** the page links pt-BR's culture file, `__EQ_CULTURE__` carries no `format`, and the hydrated page writes
  `1,5` where the server wrote `1,5`

#### Scenario: A culture the app changed

- **WHEN** a page renders in a pt-BR culture whose currency symbol the app set to `BRL`
- **THEN** the page links no culture file, and `__EQ_CULTURE__.format` carries `BRL`

#### Scenario: The invariant culture

- **WHEN** a page renders in the invariant culture
- **THEN** `__EQ_CULTURE__` names an empty format culture and carries no `format`, no culture file is linked, and the
  hydrated page writes `1,234.50` where the server wrote it

#### Scenario: A culture switch

- **WHEN** `/_equantic/culture/de-DE.json` and `/_equantic/culture/xx-XX.json` are requested
- **THEN** the first answers de-DE's format document and the second is not found
