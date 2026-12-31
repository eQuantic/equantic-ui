using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page of things on their way under a theme's own motions (#2999): an indeterminate bar swept in 2400 ms on the standard
/// curve and a skeleton whose glint crosses in 900 ms. <c>tests/e2e/tests/progress-motion.spec.ts</c> reads the computed
/// animations, and what stands still where less motion was asked for.
/// </summary>
[Page("/waiting")]
public sealed class WaitingPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [
            Text("Waiting", TypeRole.Heading),
            new Theme(PhotonTheme.Instance.With(progress: new ProgressTheme
            {
                Sweep = new MotionSpec(2400, Curve.Standard),
                Shimmer = new MotionSpec(900, Curve.Linear),
            }), Column(gap: Space.S3, children: [
                ProgressBar(label: "Syncing"),
                Skeleton(SkeletonShape.Block, 200, 40),
            ])),
        ]);
}
