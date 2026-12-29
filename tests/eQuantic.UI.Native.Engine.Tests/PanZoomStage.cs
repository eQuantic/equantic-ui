using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a trackpad's gesture is proved over (#1662), for the host and for the shells that tell it: a listener over a list that
/// scrolls, 200 by 100 at the page's corner, and an empty box of 100 beside it.
/// </summary>
internal sealed class PanZoomStage
{
    private sealed class Page(Action<PointerEvent> hears, bool panZooms, bool scrolls) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var row = new Row();
            row.Add(new Listener(new Box(new BoxStyle { Width = 200, Height = 100 })
            {
                Child = new ScrollView(new Box(new BoxStyle { Width = 200, Height = 5000 })),
            })
            {
                OnPointerScroll = scrolls ? hears : null,
                OnPointerPanZoomStart = panZooms ? hears : null,
                OnPointerPanZoomUpdate = panZooms ? hears : null,
                OnPointerPanZoomEnd = panZooms ? hears : null,
            });
            row.Add(new Box(new BoxStyle { Width = 100, Height = 100 }));
            return row;
        }
    }

    private double _frame = 16;

    public PanZoomStage(bool panZooms = true, bool scrolls = true)
    {
        Host = new PhotonHost(new Page(Heard.Add, panZooms, scrolls), PhotonTheme.Instance, TestSettings.Light, 600, 600);
        Host.RenderFrame(new DisplayListBuilder(), 0);
        Host.RenderFrame(new DisplayListBuilder(), _frame);
    }

    public PhotonHost Host { get; }

    /// <summary>What the listener heard, in order.</summary>
    public List<PointerEvent> Heard { get; } = [];

    public PointerPhase[] Phases => [.. Heard.Select(e => e.Phase)];

    /// <summary>What the gesture did by the last event heard.</summary>
    public PanZoomReading Last => Heard[^1].PanZoom;

    /// <summary>Where the list is at the next frame, one millisecond on: a glide has barely begun by then.</summary>
    public float Scrolled
    {
        get
        {
            Host.RenderFrame(new DisplayListBuilder(), ++_frame);
            return Host.LastFrame!.ScrollRegions[0].Drawn;
        }
    }
}
