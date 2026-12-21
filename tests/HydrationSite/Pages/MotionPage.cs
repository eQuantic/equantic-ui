using System.Globalization;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that composes by the person's request for less motion (#499): a heading that says whether it rests, and a
/// value that runs from 0 to 1 over a minute. The server draws it moving, since it cannot know what the browser
/// asks; a browser that asks for less motion hydrates it as the server drew it, and the page then rests, the value at
/// its target.
/// </summary>
[Page("/motion")]
public sealed class MotionPage : StatefulComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [
            Text(context.ReducedMotion ? "Resting" : "Moving", TypeRole.Heading),
            AnimatedBuilder(1, value => Text($"value {value.ToString("0.00", CultureInfo.InvariantCulture)}", TypeRole.BodyM),
                motion: new MotionSpec(60_000, Curve.Standard), from: 0),
        ]);
}
