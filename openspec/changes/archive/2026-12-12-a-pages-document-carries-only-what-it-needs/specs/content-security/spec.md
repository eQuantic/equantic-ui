## MODIFIED Requirements

### Requirement: Every script and style the shell writes carries the request's nonce

When the app turned the policy on, the server SHALL make one nonce for each request that serves a page, 128 bits from
a cryptographic random source, and SHALL write it as the `nonce` attribute of every `<script>`, every `<style>` element
and every `<link rel="stylesheet">` the shell writes: the template's own, the app's CSS, every head tag, and every asset
a page declares. Two requests SHALL NOT carry the same nonce. An element that is not a script, a style or a stylesheet
link SHALL NOT carry it. A head element SHALL be given to the shell as an `HtmlTag`, so the shell writes its
attributes. When the app writes no policy, nothing reads a nonce, and the shell SHALL write none.

#### Scenario: A page with GTM, the app's CSS and a head script

- **WHEN** an app with `UseContentSecurityPolicy()`, `UseGtm(...).WithConsent()`, `AddStyles`, `AddScript` and an
  inline head tag serves a page, in Production or in Development, rendered on the server or not
- **THEN** every `<script>` and `<style>` start tag and every stylesheet link of the document
  carries one and the same nonce

#### Scenario: A page's own assets

- **WHEN** a page declares an inline script and an inline style through `IRequireAssets`
- **THEN** both are written with the request's nonce

#### Scenario: Two requests

- **WHEN** the same page is requested twice
- **THEN** the two documents carry different nonces, each 16 bytes in base64

#### Scenario: An app with no policy

- **WHEN** the same app without `UseContentSecurityPolicy()` serves the page
- **THEN** no element of the document carries a `nonce`, and no policy header is written
