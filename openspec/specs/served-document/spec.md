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
`/_equantic/shell/<hash>.<css|js>`, and a named format culture's data as a classic script at
`/_equantic/shell/culture.<name>.<hash>.js`, where the hash is of the file's text, with `Cache-Control: public,
max-age=31536000, immutable` and the response compression the app's other static text takes. A page's document SHALL
link the theme's script and its format culture's script from its head, deferred, so each is fetched beside the
modules and runs after the parse and before the boot module, and SHALL NOT carry either script's text. A document SHALL carry the
stylesheet of the mode it paints in, unless the app chose `UseLinkedShellStylesheet()` and the request's `eq-shell`
cookie names that file's hash. In that case the document SHALL link the file from its head and carry no text of it.
Every instance of an app SHALL answer every address any of its instances links, a culture's for any culture .NET
knows, and an address none of them writes SHALL be not found. A culture's address whose hash is not the one an instance
writes for that culture (another instance read the culture from other ICU data) SHALL be answered with the instance's
own file for the culture, with `Cache-Control: no-cache`.

#### Scenario: A page and its stylesheet

- **WHEN** a page of an app that chose `UseLinkedShellStylesheet()` is requested with the cookie its first page was
  sent, and then the stylesheet its head links
- **THEN** the document carries no theme stylesheet of its own, and the linked file holds the frame's rules, then the
  faces, then the theme's stylesheet, answered `immutable` and, to a browser that accepts Brotli, compressed

#### Scenario: A theme the runtime does not carry

- **WHEN** an app with `UseTheme(MaterialTheme.Instance)` serves a page
- **THEN** the page's head links `/_equantic/shell/<hash>.js` with `defer`, and the file sets `window.__EQ_THEME__`
  to the theme's serialization

#### Scenario: A page in a named culture

- **WHEN** a page renders in pt-BR, and another instance of the app is asked for the culture script the page links
- **THEN** the page's head links `/_equantic/shell/culture.pt-BR.<hash>.js` with `defer` and the page carries none of
  pt-BR's format data, and the other instance answers the file, which sets `window.__EQ_CULTURE_FORMAT__` to pt-BR's
  name and format

#### Scenario: A culture's address under another instance's hash

- **WHEN** `/_equantic/shell/culture.pt-BR.0123456789abcdef.js` is requested, a hash the instance does not write
- **THEN** the instance answers its own pt-BR file, with `Cache-Control: no-cache`

#### Scenario: An address nothing wrote

- **WHEN** `/_equantic/shell/0123456789abcdef.css`, `/_equantic/shell/culture.xx-XX.0123456789abcdef.js` and
  `/_equantic/shell/culture.pt-BR.0123.js` are requested
- **THEN** each is not found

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
in a file of its own under `tests/eQuantic.UI.Server.Tests/Budgets/documents/`. The sample keeps the default, so each
record holds the shell's stylesheet the document carries. A document SHALL fail its check when it is more than 1% larger
than its record or more than 5% smaller, and when a declared route has no record or a record names a route the sample
no longer declares. `EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write every route's record as it is.

#### Scenario: A page grows

- **WHEN** a change grows what every document carries, the shell's stylesheet included
- **THEN** every route's check fails, naming its bytes and its record, until the records are written again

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

### Requirement: The document asks the browser for the system's text size

The document every page is served in SHALL carry `<meta name="text-scale" content="scale">`, before
its viewport tag, so a browser that supports the opt-in sets the root's font size from the system's
text size and stops enlarging text by its own heuristics. An app SHALL write nothing for it. A
browser that does not know the tag SHALL ignore it, and the page SHALL then follow the browser's own
font size.

#### Scenario: A served page

- **WHEN** the server renders any page of an app
- **THEN** its head holds `<meta name="text-scale" content="scale">` once, before `<meta name="viewport"`

#### Scenario: Chrome on Android at a larger font size

- **WHEN** a served page is opened in Chrome 146 or later on an Android device whose font size is set above the default
- **THEN** the root's computed font size is above 16px, and a Body text under Photon's theme is larger than 17px by the same ratio, up to the role's ceiling
