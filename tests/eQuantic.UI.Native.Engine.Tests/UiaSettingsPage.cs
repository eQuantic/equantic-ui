using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A settings page with one of each thing a reader acts on, whose state lives in the page, for the Windows
/// bridge's tests (#310): a heading, a checkbox, a field, a slider, a button that opens, and a button that
/// becomes, once saved and at the same place, a button that opens its details: the same node to the host,
/// and another kind of node to UI Automation, which keeps the patterns it read.
/// </summary>
internal sealed class UiaSettingsPage : StatefulComponent
{
    private bool _agreed;
    private float _volume = 4;
    private bool _open;
    private bool _saved;

    /// <summary>The save button becomes one that opens what was saved.</summary>
    public void Save() => SetState(() => _saved = true);

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        page.Add(new Text("Settings", TypeRole.BodyM) { HeadingLevel = 1 });
        page.Add(new Pressable(new Text("Agree", TypeRole.Label), () => SetState(() => _agreed = !_agreed),
            label: "Agree",
            role: PressableRole.Checkbox,
            selected: _agreed));
        page.Add(new TextEntry("Ada", _ => { }, label: "Name"));
        page.Add(new Adjustable(new Text("Volume", TypeRole.Label),
                step => SetState(() => _volume = Math.Clamp(_volume + step, 0, 10)),
            value: new RangeValue(_volume, 0, 10),
            label: "Volume"));
        page.Add(new Pressable(new Text("More", TypeRole.Label), () => SetState(() => _open = !_open),
            label: "More",
            expanded: _open));
        page.Add(_saved
            ? new Pressable(new Text("Saved", TypeRole.Label), () => { }, label: "Saved", expanded: false)
            : new Pressable(new Text("Save", TypeRole.Label), () => { }, label: "Save"));
        // A password's field, last so the stops before it keep their order (#2256).
        page.Add(new TextEntry("1234", _ => { }, label: "PIN", obscure: true));
        return page;
    }
}
