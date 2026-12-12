## MODIFIED Requirements

### Requirement: An app's own CSS comes after the SDK's

The head SHALL link the shell's stylesheet, which holds the framework's invariants and then the theme's stylesheet,
then hold the CSS the app adds with `HtmlShellOptions.AddStyles`, then the app's head tags, so an app's rule wins every
tie with the SDK's. `AddStyles` SHALL append, and nothing an app writes SHALL replace the SDK's rules.

#### Scenario: An app overrides the body

- **WHEN** an app adds `body { background: white; }` with `AddStyles`
- **THEN** the rule comes after the link to the shell's stylesheet in the head, and the body is white

## ADDED Requirements

### Requirement: A theme the runtime already carries crosses no data

The server SHALL send a theme's data to the browser only when its serialization differs from Photon's, which the
runtime carries as its own: an app that chose `PhotonTheme.Instance`, like one that chose none, SHALL be served no
`window.__EQ_THEME__`, and its pages SHALL hydrate with the colours, faces and shapes the server drew.

#### Scenario: An app that chose Photon

- **WHEN** an app calls `UseTheme(PhotonTheme.Instance)` and serves a page
- **THEN** the document neither writes nor links `window.__EQ_THEME__`
