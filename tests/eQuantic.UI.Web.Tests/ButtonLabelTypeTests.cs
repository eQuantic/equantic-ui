using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A recipe states a button's label: a type or a role it names is the label's at every size, and one that states neither
/// takes the type its size states (#2570). Nothing is resized on the way: a type that grows by a table is drawn as the
/// table says.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): the button as it was, which set every label at <see cref="Sizing.LabelSize"/>, draws the
/// rung's 13 for a role at Small and resizes the table's type, and fails all three.
/// </para>
/// </summary>
public class ButtonLabelTypeTests
{
    [Theory]
    [InlineData(SizeVariant.Small)]
    [InlineData(SizeVariant.XLarge)]
    public void ARecipeThatNamesARoleAndNoType_DrawsTheRolesOwnType(SizeVariant size)
    {
        var role = new ButtonTheme { Container = new VariantStyles { All = new PartStyle { Role = TypeRole.BodyM } } };

        var content = Content(new Button("Go", size: size, style: role));

        content.Role.Should().Be(TypeRole.BodyM);
        content.Type.Should().BeNull("the role states the type, and the size's own went with its role");
    }

    [Fact]
    public void ARecipesTypeThatGrowsByATable_IsTheLabelsAsItIsWritten()
    {
        var table = TypeStyle.OfSize(1, FontWeight.Medium, 0f, TypeScaling.Platform)
            .WithStops(new TypeStop(0.8f, 13, 18), new TypeStop(1, 15, 20), new TypeStop(2, 30, 38));
        var style = new ButtonTheme { Container = new VariantStyles { All = new PartStyle { Role = TypeRole.Label, Type = table } } };

        Content(new Button("Go", size: SizeVariant.XLarge, style: style)).Type.Should().Be(table);
    }

    private static ContentStyle Content(Button button) =>
        ((Box)((Pressable)button.Build(new ComponentContext(PhotonTheme.Instance))).Child).Style.Content!;
}
