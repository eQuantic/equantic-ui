namespace eQuantic.UI.Primitives;

/// <summary>
/// The page that frames this one, seen from inside the frame: whether there is one, a way to tell it
/// something, and what it tells this page. The other half of <see cref="WebFrame.OnMessage"/> and
/// <see cref="WebFrame.Post"/>, which the framing page holds.
/// <para>
/// WHO it talks to is the app's, never a message's. The origins of the pages allowed to frame this
/// one and talk to it are stated in <c>Program.cs</c> (<c>ui.AllowFrameHostOrigins(…)</c>) or in
/// configuration (<c>EQuantic:FrameHost:AllowedOrigins</c>), and nowhere else: a message from a
/// page of any other origin is dropped before a subscriber hears it, and <see cref="Post"/> addresses
/// each allowed origin by name, so a page of any other origin that frames this one receives nothing.
/// With none allowed, the service hears nothing and sends nothing.
/// </para>
/// <para>
/// INERT wherever there is nobody to talk to. Outside a frame <see cref="IsFramed"/> is false, a post
/// goes nowhere and no message ever arrives. On the server it is the same: a page renders there
/// before any frame exists, so prefetch and server rendering run exactly as they do for a page
/// nobody frames.
/// </para>
/// <para>
/// READ <see cref="IsFramed"/> IN <c>OnMount</c>, and draw from the state it sets: the server draws
/// the page unframed, and the first frame the browser draws has to be that same one for the page to
/// hydrate. A page that asks in <c>Build</c> draws something else in the browser on its first frame.
/// </para>
/// <para>
/// On the web it is <c>postMessage</c> to the parent window and the <c>message</c> event, with the
/// browser's origin checked on every message. Photon has no web content surface yet, so it registers
/// none and a page that takes one declares it nullable. When a native web view lands, the same three
/// members map onto its script message handlers (<c>WKScriptMessageHandler</c>, Android's
/// <c>WebMessagePort</c>), and a page written against this does not change.
/// </para>
/// </summary>
public interface IFrameHost
{
    /// <summary>
    /// Whether this page is shown inside a frame of another page. It says nothing about which page:
    /// only one of an allowed origin hears a post, and only its messages are heard. False outside a
    /// frame and on the server.
    /// </summary>
    bool IsFramed { get; }

    /// <summary>
    /// Posts a message to the page that frames this one, when that page's origin is one the app
    /// allows. Nothing is sent outside a frame, on the server, or to a page of any other origin.
    /// </summary>
    void Post(string kind, string data);

    /// <summary>
    /// Starts listening for what the framing page posts, from the origins the app allows. Disposing
    /// stops it; disposing twice is fine. Outside a frame and on the server nothing ever arrives.
    /// </summary>
    IDisposable Subscribe(Action<FrameMessage> onMessage);
}
