using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>Says the mode the app draws in.</summary>
public sealed class ModeSwitch : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Text(context.AppMode == ThemeMode.Dark ? "Drawn dark" : "Drawn light", TypeRole.BodyM);
}
