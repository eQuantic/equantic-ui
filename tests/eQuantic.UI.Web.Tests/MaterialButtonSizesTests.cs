using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Material's five button sizes, read off the box a button builds under <see cref="MaterialTheme"/> (#2570): each cell of the
/// design's table, from the token files of Compose Material 3 at 41.1.19, at both densities, since Material states one size
/// for a finger and for a pointer.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): a size whose pressed shape is left to the kinds, a ladder whose compact side is left to
/// <see cref="Sizing"/>, and a label read off Photon's table each fail the cell they change.
/// </para>
/// </summary>
public class MaterialButtonSizesTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    private static Box Built(SizeVariant? size, Density density = Density.Comfortable, Variant variant = Variant.Primary,
        ButtonTheme? style = null)
    {
        var button = new Components.Button("Save", variant, size, style: style, leading: new Icon(Icons.Check));
        return (Box)((Pressable)button.BuildContainedAlone(new ComponentContext(M, density: density))).Child;
    }

    public static TheoryData<SizeVariant, float, float, float, float, float, float, float> Sizes() => new()
    {
        // size, height, padding, gap, icon, outline, pressed corner, square corner
        { SizeVariant.XSmall, 32, 12, 4, 20, 1, 8, 12 },
        { SizeVariant.Small, 40, 16, 8, 20, 1, 8, 12 },
        { SizeVariant.Medium, 56, 24, 8, 24, 1, 12, 16 },
        { SizeVariant.Large, 96, 48, 12, 32, 2, 16, 28 },
        { SizeVariant.XLarge, 136, 64, 16, 40, 3, 16, 28 },
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void AButtonOfASize_MeasuresAsMaterialsTokens(SizeVariant size, float height, float padding, float gap,
        float icon, float outline, float pressed, float square)
    {
        foreach (var density in Enum.GetValues<Density>())
        {
            var box = Built(size, density);
            box.Style.Height.Should().Be((SizeValue)height, $"{size} {density}: ContainerHeight");
            box.Style.Padding.Should().Be(EdgeInsets.Symmetric(padding, 0), $"{size} {density}: LeadingSpace and TrailingSpace");
            ((Row)box.Child!).Gap.Should().Be((Space)gap, $"{size} {density}: IconLabelSpace");
            box.Style.Content!.IconSize.Should().Be(icon, $"{size} {density}: IconSize");
            box.Style.CornerRadius.Should().Be(new CornerRadii(M.Shape(ShapeScale.Full)), $"{size}: ContainerShapeRound");
            box.Style.Pressed!.CornerRadius.Should().Be(new CornerRadii(pressed), $"{size}: PressedContainerShape");
            box.Style.Transition!.Value.Channels.Should().HaveFlag(StyleChannels.Size, "a corner glides with the geometry");
        }

        Built(size, variant: Variant.Outline).Style.Border.Start.Width.Should().Be(outline, $"{size}: OutlinedOutlineWidth");
        Built(size, style: MaterialButtons.Square).Style.CornerRadius.Should().Be(new CornerRadii(square), $"{size}: ContainerShapeSquare");
        Built(size, style: MaterialButtons.Square).Style.Pressed!.CornerRadius.Should().Be(new CornerRadii(pressed), $"{size}: pressed as a round one");
    }

    [Theory]
    [InlineData(SizeVariant.XSmall, 14, 20, FontWeight.Medium, 0.1f)]
    [InlineData(SizeVariant.Small, 14, 20, FontWeight.Medium, 0.1f)]
    [InlineData(SizeVariant.Medium, 16, 24, FontWeight.Medium, 0.15f)]
    [InlineData(SizeVariant.Large, 24, 32, FontWeight.Regular, 0f)]
    [InlineData(SizeVariant.XLarge, 32, 40, FontWeight.Regular, 0f)]
    public void AButtonsLabel_IsItsSizesRoleOfMaterialsScale(SizeVariant size, float fontSize, float lineHeight,
        FontWeight weight, float tracking)
    {
        foreach (var density in Enum.GetValues<Density>())
            foreach (var variant in Enum.GetValues<Variant>())
                Built(size, density, variant).Style.Content!.Type.Should()
                    .Be(new TypeStyle(fontSize, lineHeight, weight, tracking, TypeScaling.Platform), $"{size} {density} {variant}");
    }

    [Fact]
    public void AButtonThatStatesNoSize_IsMaterialsSmall()
    {
        Built(null).Style.Height.Should().Be((SizeValue)40f, "Compose's Button is the small one");
        Built(null).Style.Height.Should().Be(Built(SizeVariant.Small).Style.Height);
    }

    [Fact]
    public void ATextButton_IsPaddedByItsSize_AndALinkKeepsTheTextPaddingItHad()
    {
        Built(SizeVariant.Small, variant: Variant.Ghost).Style.Padding.Should().Be(EdgeInsets.Symmetric(16, 0));
        Built(SizeVariant.Large, variant: Variant.Ghost).Style.Padding.Should().Be(EdgeInsets.Symmetric(48, 0));
        // Material names no link button: the package states the padding, which the SDK's own link's 6 would
        // otherwise answer.
        foreach (var size in Enum.GetValues<SizeVariant>())
            Built(size, variant: Variant.Link).Style.Padding.Should().Be(EdgeInsets.Symmetric(12, 0), $"{size}");
    }

    [Fact]
    public void AnElevatedButton_IsPaddedAndPressedByItsSize()
    {
        var box = Built(SizeVariant.Medium, style: MaterialButtons.Elevated);

        box.Style.Padding.Should().Be(EdgeInsets.Symmetric(24, 0));
        box.Style.Pressed!.CornerRadius.Should().Be(new CornerRadii(12));
        Built(SizeVariant.XSmall, style: MaterialButtons.Elevated).Style.Padding.Should().Be(EdgeInsets.Symmetric(12, 0));
    }

    [Fact]
    public void TheRolesTheVocabularyNames_AreTheScales()
    {
        var scale = M.Value<MaterialTypeScale>();

        M.Type(TypeRole.Display).Should().Be(scale.DisplayMedium);
        M.Type(TypeRole.Heading).Should().Be(scale.HeadlineMedium);
        M.Type(TypeRole.Title).Should().Be(scale.TitleLarge);
        M.Type(TypeRole.TitleSmall).Should().Be(scale.TitleSmall);
        M.Type(TypeRole.BodyL).Should().Be(scale.BodyLarge);
        M.Type(TypeRole.BodyM).Should().Be(scale.BodyMedium);
        M.Type(TypeRole.Label).Should().Be(scale.LabelLarge);
        M.Type(TypeRole.LabelSmall).Should().Be(scale.LabelSmall);
        M.Type(TypeRole.Caption).Should().Be(scale.BodySmall);
    }
}
