- **2026-12-04 · A framed page and the page that frames it speak to each other**: `WebFrame` was isolated with
  no way back, so an editor framing the site it edits could not hear which text was tapped nor tell the frame to
  read its texts again. The frame gains `OnMessage`, which hears the document it loaded from that address's
  origin alone, and `Post`, a `FramePost` it sends once per version to that origin; the framed page takes
  `IFrameHost` (`IsFramed`, `Post`, `Subscribe`), which talks only to the origins the app allows with
  `AllowFrameHostOrigins` or `EQuantic:FrameHost:AllowedOrigins`, checked at start and added to the policy's
  `frame-ancestors`, and is inert outside a frame and on the server. A message is two strings in one tagged JSON
  string. A frame now takes the pointer, as a scroll view does: it inherited the `pointer-events: none` of
  the column around it, and a press inside a framed page went to the page behind it. Measured in Chromium with
  the sample framing itself under the machine's other name, both ways and with every other origin dropped
  ([#2078](https://github.com/eQuantic/equantic-ui/issues/2078), under
  [#898](https://github.com/eQuantic/equantic-ui/issues/898)). Proposed and archived through OpenSpec
  (`openspec/specs/embedded-documents`).
