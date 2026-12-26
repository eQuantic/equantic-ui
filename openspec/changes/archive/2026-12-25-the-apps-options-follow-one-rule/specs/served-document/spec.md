## MODIFIED Requirements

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
