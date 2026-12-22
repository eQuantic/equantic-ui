using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that draws frames while it hydrates, as a back office draws the site it edits in place: each loads a
/// page by address, hears what it posts and posts to it as soon as it is drawn. One frames a page of this site,
/// which <see cref="Program.FramedRequests"/> counts, at a fixed height; the other a site of its own, under a name
/// that never resolves, at a phone's width and as tall as the window less a bar.
/// </summary>
[Page("/frame")]
public sealed class FramePage : StatefulComponent
{
    private FrameMessage? _heard;

    private void Heard(FrameMessage message) => SetState(() => _heard = message);

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S2, children: [
            Text(_heard is null ? "Nothing heard yet" : $"Heard {_heard.Kind} from {_heard.Origin}", TypeRole.BodyM),
            new WebFrame(WebContent.Url("/framed"), "This site's page")
            {
                Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin,
                Height = SizeValue.Fixed(120),
                OnMessage = Heard,
                Post = new FramePost(1, "hello", "{}"),
            },
            new WebFrame(WebContent.Url("http://framed.invalid/edit"), "Another site's page")
            {
                Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin,
                Width = SizeValue.Fixed(390),
                Height = SizeValue.WindowMinus(240),
                OnMessage = Heard,
                Post = new FramePost(1, "hello", "{}"),
            },
        ]);
}
