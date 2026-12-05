- **2026-12-04 · A framed page and the page that frames it speak to each other**: `WebFrame` was isolated with
  no way back, so an editor framing the site it edits could not hear which text was tapped nor tell the frame to
  read its texts again. The frame gains `OnMessage`, which hears the document it loaded from that address's
  origin alone, and `Post`, a `FramePost` it sends once per version to that origin; the framed page takes
  `IFrameHost` (`IsFramed`, `Post`, `Subscribe`), which talks only to the origins the app allows with
  `AllowFrameHostOrigins` or `EQuantic:FrameHost:AllowedOrigins`, and is inert outside a frame and on the server.
  Those origins alone may frame the app's pages, besides its own, with the Content-Security-Policy on (its
  `frame-ancestors`) or off (`frame-ancestors 'self'` and the frame hosts on every page), so a page that shows
  editing controls when framed cannot be framed by another site. A value that is not an origin stops the app at
  start, the wildcard, `null` and a second directive among them, and so does a plain `http` one outside
  Development unless its host is the loopback. A frame that talks without `SameOrigin`, or to a document handed
  over whole, has no origin a message could be traced to, and both realizers refuse it, naming the fix, rather
  than give it a channel that hears nothing. A message is two strings in one tagged JSON
  string. A frame now takes the pointer, as a scroll view does: it inherited the `pointer-events: none` of
  the column around it, and a press inside a framed page went to the page behind it. Measured in Chromium with
  the sample framing itself under the machine's other name, both ways and with every other origin dropped
  ([#2078](https://github.com/eQuantic/equantic-ui/issues/2078), under
  [#898](https://github.com/eQuantic/equantic-ui/issues/898)). Proposed and archived through OpenSpec
  (`openspec/specs/embedded-documents`).
