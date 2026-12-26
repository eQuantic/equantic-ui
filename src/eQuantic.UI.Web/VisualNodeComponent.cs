
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The Core⇄Shared bridge (unification slice 1, docs/SHARED-COMPONENTS-PLAN.md): lets a Core page
/// compose WRITE-ONCE components — <c>new VisualNodeComponent(new Card(...))</c> — anywhere an
/// <see cref="IComponent"/> fits. Server-side it lowers the abstract subtree through
/// <see cref="WebRealizer"/> (SSR); client-side the transpiled call resolves to the runtime's mirror
/// class, which lowers with the ambient theme — the two productions are the hydration-parity pair
/// the cross-pinned suites guarantee. The DOM stays MODE-FREE (light-dark()), so SSR needs no theme
/// mode — only the token source: the bridge's own theme, else the document's in a render the server
/// armed, as the browser's mirror reads the page's, else <see cref="PhotonTheme.Instance"/>.
/// <para>
/// A bridge drawn in a theme of its own is a themed subtree, as Photon draws a frame in its theme (#2300): where
/// its faces differ from the document's, its root carries their face scope and its text is set in them. Drawn on
/// its own, outside a render the server armed, there is no document to compare with: it writes no scope, and its
/// text is set in the faces of the page it is placed in.
/// </para>
/// </summary>
[Primitives.RuntimeProvided]
public sealed class VisualNodeComponent : HtmlElement
{
    /// <summary>The bridge's own theme, or null for one drawn in the document's (#2300).</summary>
    private readonly IAppTheme? _theme;
    private readonly TypeScale? _typeScale;

    public VisualNodeComponent(VisualNode node, IAppTheme? theme = null, TypeScale? typeScale = null)
    {
        Node = node;
        _theme = theme;
        _typeScale = typeScale;
    }

    /// <summary>The wrapped abstract subtree — hosts unwrap it (e.g. the SSR pipeline probing the
    /// actual page instance for <c>IHandleMetadata</c>).</summary>
    public VisualNode Node { get; }

    /// <summary>The atomic rules this component's markup references (docs/STYLE-SEMANTICS-PLAN.md §2)
    /// — populated by <see cref="Render"/>; the SSR pipeline injects it as a style tag so the client
    /// hydrates against the exact rules the markup names. Inside a render the SSR pipeline armed
    /// (<see cref="RenderChannels.Bridge"/>), rules flow to the render's sink instead — one rule set per
    /// PAGE, shared by every bridge the page composes.</summary>
    public StyleSink Styles { get; } = new();

    public override HtmlNode Render()
    {
        // An escape-hatch page renders this from inside an HtmlElement's Render(), which takes no
        // parameter, so the render's channels are found where the server armed them (#1404).
        if (RenderChannels.Bridge is not { } channels)
            return WebRealizer.Lower(Node, _theme ?? PhotonTheme.Instance, _typeScale, Styles).Render();

        // With no theme of its own, the bridge is drawn in the document's, as the browser draws it in the page's, and
        // a section inside it is compared with the document's faces. With one, it is a themed subtree, as Photon draws
        // it in its frame's theme: where its faces differ from the document's, its root carries their scope (#2300).
        return MarkupHost.DrawOnce(Node, _theme ?? channels.Theme ?? PhotonTheme.Instance, _typeScale, channels,
            channels.Theme).Render();
    }
}
