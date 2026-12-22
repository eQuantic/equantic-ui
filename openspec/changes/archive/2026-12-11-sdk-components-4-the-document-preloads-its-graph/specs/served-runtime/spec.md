## ADDED Requirements

### Requirement: The document preloads the modules its page reaches

The server SHALL write, in a page's document, one `modulepreload` link per module of the core's
closure and of the page's and the layout's static module graph, read from the graph the app's build
wrote, each carrying the page's nonce. No module SHALL be preloaded that the page's graph does not
reach.

#### Scenario: The code page's graph is fetched in one round

- **WHEN** `/code` is loaded first in a browser
- **THEN** every module of its graph is requested before the page's module has evaluated, and the
  page's content security policy reports no violation
