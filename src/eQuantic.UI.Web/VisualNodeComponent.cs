
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The Core⇄Shared bridge (unification slice 1, docs/SHARED-COMPONENTS-PLAN.md): lets a Core page
/// compose WRITE-ONCE components — <c>new VisualNodeComponent(new Card(...))</c> — anywhere an
/// <see cref="IComponent"/> fits. Server-side it lowers the abstract subtree through
/// <see cref="WebRealizer"/> (SSR); client-side the transpiled call resolves to the runtime's mirror
/// class, which lowers with the ambient theme — the two productions are the hydration-parity pair
/// the cross-pinned suites guarantee. The DOM stays MODE-FREE (light-dark()), so SSR needs no theme
/// mode — only the token source, defaulting to <see cref="PhotonTheme.Instance"/>.
/// </summary>
[Primitives.RuntimeProvided]
public sealed class VisualNodeComponent : HtmlElement
{
    private readonly IAppTheme _theme;
    private readonly float _typeScale;

    /// <summary>Whether the bridge was handed a theme of its own, which it is drawn in (#2300).</summary>
    private readonly bool _themed;

    public VisualNodeComponent(VisualNode node, IAppTheme? theme = null, float typeScale = 1f)
    {
        Node = node;
        _theme = theme ?? PhotonTheme.Instance;
        _themed = theme is not null;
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
            return WebRealizer.Lower(Node, _theme, _typeScale, Styles).Render();

        // A bridge with a theme of its own is a themed subtree, as Photon draws it in its frame's theme: where its
        // faces differ from the document's, its root carries their scope (review of #2315).
        return MarkupHost.DrawOnce(Node, _theme, _typeScale, channels, _themed ? channels.Theme : null).Render();
    }
}
