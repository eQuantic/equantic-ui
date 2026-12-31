using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page whose <c>Build</c> reads two records of its theme (#2464): <see cref="CrossingInks"/>, and a record nested
/// in the page, whose full name carries a <c>+</c>. <see cref="ThemeValuesCrossingTests"/> renders it on the server
/// and builds its twin, transpiled from this file, under the theme the server sent.
/// </summary>
[Page("/crossing-inks")]
public sealed class CrossingInksPage : StatelessComponent
{
    /// <summary>A record nested in the page, which the server writes under <c>CrossingInksPage+Accent</c>.</summary>
    public sealed record Accent(string Name, int Weight);

    public override VisualNode Build(ComponentContext context)
    {
        var inks = context.Theme.Value<CrossingInks>();
        var accent = context.Theme.Value<Accent>();
        var page = new Column();
        page.Add(new Text($"label {inks.Label} visits {inks.Visits + 1} shade {inks.Shade.Name} {inks.Shade.Alpha}", TypeRole.BodyM));
        page.Add(new Text($"accent {accent.Name} {accent.Weight}", TypeRole.BodyM));
        page.Add(new Text($"same {ReferenceEquals(inks, context.Theme.Value<CrossingInks>())}", TypeRole.BodyM));
        page.Add(new Box(new BoxStyle { Background = inks.Forest }, new Text("forest", TypeRole.BodyM)));
        page.Add(new Box(new BoxStyle { Background = inks.Paper }, new Text("paper", TypeRole.BodyM)));
        page.Add(new Box(new BoxStyle { Background = inks.Moss }, new Text($"moss {inks.Moss.Resolve(ThemeMode.Dark, ContrastLevel.Medium).R} {inks.Moss.DiffersAtMedium}", TypeRole.BodyM)));
        page.Add(new Box(new BoxStyle { Background = inks.Dawn }, new Text($"dawn {inks.Dawn.Resolve(ThemeMode.Light, ContrastLevel.Medium).R} {inks.Dawn.DiffersAtMedium}", TypeRole.BodyM)));
        page.Add(new Box(new BoxStyle { Padding = inks.Room }, new Text($"room {inks.Room == new CrossingInks().Room}", TypeRole.BodyM)));
        return page;
    }
}
