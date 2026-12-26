# served-assets Specification

## Purpose
How an app on `AddUI` hands the browser what every page loads, its runtime and its modules: in the
encoding the browser accepts, with no line of the developer's, and what answers one user compressed only for a request
that carries no credential.

## Requirements

### Requirement: What an app serves is compressed with no line of the developer's

An app on `AddUI` SHALL answer its runtime and its modules in the encoding the browser accepts, Brotli or Gzip, and a
browser that accepts neither SHALL get the plain file. The developer SHALL write nothing for it. What every user
receives alike (scripts, styles, SVG, wasm) SHALL be compressed whatever the request carries. What answers one user (a
page's HTML, a JSON answer, XML, plain text) SHALL be compressed only when its request is anonymous, and SHALL go out as
it is for any other request.

#### Scenario: The runtime

- **WHEN** a browser asks for `/_equantic/runtime.js` with `Accept-Encoding: br`
- **THEN** the response says `Content-Encoding: br`, and decompresses to the bytes a plain request gets

#### Scenario: A module

- **WHEN** a browser asks for a page's module with `Accept-Encoding: gzip`
- **THEN** the response says `Content-Encoding: gzip`, and decompresses to the module

#### Scenario: No encoding

- **WHEN** a browser accepts no encoding
- **THEN** it gets the plain file

#### Scenario: What answers one user

- **WHEN** a browser asks for a page's HTML or a JSON answer with `Accept-Encoding: br` and a cookie that holds the
  user's secret
- **THEN** the response carries no `Content-Encoding`, so the secret beside text the request put there is never
  measured through a compressed length

#### Scenario: The runtime for a signed-in user

- **WHEN** a browser asks for the runtime with `Accept-Encoding: br`, a cookie and an `Authorization` header
- **THEN** the response says `Content-Encoding: br`

### Requirement: What answers an anonymous request is compressed

A request SHALL be anonymous when it carries no `Authorization` header, no client certificate, no identity the app's
authentication found, and no cookie but those known to hold no secret. An answer to an anonymous request SHALL be
compressed in the encoding the browser accepts. The cookies known to hold no secret SHALL be the theme cookie by the
name the app configured, `eq-density`, `eq-consent`, `__Host-eq-consent`, `eq-shell`, `.AspNetCore.Culture`, ASP.NET
Core's consent cookie by the name the app configured, the ones an integration declares and the ones the app declares.
Every other cookie SHALL make the request carry a credential. The decision SHALL NOT read the request's scheme.

#### Scenario: A page a crawler asks for

- **WHEN** a request with `Accept-Encoding: br` and no cookie asks for a page
- **THEN** the response says `Content-Encoding: br` and decompresses to the page

#### Scenario: A page asked for with a credential

- **WHEN** the same page is asked for with a cookie the SDK does not know, with an `Authorization` header, or by a
  request the app's authentication signs in
- **THEN** the response carries no `Content-Encoding`

#### Scenario: The SDK's own cookies

- **WHEN** a page is asked for with the theme, density, consent, shell and culture cookies and ASP.NET Core's consent
  cookie, and nothing else
- **THEN** the response says `Content-Encoding: br`

#### Scenario: An action's JSON

- **WHEN** an anonymous request and a request with the user's cookie call the same action
- **THEN** the first answer says `Content-Encoding: br` and the second carries none

### Requirement: An integration and the app declare the cookies that hold no secret

`UseGtm` SHALL declare the cookies Google's tags write on the app's site (`_ga`, `_ga_*`, `_gid`, `_gat*`, `_dc_gtm_*`,
`_gcl_*`). `CompressionBuilder.AllowCookies` SHALL declare a cookie's name, or a family of names when it ends in `*`,
compared as written. It SHALL refuse an empty name, a name with a space, `;`, `,`, `=` or `"`, a `*` before the end,
`*` alone, a family with fewer than three characters before its `*` or whose stem is no more than `__Host-` or
`__Secure-`, and a name that covers a cookie whose name starts with `.AspNetCore.`, except `.AspNetCore.Culture`, or
`eq-uploads`.

#### Scenario: Google's cookies

- **WHEN** an app with `UseGtm` is asked for a page with `_ga`, `_ga_<id>`, `_gid` and `_gcl_au`, and an app without it
  is asked the same
- **THEN** the first response says `Content-Encoding: br` and the second carries none

#### Scenario: A cookie the app declares

- **WHEN** an app that declared `ab-variant` and `_hj*` is asked for a page with `ab-variant` and `_hjid`, and then with
  `ab-variant` and a cookie it did not declare
- **THEN** the first response is compressed and the second is not

#### Scenario: A declaration that covers a credential

- **WHEN** the app declares `.AspNetCore.Cookies`, `.AspNetCore.*`, `eq-*`, `_*`, `__Host-*` or `*`
- **THEN** the declaration throws, naming why

### Requirement: An app that admits by network address compresses no answer

`CompressionBuilder.AssetsOnly` SHALL leave every answer as it is, whatever its request carries, and SHALL leave what
every user receives alike compressed.

#### Scenario: AssetsOnly

- **WHEN** an app with `AssetsOnly()` is asked for a page and an action by an anonymous request, and for the runtime
- **THEN** the page and the action carry no `Content-Encoding`, and the runtime says `Content-Encoding: br`

### Requirement: The rule holds however the app configures ASP.NET's compression

`AddUI` SHALL put its decision in place of ASP.NET Core's own `ResponseCompressionProvider` wherever that was
registered by its type, and a later `AddResponseCompression` SHALL NOT replace it. `ResponseCompressionOptions.MimeTypes`
SHALL list what every user receives alike and no answer, so a provider `AddUI` could not replace compresses no answer.
A media type the app adds to it SHALL be compressed only for an anonymous request.

#### Scenario: Compression registered before AddUI

- **WHEN** an app calls `AddResponseCompression()` before `AddUI` and a page is asked for with the user's cookie
- **THEN** the response carries no `Content-Encoding`

#### Scenario: A provider of the app's own

- **WHEN** an app registers ASP.NET's provider through a factory after `AddUI`, and a page and an action are asked for
  with the user's cookie
- **THEN** neither response carries a `Content-Encoding`, and the runtime says `Content-Encoding: br`

#### Scenario: Media types widened after AddUI

- **WHEN** an app sets `MimeTypes` to ASP.NET's defaults and SVG after `AddUI`, and a page and an action are asked for
  with the user's cookie
- **THEN** neither response carries a `Content-Encoding`, and the page asked for anonymously says `Content-Encoding: br`

### Requirement: A document leaves smaller in Brotli than in gzip

The Brotli an answer leaves in SHALL be written at `CompressionLevel.Optimal`, so a document written to the response in
pieces leaves smaller in Brotli than in gzip.

#### Scenario: Every route of the dashboard

- **WHEN** every route of the dashboard sample is asked for anonymously with `Accept-Encoding: br` and with
  `Accept-Encoding: gzip`
- **THEN** each Brotli answer is smaller than its gzip answer, and both decode to the document

### Requirement: What a build wrote once is compressed once

A module of the runtime's set, and a module of a published app, SHALL be answered with a copy compressed when it was
built or published, at the best level of the encoding, and SHALL NOT be compressed again for a request. The answer SHALL
say `Vary: Accept-Encoding`, and SHALL be in the encoding the request prefers, Brotli where it prefers none. A copy SHALL
be sent only when it decompresses to the module it stands for. A module without such a copy, as in an app that is not
published, SHALL be compressed as it is answered.

#### Scenario: The runtime's core

- **WHEN** a browser asks for a file of the core with `Accept-Encoding: br`
- **THEN** it receives no more bytes than Brotli's best quality makes of the file

#### Scenario: A published module

- **WHEN** a browser asks a published app for a page's module with `Accept-Encoding: gzip, br`
- **THEN** it receives the bytes of the `.br` file beside the module

#### Scenario: The request prefers gzip

- **WHEN** a request says `Accept-Encoding: gzip;q=1, br;q=0.5`
- **THEN** the answer is in gzip

#### Scenario: A module replaced in a published folder

- **WHEN** a module is replaced and the copy of the one before it is still beside it
- **THEN** the browser receives the new module, compressed as it is answered
