using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page that places <see cref="CrossingGroups"/> under a <see cref="Theme"/> of its own theme (#2464), so the context's
/// lookup has a <see cref="Theme"/> to find. <see cref="ThemeValuesCrossingTests"/> renders it on the server and builds
/// its twin, transpiled from this file, under the theme the server sent.
/// </summary>
[Page("/crossing-groups")]
public sealed class CrossingGroupsPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) => new Theme(context.Theme, new CrossingGroups());
}
