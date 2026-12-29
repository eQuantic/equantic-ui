using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The label of a sized control under <see cref="PhotonTheme"/>, written down before the ladder held a type per size (#2570)
/// and held to afterwards: a button's on a line box of 1.25, semi-bold, tracked by 0.1 with a ceiling of 1.3, and a
/// segment's the theme's <see cref="TypeRole.Label"/> resized, on the role's own line box and scaling. The two differ by
/// half a dp at the medium size (19 and 18.5), and both stay as they are until #814 settles which is Photon's.
/// </summary>
public class ControlSizeLabelTypeTests
{
    [Theory]
    [InlineData(SizeVariant.Small, Density.Comfortable, 13, 16)]
    [InlineData(SizeVariant.Small, Density.Compact, 11.5f, 14.5f)]
    [InlineData(SizeVariant.Medium, Density.Comfortable, 15, 19)]
    [InlineData(SizeVariant.Medium, Density.Compact, 13, 16)]
    [InlineData(SizeVariant.Large, Density.Comfortable, 16, 20)]
    [InlineData(SizeVariant.Large, Density.Compact, 14.5f, 18)]
    [InlineData(SizeVariant.XLarge, Density.Comfortable, 17, 21)]
    [InlineData(SizeVariant.XLarge, Density.Compact, 15.5f, 19.5f)]
    public void AButtonsLabel_IsTheRungsOnItsOwnLineBox(SizeVariant size, Density density, float fontSize, float lineHeight)
    {
        var context = new ComponentContext(PhotonTheme.Instance, density: density);

        var label = Boxes(new Button("Go", size: size).Build(context))
            .Select(box => box.Style.Content?.Type).First(type => type is not null)!.Value;

        label.Should().Be(new TypeStyle(fontSize, lineHeight, FontWeight.SemiBold, 0.1f, TypeScaling.Linear(1, 1.3f)));
    }

    [Theory]
    [InlineData(SizeVariant.Small, Density.Comfortable, 13, 16)]
    [InlineData(SizeVariant.Small, Density.Compact, 11.5f, 14)]
    [InlineData(SizeVariant.Medium, Density.Comfortable, 15, 18.5f)]
    [InlineData(SizeVariant.Medium, Density.Compact, 13, 16)]
    [InlineData(SizeVariant.Large, Density.Comfortable, 16, 19.5f)]
    [InlineData(SizeVariant.Large, Density.Compact, 14.5f, 18)]
    [InlineData(SizeVariant.XLarge, Density.Comfortable, 17, 21)]
    [InlineData(SizeVariant.XLarge, Density.Compact, 15.5f, 19)]
    public void ASegmentsLabel_IsTheLabelRoleResized(SizeVariant size, Density density, float fontSize, float lineHeight)
    {
        var context = new ComponentContext(PhotonTheme.Instance, density: density);
        var control = new SegmentedControl(["Day", "Week"], 0, size: size);

        var label = Walk(control.Build(context)).OfType<Text>().First().StyleOverride!.Value;

        label.Should().Be(new TypeStyle(fontSize, lineHeight, FontWeight.SemiBold, 0.1f, TypeScaling.Linear(1, 2)));
    }

    /// <summary>Code is drawn at the size its rung states, whichever way the rung states it: a type, or a role.</summary>
    [Fact]
    public void ACodeBlocksSize_IsTheRungs_StatedByTypeOrByRole()
    {
        var type = new TypeStyle(21, 28, FontWeight.Regular, 0, TypeScaling.Fixed);
        Size(new PartStyle { Type = type }).Should().Be(21);
        Size(new PartStyle { Role = TypeRole.Display }).Should().Be(PhotonTheme.Instance.Type(TypeRole.Display).Size);
        Size(new PartStyle()).Should().Be(15, "the medium rung's own");

        static float Size(PartStyle rung)
        {
            var theme = PhotonTheme.Instance.With(controls: new ControlsTheme { Container = new SizeStyles { Medium = rung } });
            return CodeBlock.MetricsFor(new ComponentContext(theme), SizeVariant.Medium, false, 0).Style.Size;
        }
    }

    private static IEnumerable<Box> Boxes(VisualNode node) => Walk(node).OfType<Box>();

    private static IEnumerable<VisualNode> Walk(VisualNode node)
    {
        yield return node;
        IEnumerable<VisualNode> children = node switch
        {
            SingleChildNode single => single.Child is null ? [] : [single.Child],
            Box box => box.Child is null ? [] : [box.Child],
            FlexNode flex => flex.Children,
            Stack stack => stack.Children,
            _ => [],
        };
        foreach (var child in children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }
}
