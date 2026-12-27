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
stylesheet of the mode it paints in, unless the app set `LinkedShellStylesheet` and the request's `eq-shell`
cookie names that file's hash. In that case the document SHALL link the file from its head and carry no text of it.
Every instance of an app SHALL answer every address any of its instances links, a culture's for any culture .NET
knows, and an address none of them writes SHALL be not found. A culture's address whose hash is not the one an instance
writes for that culture (another instance read the culture from other ICU data) SHALL be answered with the instance's
own file for the culture, with `Cache-Control: no-cache`.

#### Scenario: A page and its stylesheet

- **WHEN** a page of an app that set `LinkedShellStylesheet` is requested with the cookie its first page was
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
record holds the shell's stylesheet the document carries. A change that moves a document SHALL record what it moved in a
delta of its own, `Budgets/documents/changes/<branch>.json`: `deltaBytes`, the bytes every route moved by, `routes`,
each route that moved by something else with its own bytes, and `bought`, what the bytes bought. A route's budget SHALL
be its record plus what each delta says of it. The record of a page added since the last release SHALL be the page's
whole size, and SHALL name in `holds` the changes whose deltas that size holds, its own included, which the budget and
the fold leave out. A document SHALL fail its check when it is more than 1% larger than its budget or more than 5%
smaller, and when a declared route has no record or a record names a route the sample no longer declares. A delta that
says nothing it bought, or records no bytes, SHALL fail.

`EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write the change's own delta: what each page weighs over what the commit the change
is measured from serves for it, that commit's own sample built and run. The commit SHALL be `EQ_DOCUMENT_BASE`, or the
branch's fork from `origin/main`. It SHALL NOT write a record another change wrote. It SHALL refuse on `main` or a
detached HEAD unless `EQ_BUDGET_CHANGE` names the change, and refuse a delta without `EQ_DOCUMENT_BOUGHT`. It SHALL
write the record of a page the change adds, and remove the record of a route the sample no longer declares.
`scripts/fold-document-budget.sh` SHALL add to each record every delta it does not hold, and remove the deltas and what
the records say they hold, and SHALL write nothing when one file is not a delta.

#### Scenario: A page grows

- **WHEN** a change grows what every document carries, the shell's stylesheet included
- **THEN** every route's check fails, naming its bytes and its budget, until the change records its delta, which says the
  bytes once and writes no record

#### Scenario: Two changes grow every document

- **WHEN** two branches each grow what every document carries, and each records its delta
- **THEN** they merge with no conflict in either order, and each route's budget is its record and both deltas

#### Scenario: A document grows past its deltas

- **WHEN** a document is more than 1% over its record and every delta
- **THEN** its check fails, naming its bytes, its budget and its record

#### Scenario: A page is added while another change grows the shell

- **WHEN** a change adds a page and records it, with a delta of 40 bytes a document already on `main`
- **THEN** the page's record is its whole size and names the delta it holds, so its budget is what it weighs, and still is
  after a release folds that delta while the change is open

#### Scenario: Main moved with no delta

- **WHEN** `main` serves every page 3% under its record, with no delta, and two branches each add a few bytes and record them
- **THEN** each delta is the branch's own few bytes, and every page is inside its budget after both land

#### Scenario: A release folds the documents' deltas

- **WHEN** the fold runs over records of 1,000 bytes for `/` and 5,000 for `/sheet`, a delta of 743 bytes a document with
  800 for `/sheet`, a delta of 0 with -100 for `/sheet`, and a delta of 5 bytes a document
- **THEN** the records are 1,748 and 5,705, and the deltas are gone
- **AND** a page recorded at 2,743 bytes that holds the first of them is 2,748, and names none any more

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

An app that sets `LinkedShellStylesheet` SHALL be served as follows. A request with no `eq-shell` cookie, or one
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

### Requirement: What a server sends is the same bytes whatever it runs on

A line of what the server writes, the theme's stylesheet, the rules of the faces a theme ships and a page's markup in its
readable form included, SHALL end with one `\n`, whatever operating system the server runs on. A project that writes what a
server sends SHALL take no line end from its host.

#### Scenario: One app on Windows and on Linux

- **WHEN** the same page of the same app is served from Windows and from Linux
- **THEN** both documents are the same bytes, where the one from Windows carried 287 more, and both link the theme's
  stylesheet by one name

#### Scenario: A line end taken from the host

- **WHEN** a project that writes what a server sends calls `StringBuilder.AppendLine` or reads `Environment.NewLine`
- **THEN** the test that reads its source fails and names the line, on a Mac and on Linux as on Windows
