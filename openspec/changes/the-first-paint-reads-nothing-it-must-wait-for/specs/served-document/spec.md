## MODIFIED Requirements

### Requirement: What every page carries alike is linked, not written into the document

The server SHALL answer the shell's frame rules, the faces the theme ships and the theme's stylesheet as one file per
theme mode, and the data of a theme the runtime does not carry as a classic script, each at
`/_equantic/shell/<hash>.<css|js>`, where the hash is of the file's text, with `Cache-Control: public,
max-age=31536000, immutable` and the response compression the app's other static text takes. A page's document SHALL
link the stylesheet of the mode it paints in from its head when the request's `eq-shell` cookie names that file's hash,
and SHALL then carry no text of it. It SHALL link the theme's script before the boot module, and SHALL NOT carry that
script's text. Every instance of an app SHALL answer every address any of its instances links, and an address none of
them writes SHALL be not found.

#### Scenario: A page and its stylesheet

- **WHEN** a page of an app is requested with the cookie a first visit was sent, and then the stylesheet its head links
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

Every route the dashboard sample declares SHALL have the size in bytes of its document, asked for in English by a
browser on its first visit, with no cookie, recorded in a file of its own under
`tests/eQuantic.UI.Server.Tests/Budgets/documents/`. That document is the shell's stylesheet plus what a later page
carries, so its record holds both. A document SHALL fail its check when it is more than 1% larger than its record or
more than 5% smaller, and when a declared route has no record or a record names a route the sample no longer declares.
`EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write every route's record as it is.

#### Scenario: A page grows

- **WHEN** a change grows what every document carries, the shell's stylesheet included
- **THEN** every route's check fails, naming its bytes and its record, until the records are written again

## ADDED Requirements

### Requirement: A page's first paint waits for nothing its document does not carry

A browser without the shell's stylesheet SHALL be sent its text in a `<style>` element of the document's head. That is
a request with no `eq-shell` cookie, or one whose cookie names another file. The text SHALL be the linked file's,
byte for byte, and SHALL carry the request's nonce under a policy. The document SHALL fetch that file after the page's
content with a `<link rel="stylesheet" media="not all">`, which applies to nothing and blocks nothing. The response
SHALL set the `eq-shell` cookie to the file's hash (`HttpOnly`, `SameSite=Lax`, at the app's path base, kept a year).
When the app's cookie consent policy does not allow the cookie, the server SHALL write neither the cookie nor the fetch,
and every page SHALL carry the text. No document a first visit receives SHALL hold a stylesheet link whose media can
match, nor a script with a source that is neither deferred, asynchronous nor a module, before its app's content ends.

#### Scenario: A first visit

- **WHEN** any route of the dashboard is requested with no cookie
- **THEN** its head carries the shell's stylesheet in a style element, it holds no render-blocking stylesheet link or
  script before its content ends, and the response sets `eq-shell` to the hash of the file it fetches after its content

#### Scenario: The next page

- **WHEN** another route is requested with the cookie the first was sent
- **THEN** its head links `/_equantic/shell/<hash>.css`, it carries no style element of the shell's, no fetch after its
  content, and no `Set-Cookie` for `eq-shell`

#### Scenario: A cookie for another sheet

- **WHEN** a page is requested with `eq-shell=0123456789abcdef`
- **THEN** it is served as a first visit, and the cookie is set to the sheet it paints from

#### Scenario: Consent not given

- **WHEN** an app under `UseCookiePolicy` with consent needed serves a page to a visitor who has not given it
- **THEN** the page carries the shell's stylesheet, fetches nothing after its content and sets no cookie
