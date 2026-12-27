## MODIFIED Requirements

### Requirement: The app states its own sources in C# and per environment

The app SHALL state the origins its own code connects to and is framed by, report-only and a report
endpoint through `ContentSecurityPolicyBuilder`, and the same through `Eq:ContentSecurityPolicy`
in configuration. The two SHALL add up, the configuration's report endpoint SHALL win, and a source
that is not `scheme://host[:port][/path]` (a host may start with `*.`) SHALL stop the app at start.

#### Scenario: Code and configuration together

- **WHEN** `Program.cs` allows connections to `https://api.example.com` and framing by `https://partner.example.com`, and configuration sets `ReportOnly`, a connect source `wss://*.live.example.com` and a report URI
- **THEN** the page carries `Content-Security-Policy-Report-Only` with both connect sources, the framing partner and the configuration's report URI

#### Scenario: A source that is a policy string

- **WHEN** configuration sets a connect source `https://api.example.com; script-src *`
- **THEN** the app does not start, and the failure names the source
