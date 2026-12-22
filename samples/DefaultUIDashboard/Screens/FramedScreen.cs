using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The page <see cref="FramesScreen"/> frames (#2078): it tells the page around it what was selected,
/// and hears when to refresh, through <see cref="IFrameHost"/>. It asks whether it is framed in
/// <c>OnMount</c>, so the server's render (never framed) and the browser's first frame are the same.
/// Opened on its own, it is not framed, and its button sends nothing.
/// </summary>
[Page("/frames/inside", Title = "Framed — eQuantic Console")]
public sealed class FramedScreen : StatefulComponent
{
    private readonly IFrameHost _host;
    private IDisposable? _messages;
    private bool _framed;
    private int _refreshed;
    private string _refreshedFor = "";

    public FramedScreen(IFrameHost host)
    {
        _host = host;
    }

    protected override void OnMount()
    {
        _messages = _host.Subscribe(message =>
        {
            if (message.Kind != "refresh") return;
            SetState(() =>
            {
                _refreshed++;
                _refreshedFor = message.Data;
            });
        });
        SetState(() => _framed = _host.IsFramed);
    }

    protected override void OnUnmount() => _messages?.Dispose();

    private void SelectTitle() => _host.Post("select", "text:Home_Title");

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var refreshed = _refreshed == 0
            ? "Not refreshed"
            : $"Refreshed {_refreshed} for {_refreshedFor}";

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text(_framed ? "Shown in a frame" : "Not in a frame", TypeRole.Heading, theme.TextPrimary),
            Button("Select the title", onPressed: SelectTitle),
            Text(refreshed, TypeRole.BodyL, theme.TextPrimary),
        ]));
    }
}
