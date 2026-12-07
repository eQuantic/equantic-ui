# embedded-documents Specification

## Purpose
How a page shows a document that is not the app's, by address or handed over whole, in a `WebFrame`: isolated from the tree around it, allowed only what its `WebSandbox` names, and handed by name the capabilities of its page it may use, written alike by the server and the browser.

## Requirements

### Requirement: An embedded document is handed what its page may use by name

`WebSandbox` SHALL name, beside the flags that loosen the frame's isolation (`Scripts`, `SameOrigin`,
`Forms`, `Popups`), the capabilities a page may hand an embedded document: `Payment`, `Camera`,
`Microphone`, `Location`, `Fullscreen`, `CopyToClipboard` and `Passkeys`. On the web a `WebFrame`
SHALL write the flags that loosen its isolation into the iframe's `sandbox`, which is always present,
and the capabilities it is handed into its `allow`, which SHALL be absent when it is handed none.
Every flag SHALL be written in exactly one of the two attributes.

#### Scenario: A checkout that offers the wallet

- **WHEN** a page frames a payment provider's checkout with `Scripts | SameOrigin | Forms | Popups | Payment`
- **THEN** the iframe's `sandbox` is `allow-scripts allow-same-origin allow-forms allow-popups` and its `allow` is `payment`

#### Scenario: A frame handed nothing of its page's

- **WHEN** a frame keeps the default `Scripts`
- **THEN** its iframe has no `allow`

#### Scenario: A passkey

- **WHEN** a frame is handed `Passkeys`
- **THEN** its `allow` is `publickey-credentials-get; publickey-credentials-create`

### Requirement: The server and the browser write a frame alike

The server's lowering of a `WebFrame` and the runtime's SHALL write the same `sandbox` and `allow`
for every value of `WebSandbox`, pinned by one fixture that the server's half writes and the
browser's half reads, so that a capability is never handed over before hydration and taken away
after it, or the other way round. Both halves SHALL write the frame's size alike, as a box's: a
fixed width or height, and the frame does not shrink (`flex-shrink: 0`); a fill, `100%`; and a
size of the window less an inset, `calc(100vh - …)` down and `calc(100vw - …)` across.

#### Scenario: A flag one half does not spell

- **WHEN** the runtime's lowering leaves out a flag the server's writes
- **THEN** `lowering.spec.ts` fails, naming the flag's value

#### Scenario: A frame a phone's width and as tall as the window less a bar

- **WHEN** a page frames a site 390 wide and `WindowMinus(240)` tall, and is hydrated in a test
- **THEN** the server writes `width: 390px`, `height: calc(100vh - 240px)` and `flex-shrink: 0`, as the browser
  does, and the page hydrates with no difference

### Requirement: A framing page hears the document in its frame from the frame's own origin

A `WebFrame` loaded by address SHALL hand its `OnMessage` every message the document in it posts
through the channel, as a `FrameMessage` whose `Origin` is the origin the browser stamped. It SHALL
drop, before the callback, a message from any window but the frame's, a message from the frame's
window under any origin but the origin of the address it loaded, and any message that is not the
channel's. A frame that declares `OnMessage` or `Post` and whose document is handed over whole, or
whose `Sandbox` lacks `SameOrigin`, has no origin a message could be traced to: both web realizers SHALL
refuse it with a message naming the fix, and SHALL never add `SameOrigin` for it.

#### Scenario: The framed page selects a text

- **WHEN** a page at `http://localhost` frames the app at `http://127.0.0.1`, and the framed page posts `select` with `text:Home_Title`
- **THEN** the frame's `OnMessage` receives `select`, `text:Home_Title` and `http://127.0.0.1`

#### Scenario: A message from another window or origin

- **WHEN** the framing page posts to its own window, or the frame's window speaks under another origin
- **THEN** `OnMessage` is not called

#### Scenario: A frame that talks without its origin

- **WHEN** a page frames an address with `OnMessage` and the default sandbox, `Scripts` alone
- **THEN** the server and the browser refuse the frame, naming `WebSandbox.SameOrigin`

### Requirement: A framing page posts to the document in its frame once per version

A `WebFrame` SHALL post its `Post` to the document in it once per `Version`, addressed to the origin of
the address it loaded, after the pass that drew it is written. The same post built again SHALL send
nothing, and a new version SHALL send again.

#### Scenario: A refresh after a save

- **WHEN** the framing page sets `Post` to `FramePost(1, "refresh", "text:Home_Title")`, builds again with the same post, then sets version 2
- **THEN** the framed page hears `refresh` twice

### Requirement: A framed page talks to the origins the app allows and to no other

`IFrameHost` SHALL post to the page that frames it only when that page's origin is one the app allows
with `AllowFrameHostOrigins` or `EQuantic:FrameHost:AllowedOrigins`, and SHALL hand its subscribers only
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

- **WHEN** `EQuantic:FrameHost:AllowedOrigins` holds `https://editor.example.com/edit`
- **THEN** the app stops at start, naming the value

#### Scenario: Frame hosts with the policy off

- **WHEN** the app allows `https://editor.example.com` as a frame host and turned no policy on
- **THEN** each page carries `Content-Security-Policy: frame-ancestors 'self' https://editor.example.com`

#### Scenario: A plain http frame host

- **WHEN** `EQuantic:FrameHost:AllowedOrigins` holds `http://editor.example.com` outside Development
- **THEN** the app stops at start, naming the value, while `http://localhost:5001` starts

### Requirement: The framed page's capability is inert where there is nobody to talk to

`IFrameHost` SHALL answer `IsFramed` false, send nothing and deliver nothing outside a frame, and on
the server, where a page that takes one SHALL render as a page nobody frames.

#### Scenario: The framed page opened on its own

- **WHEN** the framed page is opened at the top of its window and its button posts `select`
- **THEN** it reads as not framed, on the server and in the browser, and nothing is posted

### Requirement: A frame takes the pointer wherever it is placed

A `WebFrame` SHALL be a target for the pointer on the web, on the server's lowering and the
browser's alike, so a press inside it reaches the document in it even when the row or column around
it lets presses through to what is behind.

#### Scenario: A framed page's button inside a column

- **WHEN** a page places a `WebFrame` in a `Column` that paints nothing, and a person presses a button of the framed page
- **THEN** the framed page's button is pressed
