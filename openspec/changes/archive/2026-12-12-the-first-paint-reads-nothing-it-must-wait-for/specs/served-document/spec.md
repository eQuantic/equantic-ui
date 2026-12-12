## MODIFIED Requirements

### Requirement: What every page carries alike is linked, not written into the document

The server SHALL answer the shell's frame rules, the faces the theme ships and the theme's stylesheet as one file per
theme mode, and the data of a theme the runtime does not carry as a classic script, each at
`/_equantic/shell/<hash>.<css|js>`, where the hash is of the file's text, with `Cache-Control: public,
max-age=31536000, immutable` and the response compression the app's other static text takes. A page's document SHALL
link the theme's script before the boot module, and SHALL NOT carry that script's text. A document SHALL carry the
stylesheet of the mode it paints in, unless the app chose `UseLinkedShellStylesheet()` and the request's `eq-shell`
cookie names that file's hash. In that case the document SHALL link the file from its head and carry no text of it.
Every instance of an app SHALL answer every address any of its instances links, and an address none of them writes
SHALL be not found.

#### Scenario: A page and its stylesheet

- **WHEN** a page of an app that chose `UseLinkedShellStylesheet()` is requested with the cookie its first page was
  sent, and then the stylesheet its head links
- **THEN** the document carries no theme stylesheet of its own, and the linked file holds the frame's rules, then the
  faces, then the theme's stylesheet, answered `immutable` and, to a browser that accepts Brotli, compressed

#### Scenario: A theme the runtime does not carry

- **WHEN** an app with `UseTheme(MaterialTheme.Instance)` serves a page
- **THEN** the page links `/_equantic/shell/<hash>.js` before its boot module, and the file sets `window.__EQ_THEME__`
  to the theme's serialization

#### Scenario: An address nothing wrote

- **WHEN** `/_equantic/shell/0123456789abcdef.css` is requested
- **THEN** it is not found

### Requirement: The dashboard's documents are held to their recorded size

Every route the dashboard sample declares SHALL have the size in bytes of its document, asked for in English, recorded
in a file of its own under `tests/eQuantic.UI.Server.Tests/Budgets/documents/`. The sample keeps the default, so each
record holds the shell's stylesheet the document carries. A document SHALL fail its check when it is more than 1% larger
than its record or more than 5% smaller, and when a declared route has no record or a record names a route the sample
no longer declares. `EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write every route's record as it is.

#### Scenario: A page grows

- **WHEN** a change grows what every document carries, the shell's stylesheet included
- **THEN** every route's check fails, naming its bytes and its record, until the records are written again

## ADDED Requirements

### Requirement: A page's first paint waits for nothing its document does not carry

By default, every document SHALL carry the shell's stylesheet in a `<style>` element of its head, with the request's
nonce under a policy. It SHALL NOT link the file, set the `eq-shell` cookie, or vary by any cookie for it. No document
SHALL hold, before its app's content ends, a stylesheet link whose media can match. Nor SHALL it hold a script with a
source that is neither deferred, asynchronous nor a module.

#### Scenario: Every route by default

- **WHEN** any route of the dashboard is requested, with no cookie and with an `eq-shell` cookie naming its sheet
- **THEN** its head carries the shell's stylesheet in a style element, it holds no render-blocking stylesheet link or
  script before its content ends, it links no `/_equantic/shell/<hash>.css`, and it sets no cookie

### Requirement: An app may link the shell's stylesheet on every page after the first

An app that calls `UseLinkedShellStylesheet()` SHALL be served as follows. A request with no `eq-shell` cookie, or one
whose cookie names another file, SHALL be sent the stylesheet's text in a `<style>` element of the head, byte for byte
the file. After the page's content, the document SHALL fetch that file with a
`<link rel="stylesheet" media="not all">`, which applies to nothing and blocks nothing. The response SHALL set
`eq-shell` to the file's hash (`HttpOnly`, `SameSite=Lax`, at the app's path base, kept a year). A request whose
cookie names the file SHALL be sent `<link rel="stylesheet" href="/_equantic/shell/<hash>.css">` in the head, with no
style element of the shell's, no fetch after its content and no `Set-Cookie` for it. When the app's cookie consent
policy does not allow the cookie, the server SHALL write neither the cookie nor the fetch, and every page SHALL carry
the text.

#### Scenario: A first visit

- **WHEN** a page of such an app is requested with no cookie
- **THEN** its head carries the shell's stylesheet, nothing blocks its first paint, the file it fetches after its
  content is the text it carries, and the response sets `eq-shell` to that file's hash

#### Scenario: The next page

- **WHEN** another page is requested with the cookie the first was sent
- **THEN** the one render-blocking request it holds is the link to that file

#### Scenario: A cookie for another sheet

- **WHEN** a page is requested with `eq-shell=0123456789abcdef`
- **THEN** it is served as a first visit, and the cookie is set to the sheet it paints from

#### Scenario: Consent not given

- **WHEN** such an app under `UseCookiePolicy` with consent needed serves a page to a visitor who has not given it
- **THEN** the page carries the shell's stylesheet, fetches nothing after its content and sets no cookie
