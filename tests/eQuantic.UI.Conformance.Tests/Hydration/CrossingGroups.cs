using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A component that keeps its reads as delegates (#2464, <c>design.md</c> decision 5): a group of the theme's read, of
/// the set's read and of the context's lookup, each made on a receiver the component then changes, and called after.
/// A group is the delegate its call is, made over the receiver it was written on, so each answers what the call
/// would have answered there. <see cref="CrossingGroupsPage"/> places it under a <see cref="Theme"/>.
/// </summary>
public sealed class CrossingGroups : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        Func<CrossingInks> read = theme.Value<CrossingInks>;
        Func<CrossingInks?> asked = theme.Values.Get<CrossingInks>;
        var asking = context;
        Func<Theme?> scope = asking.Find<Theme>;
        Func<Theme?> depends = asking.DependOn<Theme>;
        // The receivers change after the delegates are made: a delegate holds the one it was made over.
        theme = PhotonTheme.Instance;
        asking = new ComponentContext(PhotonTheme.Instance);
        var column = new Column();
        column.Add(new Text($"read {read().Label} {theme.Values.Get<CrossingInks>() is null}", TypeRole.BodyM));
        column.Add(new Text($"asked {asked()?.Label}", TypeRole.BodyM));
        column.Add(new Text($"scope {scope() is not null} depends {depends() is not null}", TypeRole.BodyM));
        return column;
    }
}
