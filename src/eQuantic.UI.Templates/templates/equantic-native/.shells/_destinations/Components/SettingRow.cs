using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace EQuanticNativeApp.Components;

/// <summary>
/// Your first component. Nothing here opts into anything: because it is a component, the build
/// generates a factory named after it, so the profile composes it the way it composes the
/// framework's own: <c>SettingRow("Notifications", …)</c>, no <c>new</c>, no import. The file is
/// ordinary C# with no device in it, so an eQuantic.UI web app compiles it too, with the same factory.
/// </summary>
public sealed class SettingRow : StatelessComponent
{
    public SettingRow(string label, bool on, Action onToggle)
    {
        Label = label;
        On = on;
        OnToggle = onToggle;
    }

    public string Label { get; init; }
    public bool On { get; init; }
    public Action OnToggle { get; init; }

    public override VisualNode Build(ComponentContext context) =>
        new ListItem(Label) { Trailing = Switch(On, OnToggle) };
}
