using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page with a section that names its own faces (#2300): its theme writes a face scope on the section's own
/// element, the server declares the face it ships in the page's head, and the page hydrates as the server drew it.
/// </summary>
[Page("/branded")]
public sealed class BrandedPage : StatefulComponent
{
    private static readonly BrandTheme Brand = new();

    private int _count;

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [
            Text("Branded", TypeRole.Heading),
            new Theme(Brand, Column(gap: Space.S2, children: [
                Text("Pricing", TypeRole.BodyM),
                Text("let x = 1;", TypeRole.BodyM, mono: true),
                Button($"Pressed {_count} times", onPressed: () => SetState(() => _count++)),
            ])),
            // A section whose own element carries a state's classes after its resting ones: the server and the
            // browser may order them apart, and hydration reads a class attribute as a set (review of #2315).
            new Theme(Brand, new Box(new BoxStyle
            {
                Padding = EdgeInsets.All(Space.S2),
                Hover = new StyleDiff { Background = PhotonTheme.Instance.SurfaceSubtle },
            }, Text("Hover", TypeRole.BodyM))),
        ]);
}
