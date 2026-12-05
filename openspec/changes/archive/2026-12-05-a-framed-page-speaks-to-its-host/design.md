# Design

## How Flutter solves it

Flutter has no frame of its own on the web: `HtmlElementView` embeds an `iframe` and leaves the
channel to `dart:html`'s `window.postMessage`, which is the platform's word an app then writes by
hand. On a phone, `webview_flutter` gives a `JavaScriptChannel` the page posts to by name, and
`runJavaScript` the other way. Neither is a contract the two sides share: the page's side is
JavaScript the app writes. Here both sides are C#, so the shape is the framework's own: the framing
page holds the frame's half on the node, and the framed page takes a capability.

## The framing page's half is data on the node

What a component tells a realizer is data in the tree (`ScrollRequest`, `TableScrollRequest`), and the
version is what makes data an event, so a post is a `FramePost(Version, Kind, Data)` on `WebFrame.Post`,
sent once per version, and a message heard is `OnMessage`, the out channel beside it, as
`ScrollView.OnScrolled` is beside `ScrollView.Request`. A handle object the page would keep and call
would be the one imperative door on a node, and a second way of saying what the tree already says.

On the web the lowering declares the channel on the state the frame's position keeps
(`frame-channels.ts`), stamps its id on the iframe as `data-eq-frame`, and the commit after the pass is
written adopts the iframe and posts. One window listener serves every frame on the page and hands a
message to the frame whose window sent it. A post goes to the document in the frame at that moment: a
document still loading misses it, so a framed page that needs to be told something asks first.

## Whose word the origin is

The browser's. On the framing side, the only origin heard is the origin of the address the frame
loaded, read against the page's own address, and a message must also come from that frame's window:
the page's own window, a sibling frame and the frame after it navigated elsewhere are all dropped. A
post is addressed to the same origin, so the browser refuses to deliver it anywhere else.

On the framed side the origins come from the app, in code or configuration, and reach the browser in
the page's configuration (`frameHosts`), never in a message. A post is addressed to each allowed origin
by name, so a parent of any other origin receives nothing, and the browser needs no help to say which
one the parent is (`location.ancestorOrigins` is not in every browser).

The same list joins the policy's `frame-ancestors`, because a page that may talk to the app's pages
has to be able to frame them; the other way does not hold, and `AllowFramingBy` lets a page frame
without being heard.

The list also restricts who may frame the pages when the app turned no policy on. A page that shows
editing controls when framed, which is what the channel is for, could otherwise be framed by any site
and pressed under a page that hides it. The SDK knows the list, so it applies it: without an enforcing
policy every page carries `Content-Security-Policy: frame-ancestors 'self'` and the list, and nothing
else, since a browser enforces no `frame-ancestors` from a report-only policy either. A plain `http`
origin outside Development is refused at start unless it is the loopback, since anyone on the network
between the browser and it could pose as it.

A frame that talks needs its document's origin. Without `SameOrigin` the browser gives the document an
opaque one, and a document handed over whole has none of its own, so the channel could hear and send
nothing. Both realizers refuse such a frame with one message naming the fix rather than leave it silent,
and neither adds `SameOrigin` itself, which would loosen the isolation the developer chose.

## The message is two strings

A browser clones whatever object it is handed, so the shape of a message would be what the sender's
script built. `FrameMessage(Kind, Data, Origin)` is the contract, and it travels as one JSON string
tagged `eq.frame`, so every other message a window hears (a library's, an extension's) is passed over
unparsed.

## Hydration

The server renders a page unframed, so `IFrameHost.IsFramed` answers false there, and a page that
draws from it reads it in `OnMount` and draws from the state it sets. The first frame the browser
draws is then the server's.

## Photon

No web content surface yet, so no `IFrameHost` is registered and `WebFrame` stays an unknown node to
the native realizer. A native web view realizes the same node and the same capability: its script
message handler (`WKScriptMessageHandler`, Android's `WebMessagePort`) is the `message` event, and the
origin it reports is the one checked.
