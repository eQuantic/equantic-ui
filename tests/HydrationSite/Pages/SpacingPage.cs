using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose sections stand on other spacing grids (#2448), the case a browser answers: the page's scale is the
/// theme's, a section under a <see cref="Theme"/> on a 6dp grid declares the ten <c>--eq-space-*</c> on its own element,
/// a section nested in it that goes back to the default grid declares the default's again, and what stands outside a
/// section keeps the page's. <c>tests/e2e/tests/space-scope.spec.ts</c> reads the computed variables at each label.
/// </summary>
[Page("/spacing")]
public sealed class SpacingPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [
            Text("Spacing", TypeRole.Heading),
            Text("outside before", TypeRole.BodyM),
            new Theme(PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)), Column(gap: Space.S2, children: [
                Text("inside six", TypeRole.BodyM),
                new Theme(PhotonTheme.Instance, Column(children: [Text("back on the default grid", TypeRole.BodyM)])),
                Text("inside six again", TypeRole.BodyM),
            ])),
            Text("outside after", TypeRole.BodyM),
        ]);
}
