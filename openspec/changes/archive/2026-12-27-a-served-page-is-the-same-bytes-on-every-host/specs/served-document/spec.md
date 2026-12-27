## ADDED Requirements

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
