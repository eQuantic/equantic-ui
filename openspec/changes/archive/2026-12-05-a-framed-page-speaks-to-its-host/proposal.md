# Proposal

Closes #2078, a Feature under #898 (1.0: the web SDK stable, with the native track experimental).
Met by an app: francinebolos-web's back office frames the real site to edit each text where it is, and
a tap on a text in the frame has to tell the back office which one, and a save has to tell the frame
to read its texts again.

## Why

`WebFrame` is isolated by design: the framed document runs in a sandboxed `iframe`, and nothing in C#
could send it a word or hear one back. A browser has the channel (`postMessage` and the `message`
event, with the sender's origin on every message), and the vocabulary had no word for it on either
side, nor an escape hatch an app could reach it through. An editor that frames the site it edits, a
checkout that reports it finished, a preview that asks to be resized: each needs the two pages to talk,
and each had to give up the frame or write JavaScript, which the product principle rules out.

## What Changes

- **The framing page.** `WebFrame` gains `OnMessage`, an `Action<FrameMessage>` that hears what the
  document in the frame posts, and `Post`, a `FramePost(Version, Kind, Data)` it sends once per
  version, as `ScrollView.Request` scrolls once per version. The `UI.WebFrame` factory takes both as
  `onMessage` and `post`. A message reaches `OnMessage` only from the frame's own window and the
  origin of the address it loaded, which the browser stamps on every message; a post is addressed to
  that origin, so the browser delivers it to no other document. A document handed over whole, and one
  framed without `SameOrigin`, has an opaque origin and no channel.
- **The framed page.** A new capability, `IFrameHost`, taken through a constructor like every device
  service: `IsFramed`, `Post(kind, data)` and `Subscribe(onMessage)`. It talks only to the origins the
  app allows, with `ui.AllowFrameHostOrigins(…)` in `Program.cs` or
  `EQuantic:FrameHost:AllowedOrigins` in configuration, never to an origin a message names. The server
  checks them at start, hands them to the browser in the page's configuration, and adds each one to
  the Content-Security-Policy's `frame-ancestors`, since a page that may talk to the app's pages has to
  be able to frame them. Outside a frame it is inert, and on the server it is absent in the way every
  capability is there: unframed, posting nothing, hearing nothing, so prefetch, server rendering and
  hydration run as for a page nobody frames.
- **The message** is two strings, a kind and its data, which travel as one tagged JSON string, so no
  object a script built crosses, and the C# record is the contract on both sides.
- **A frame takes the pointer.** The web realizer writes `pointer-events: none` on a row or a column
  that paints nothing, and the iframe inherited it, so a press inside a frame placed in a column went
  to the page behind it and a framed page could not be pressed at all. The frame now declares itself a
  target, as a scroll view does, on the server's lowering and the browser's.
- The wiki documents the channel on the Components page's `WebFrame` section and lists `IFrameHost`
  among the capabilities, in all five languages.

Photon has no surface for a web document yet, so it registers no `IFrameHost`. When a native web view
lands, the same members map onto its script message handlers, and app code does not change.

## Impact

- `eQuantic.UI.Primitives`: `FrameMessage`, `FramePost`, `IFrameHost`, and `WebFrame.OnMessage` and
  `WebFrame.Post` (additions, no break)
- `eQuantic.UI.Components`: the `WebFrame` factory gains `onMessage` and `post` (an addition at its tail)
- `eQuantic.UI.Server`: `UIOptions.AllowFrameHostOrigins`, `FrameHostOptions`, the absent
  `IFrameHost`, `frameHosts` in the page's configuration, and the frame hosts in `frame-ancestors`
- `src/eQuantic.UI.Runtime`: the frame's channel (`frame-channels.ts`), the envelope
  (`frame-envelope.ts`) and the browser's `IFrameHost` (`devices/frame-host.ts`)
- The developer surface gains `config EQuantic:FrameHost`
- `samples/DefaultUIDashboard`: the `/frames` and `/frames/inside` screens, and the e2e suite's
  `frame-messages.spec.ts`
- `openspec/specs/embedded-documents`, the wiki's Components and Capabilities pages, and an entry
  under `docs/ledger/`

The rules of docs/PRINCIPLES.md it follows: the product principle (an app writes C# and configuration,
never `postMessage`), the vocabulary speaks no target's language (`Post`, `Kind`, `Data`, `Origin`
would exist without the web), the telling is data in the tree with a version that makes it an event,
and a capability absent on the server is absent rather than simulated.
