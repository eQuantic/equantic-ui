using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> reads of the view it is in, handed beside its <see cref="SliverConstraints"/> to every
/// <see cref="Sliver.Layout"/> and <see cref="Sliver.Build"/>: what a Flutter sliver reads from its <c>BuildContext</c>
/// (its <c>SliverAppBar</c> reads <c>Theme.of(context)</c> and bakes the extents into its delegate). A sliver's geometry
/// can depend on it, a bar's toolbar height being the theme's, so the view lays out with the same one it builds with.
/// <para>
/// It is ambient and the same for every sliver of a view, which is why it is not a member of the constraints: those are
/// geometric and computed from each sliver's position, and the theme in them would join its equality. It is the place
/// for the text direction and the text scale when a sliver needs them.
/// </para>
/// </summary>
/// <param name="Theme">The theme the view builds in.</param>
public sealed record SliverContext(IAppTheme Theme);
