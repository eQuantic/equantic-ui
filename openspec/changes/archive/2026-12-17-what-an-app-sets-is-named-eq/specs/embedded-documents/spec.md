## MODIFIED Requirements

### Requirement: A framed page talks to the origins the app allows and to no other

`IFrameHost` SHALL post to the page that frames it only when that page's origin is one the app allows
with `AllowFrameHostOrigins` or `Eq:FrameHost:AllowedOrigins`, and SHALL hand its subscribers only
messages from the parent window under one of those origins. The allowed origins SHALL come from the
server, checked at start, and never from a message. Beside the app's own origin, the allowed origins
SHALL be the only pages that may frame the app's pages, with the Content-Security-Policy on or off: they
SHALL join an enforcing policy's `frame-ancestors`, and without one every page SHALL carry
`Content-Security-Policy: frame-ancestors 'self'` and those origins. A plain `http` origin whose host is
not the loopback SHALL stop the app at start outside Development.

#### Scenario: A framing page the app does not allow

- **WHEN** a page whose origin may frame the app's pages but is not an allowed frame host frames one
- **THEN** the framed page's posts reach it not, and its posts reach the framed page not

#### Scenario: A value that is not an origin

- **WHEN** `Eq:FrameHost:AllowedOrigins` holds `https://editor.example.com/edit`
- **THEN** the app stops at start, naming the value

#### Scenario: Frame hosts with the policy off

- **WHEN** the app allows `https://editor.example.com` as a frame host and turned no policy on
- **THEN** each page carries `Content-Security-Policy: frame-ancestors 'self' https://editor.example.com`

#### Scenario: A plain http frame host

- **WHEN** `Eq:FrameHost:AllowedOrigins` holds `http://editor.example.com` outside Development
- **THEN** the app stops at start, naming the value, while `http://localhost:5001` starts
