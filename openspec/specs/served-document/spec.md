# served-document Specification

## Purpose
What the server writes in the document of a page, from the shell's template, and how that document is
sent: each value written once, and nothing a visitor's page carries kept by a cache.

## Requirements

### Requirement: A value the document writes is never read as template

The server SHALL fill each placeholder of the document's template once, from the template alone: text a
variable wrote, the server-rendered markup and what a visitor typed in it included, SHALL be written as
it came, and a `{{Name}}` inside it SHALL NOT be replaced. A placeholder of the template with no
variable SHALL stay as it is.

#### Scenario: A placeholder in a page's own text

- **WHEN** a page's server data holds text that reads like one of the template's placeholders, drawn in a
  `TextEntry`
- **THEN** the served field's `value` is that text as it came, and the page's state is written in its
  script and nowhere else

#### Scenario: A value holding other placeholders

- **WHEN** a template `<p>{{A}}</p><i title="{{B}}"></i>{{C}}{{Missing}}` is rendered with `A` =
  `{{B}}{{C}}`, `B` = `{{A}}` and `C` = `c`
- **THEN** it writes `<p>{{B}}{{C}}</p><i title="{{A}}"></i>c{{Missing}}`

### Requirement: A page's answer is never stored

Every answer of a page's route SHALL be sent with `Cache-Control: no-store`: the document, whether the
page is rendered on the server or not, the not-found and the error documents, and the page's state a
client navigation asks for.

#### Scenario: A page rendered on the server and one that is not

- **WHEN** a page is requested from an app with server rendering on, and from one with it off
- **THEN** both documents are sent `no-store`, where they were sent with no `Cache-Control`

#### Scenario: A path that matches nothing

- **WHEN** a path no page declares is requested
- **THEN** the not-found document is sent `no-store`

#### Scenario: A navigation's state

- **WHEN** a page's route is asked for its state by a client navigation
- **THEN** the JSON is sent `no-store`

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
