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
    [InlineData(SizeVariant.Small, 13, 16)]
    [InlineData(SizeVariant.XLarge, 17, 21)]
    public void ARecipeThatNamesARoleAndNoType_TakesTheLaddersSize(SizeVariant size, int fontSize, int lineHeight)
    {
        var role = new ButtonTheme { Container = new VariantStyles { All = new PartStyle { Role = TypeRole.BodyM } } };
        using var tester = new ComponentTester(PhotonTheme.Instance);

        tester.Pump(new Button("Go", size: size, style: role));

        PhotonTheme.Instance.Type(TypeRole.BodyM).Size.Should().NotBe(fontSize, "the role's own size is not the rung's, or the case proves nothing");
        tester.Css.Should().Contain($"font-size:{fontSize}px").And.Contain($"line-height:{lineHeight}px");
        tester.Css.Should().Contain($"font-weight:{(int)PhotonTheme.Instance.Type(TypeRole.BodyM).Weight}", "the role's weight is kept: only the size is the ladder's");
    }
}
