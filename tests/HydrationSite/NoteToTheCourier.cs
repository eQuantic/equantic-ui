using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite;

/// <summary>A field as wide as its caption, whose width only the browser measures.</summary>
public sealed class NoteToTheCourier(string note, Action<string> onChanged) : StatelessComponent
{
    private const string Caption = "A note to the courier who brings it";

    public override VisualNode Build(ComponentContext context) =>
        Box(new BoxStyle { Width = 120 + context.MeasureText(Caption, context.Theme.Type(TypeRole.BodyL)) },
            TextInput(note, onChanged, Caption));
}
