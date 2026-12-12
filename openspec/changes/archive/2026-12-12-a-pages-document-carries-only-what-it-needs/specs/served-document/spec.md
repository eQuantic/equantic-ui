## ADDED Requirements

### Requirement: What every page carries alike is linked, not written into the document

The server SHALL answer the shell's frame rules, the faces the theme ships and the theme's stylesheet as one file per
theme mode, and the data of a theme the runtime does not carry as a classic script, each at
`/_equantic/shell/<hash>.<css|js>`, where the hash is of the file's text, with `Cache-Control: public,
max-age=31536000, immutable` and the response compression the app's other static text takes. A page's document SHALL
link the stylesheet of the mode it paints in from its head, and the theme's script before the boot module, and SHALL
carry neither text itself. Every instance of an app SHALL answer every address any of its instances links, and an
address none of them writes SHALL be not found.

#### Scenario: A page and its stylesheet

- **WHEN** a page of an app is requested, and then the stylesheet its head links
- **THEN** the document carries no theme stylesheet of its own, and the linked file holds the frame's rules, then the
  faces, then the theme's stylesheet, answered `immutable` and, to a browser that accepts Brotli, compressed

#### Scenario: A theme the runtime does not carry

- **WHEN** an app with `UseTheme(MaterialTheme.Instance)` serves a page
- **THEN** the page links `/_equantic/shell/<hash>.js` before its boot module, and the file sets `window.__EQ_THEME__`
  to the theme's serialization

#### Scenario: An address nothing wrote

- **WHEN** `/_equantic/shell/0123456789abcdef.css` is requested
- **THEN** it is not found

### Requirement: The template's comments stay in the template

`HtmlTemplateEngine` SHALL drop every `{{!-- … --}}` of a template, with the line it stands on when it stands alone,
before rendering it, and the shell's template SHALL write its explanations that way, so a document carries no comment
of the template's. The shell SHALL write `window.__EQ_DEV__` only in Development, and `class` on `<html>` only when the
app set one.

#### Scenario: A served page

- **WHEN** a page is served in Production
- **THEN** its document holds no `<!--` the template wrote, and no `__EQ_DEV__`

### Requirement: The dashboard's documents are held to their recorded size

Every route the dashboard sample declares SHALL have the size in bytes of its document, asked for in English, recorded
in a file of its own under `tests/eQuantic.UI.Server.Tests/Budgets/documents/`. A document SHALL fail its check when it
is more than 1% larger than its record or more than 5% smaller, and when a declared route has no record or a record
names a route the sample no longer declares. `EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write every route's record as it is.

#### Scenario: A page grows

- **WHEN** a change brings back the theme's stylesheet into every document
- **THEN** every route's check fails, naming its bytes and its record, until the records are written again
