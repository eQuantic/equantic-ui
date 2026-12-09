using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// An app bar that collapses into its toolbar (Flutter's <c>SliverAppBar</c>, #1558).
/// </summary>
public sealed class SliverAppBar : Sliver
{
    public SliverAppBar(VisualNode? title = null, VisualNode? leading = null, IReadOnlyList<VisualNode>? actions = null,
        FlexibleSpaceBar? flexibleSpace = null, float expandedHeight = 0, bool pinned = false, NavigationTheme? style = null)
    {
        Title = title;
        Leading = leading;
        Actions = actions;
        FlexibleSpace = flexibleSpace;
        ExpandedHeight = expandedHeight;
        Pinned = pinned;
        Style = style;
    }

    public VisualNode? Title { get; }

    public VisualNode? Leading { get; }

    public IReadOnlyList<VisualNode>? Actions { get; }

    public FlexibleSpaceBar? FlexibleSpace { get; }

    public float ExpandedHeight { get; }

    public bool Pinned { get; }

    public NavigationTheme? Style { get; }

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) => new(0, 0);

    public override VisualNode Build(SliverConstraints constraints, SliverContext context) => Spacer.Fixed(0);
}
