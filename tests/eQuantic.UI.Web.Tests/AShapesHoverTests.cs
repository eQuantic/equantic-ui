using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A vector shape is a path with a paint: its hover changes the paint, the outline and the opacity, and every other member
/// of a <see cref="StyleDiff"/> would be a hover nobody sees, so it is refused where it is written. The members are read by
/// reflection: one added to the diff fails here until it is drawn on a shape or refused.
/// </summary>
public class AShapesHoverTests
{
    private static readonly string[] Drawn = [nameof(StyleDiff.Background), nameof(StyleDiff.Border), nameof(StyleDiff.Opacity)];

    private static readonly ColorToken Ink = PhotonTheme.Instance.TextPrimary;

    private static object ValueOf(PropertyInfo member) => member.Name switch
    {
        nameof(StyleDiff.Background) => (Brush)Ink,
        nameof(StyleDiff.Foreground) => Ink,
        nameof(StyleDiff.Border) => new Border(1, Ink),
        nameof(StyleDiff.Shadows) => new[] { new ShadowSpec(0, 1, 2, 0, Ink) },
        nameof(StyleDiff.Transform) => Transform2D.Scale(2),
        nameof(StyleDiff.CornerRadius) => new CornerRadii(4),
        nameof(StyleDiff.Type) => PhotonTheme.Instance.Type(TypeRole.Caption),
        nameof(StyleDiff.Transition) => new TransitionSpec(StyleChannels.Colors),
        _ when member.PropertyType == typeof(float?) => 0.5f,
        _ when member.PropertyType == typeof(int?) => 1,
        _ => throw new InvalidOperationException($"StyleDiff.{member.Name} is new: give it a value here."),
    };

    public static TheoryData<string> Members() =>
        new(typeof(StyleDiff).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(member => member.SetMethod is not null).Select(member => member.Name));

    [Theory]
    [MemberData(nameof(Members))]
    public void AShapesHover_TakesWhatAShapeDraws_AndRefusesTheRest(string name)
    {
        var member = typeof(StyleDiff).GetProperty(name)!;
        var diff = new StyleDiff();
        member.SetValue(diff, ValueOf(member));

        var shape = () => new VectorShape("M0 0", VectorPaint.Inherit) { Hover = diff };

        if (Drawn.Contains(name)) shape.Should().NotThrow();
        else shape.Should().Throw<ArgumentException>().WithParameterName("Hover");
    }
}
