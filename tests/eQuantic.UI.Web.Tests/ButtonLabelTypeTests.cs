using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A button's label takes the size its ladder gives it, whatever the recipe states of the label's type (#2568's review): a
/// recipe that names a role and no type left the label at the role's own size, where one that states a type was set at the
/// ladder's. The role's type under the theme is the type, set at the ladder's size on the typographic line box, until a rung
/// of the ladder is a whole type (#2570).
/// <para>
/// A/B (<c>docs/PROVING.md</c>): the button as it was, which set the size only of a type the recipe stated, draws the role's
/// 15 at Small and at XLarge and fails both cases.
/// </para>
/// </summary>
public class ButtonLabelTypeTests
{
    [Theory]
    [InlineData(SizeVariant.Small, 13, "0.8125", "1.23077")]
    [InlineData(SizeVariant.XLarge, 17, "1.0625", "1.235295")]
    public void ARecipeThatNamesARoleAndNoType_TakesTheLaddersSize(SizeVariant size, int fontSize, string rem, string lineHeight)
    {
        var role = new ButtonTheme { Container = new VariantStyles { All = new PartStyle { Role = TypeRole.BodyM } } };
        using var tester = new ComponentTester(PhotonTheme.Instance);

        tester.Pump(new Button("Go", size: size, style: role));

        PhotonTheme.Instance.Type(TypeRole.BodyM).Size.Should().NotBe(fontSize, "the role's own size is not the rung's, or the case proves nothing");
        tester.Css.Should().Contain($"{rem} * var(--eq-rem)", "the label grows as its role does").And.Contain($"line-height:{lineHeight}}}");
        tester.Css.Should().Contain($"font-weight:{(int)PhotonTheme.Instance.Type(TypeRole.BodyM).Weight}", "the role's weight is kept: only the size is the ladder's");
    }

    /// <summary>
    /// A type that grows by a table is set at the ladder's size with the whole table moved to it (#343): resized by its
    /// size alone, the table would go on saying the old sizes at every other text size, and the label would leave its rung
    /// as soon as the person changed theirs.
    /// </summary>
    [Fact]
    public void ARecipesTypeThatGrowsByATable_TakesItsWholeTableToTheLaddersSize()
    {
        var table = TypeStyle.OfSize(1, FontWeight.Medium, 0f, TypeScaling.Platform)
            .WithStops(new TypeStop(0.8f, 13, 18), new TypeStop(1, 15, 20), new TypeStop(2, 30, 38));
        var style = new ButtonTheme { Container = new VariantStyles { All = new PartStyle { Role = TypeRole.Label, Type = table } } };

        var pressable = (Pressable)new Button("Go", size: SizeVariant.XLarge, style: style).Build(new ComponentContext(PhotonTheme.Instance));

        ((Box)pressable.Child).Style.Content!.Type.Should().Be(table.WithSize(17));
        table.WithSize(17).ScaledSize(TypeScale.Proportional(2)).Should().BeApproximately(34, 0.001f, "the rung's 17 at twice the text size, not the table's 30");
    }
}
