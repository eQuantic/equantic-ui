namespace eQuantic.UI.Primitives;

/// <summary>
/// An embedded web DOCUMENT — someone else's page by address, or a document handed over whole —
/// presented isolated from the tree around it. The playground's live preview, an embedded map, a
/// sandboxed demo: content that must render without being able to touch the app.
/// <para>
/// Isolation is the point, and it is TYPED: <see cref="Sandbox"/> starts at
/// <see cref="WebSandbox.Scripts"/> alone, and every further capability is granted by name. The
/// frame never dictates its own size — a document has no intrinsic extent the layout could ask
/// for — so it fills what the parent offers unless given explicit dp.
/// </para>
/// <para>
/// Its first two arguments are the ones it cannot do without. <see cref="WebContent"/> makes the
/// address-or-document choice a value rather than two nullable strings with a precedence between
/// them, and <see cref="Title"/> is what assistive tech announces the frame as — a screen reader
/// cannot describe a page it cannot enter, so a frame without one is not a frame anybody can use.
/// </para>
/// <para>
/// Web-only for now: the web realizer lowers it to a sandboxed <c>iframe</c>; Photon has no
/// web-content surface yet, so a native realizer treats it like any unknown node. When a native
/// webview lands it will realize THIS node — the app code does not change.
/// </para>
/// </summary>
public sealed class WebFrame : VisualNode
{
    public sealed override string NodeKind => "webFrame";

    public WebFrame(WebContent content, string title, WebSandbox sandbox = WebSandbox.Scripts,
        CornerRadii cornerRadius = default, Action<FrameMessage>? onMessage = null, FramePost? post = null,
        SizeValue? width = null, SizeValue? height = null)
    {
        Content = content;
        Title = title;
        Sandbox = sandbox;
        CornerRadius = cornerRadius;
        OnMessage = onMessage;
        Post = post;
        Width = width ?? SizeValue.Fill;
        Height = height ?? SizeValue.Fill;
    }

    /// <summary>The address to load, or the whole document inline — exactly one of the two.</summary>
    public WebContent Content { get; }

    /// <summary>What assistive tech announces the frame as.</summary>
    public string Title { get; }

    /// <summary>What the document may do. Scripts only, until told otherwise.</summary>
    public WebSandbox Sandbox { get; }

    /// <summary>How wide the frame is: the room it is given unless told, since a document has no extent of its own to
    /// be asked for.</summary>
    public SizeValue Width { get; }

    /// <summary>How tall the frame is: the room it is given unless told, as <see cref="Width"/> is.</summary>
    public SizeValue Height { get; }

    /// <summary>Radius clips via rrect, exactly as <see cref="Image"/> does.</summary>
    public CornerRadii CornerRadius { get; }

    /// <summary>
    /// What the document in the frame posts, as it arrives: the out channel to <see cref="Post"/>'s
    /// in, and the other half of the framed page's <see cref="IFrameHost"/>.
    /// <para>
    /// Only the document the frame loaded is heard, and only from the frame's OWN origin, the origin
    /// of <see cref="Content"/>'s address, which the browser stamps on every message. A message from
    /// any other window, or from the frame after it navigated to another origin, is dropped before
    /// this is called, so <see cref="FrameMessage.Origin"/> is always that one.
    /// </para>
    /// <para>
    /// A frame that talks needs <see cref="WebSandbox.SameOrigin"/> and a document loaded by address.
    /// A document handed over whole (<see cref="WebContent.Document"/>) has no origin of its own, and one
    /// framed without <see cref="WebSandbox.SameOrigin"/> is given an opaque one, so no message could be
    /// traced to either: the web realizer refuses such a frame, naming the fix, rather than give it a
    /// channel that hears nothing. It never adds the flag itself, which would loosen the isolation chosen.
    /// </para>
    /// </summary>
    public Action<FrameMessage>? OnMessage { get; }

    /// <summary>
    /// A message for the document in the frame, posted once per version (as
    /// <see cref="ScrollView.Request"/> scrolls once per version): the same post built again sends
    /// nothing, and a new version sends again. Null posts nothing.
    /// <para>
    /// It is addressed to the frame's own origin, as <see cref="OnMessage"/> hears it, so a frame that
    /// navigated anywhere else receives nothing. It is sent once the page has drawn the frame, to the
    /// document in it at that moment: a document still loading misses it, so a framed page that needs
    /// to be told something says so first (<see cref="IFrameHost.Post"/>) and is answered.
    /// </para>
    /// </summary>
    public FramePost? Post { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
