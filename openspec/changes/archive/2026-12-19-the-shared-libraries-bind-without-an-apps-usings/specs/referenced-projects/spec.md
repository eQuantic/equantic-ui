## ADDED Requirements

### Requirement: The SDK's shared libraries bind the same in any app

Every source the SDK puts in an app's compilation beside the app's own, the shared components, the charts, the
spreadsheets and each icon pack's catalog, SHALL bind with the usings its own file states, never with the app's. An app
SHALL build whether its implicit usings are on or off, and no build SHALL report an error in a library's code that the
library's own build does not. Each such library's project SHALL turn implicit usings off, so its own build fails on a
file that names a type of the implicit set without its using.

#### Scenario: An app with implicit usings off

- **WHEN** a web app with `ImplicitUsings` off is built through the SDK, the spreadsheet library included
- **THEN** it builds, and eqc reports nothing in the spreadsheet library's `new string('#', …)`

#### Scenario: A library file that forgets a using

- **WHEN** a file of one of these libraries names `List<>` or `Math` without its using
- **THEN** that library's own build fails, and so does the test that compiles every such source with no global using
