using eQuantic.UI.Primitives;

namespace SharedLibrary.Web.Live;

/// <summary>The greeting, which a base of the app loads.</summary>
public sealed class GreetingLine : LiveGreeting
{
    public override VisualNode Build(ComponentContext context) =>
        Text(Greeting, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
}
