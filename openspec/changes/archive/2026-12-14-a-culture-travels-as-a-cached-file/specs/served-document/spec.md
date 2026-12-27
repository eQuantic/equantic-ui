## MODIFIED Requirements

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
