using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A page that frames another and talks to it (#2078): the framed page posts what was selected in it,
/// heard here through the frame's <c>OnMessage</c>, and this page tells it to refresh through the
/// frame's <c>Post</c>. An editor framing the site it edits is the case this stands for.
/// <para>
/// The framed page is this app under the machine's OTHER name: a page of <c>localhost</c> frames the
/// same app at <c>127.0.0.1</c>, which the browser treats as another site, as an editor and its site
/// are. The framed page talks only to the origins the app allows
/// (<c>EQuantic:FrameHost:AllowedOrigins</c>), and this page hears only the origin it framed.
/// </para>
/// </summary>
[Page("/frames", Title = "Frames — eQuantic Console")]
public sealed class FramesScreen : StatefulComponent, IServerPrefetch
{
    /// <summary>The framed page's address: this app under the machine's other name.</summary>
    public string Inside { get; private set; } = "";

    private FrameMessage? _heard;
    private int _heardCount;
    private FramePost? _post;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var request = ((Microsoft.AspNetCore.Http.IHttpContextAccessor?)services
            .GetService(typeof(Microsoft.AspNetCore.Http.IHttpContextAccessor)))?.HttpContext?.Request;
        if (request is null) return Task.CompletedTask;
        var other = request.Host.Host == "localhost" ? "127.0.0.1" : "localhost";
        var port = request.Host.Port is { } number ? $":{number}" : "";
        Inside = $"{request.Scheme}://{other}{port}/frames/inside";
        return Task.CompletedTask;
    }

    private void Heard(FrameMessage message) => SetState(() =>
    {
        _heard = message;
        _heardCount++;
    });

    private void Refresh() => SetState(() =>
        _post = new FramePost((_post?.Version ?? 0) + 1, "refresh", _heard?.Data ?? ""));

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var heard = _heard is null
            ? "Nothing heard yet"
            : $"Heard {_heardCount}: {_heard.Kind} {_heard.Data} from {_heard.Origin}";

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("A page that frames another", TypeRole.Heading, theme.TextPrimary),
            Text("The page below is this app under the machine's other name, which the browser treats as "
                + "another site. Select its title there, and this page hears it; refresh it from here, and "
                + "the page there hears that.", TypeRole.BodyM, theme.TextSecondary),
            Text(heard, TypeRole.BodyL, theme.TextPrimary),
            Button("Refresh the framed page", onPressed: Refresh),
            Inside.Length == 0
                ? Text("No address to frame", TypeRole.BodyM, theme.TextSecondary)
                : new WebFrame(WebContent.Url(Inside), "The framed page")
                {
                    Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin,
                    Height = SizeValue.Fixed(360),
                    OnMessage = Heard,
                    Post = _post,
                },
        ]));
    }
}
