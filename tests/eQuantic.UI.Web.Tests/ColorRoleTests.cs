using System.Reflection;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="ColorRole"/> against the theme it names (#2568): a member for every colour <see cref="IAppTheme"/> answers
/// and for every member of <see cref="VariantColors"/>, and no other, derived by reflection so a colour the theme gains
/// fails here naming it; and every role resolves to the theme's own member under a theme that recolours it.
/// </summary>
public class ColorRoleTests
{
    /// <summary>The colours <see cref="IAppTheme"/> answers by a property: what a role names under the theme itself.</summary>
    private static IEnumerable<PropertyInfo> ThemeColours() =>
        typeof(IAppTheme).GetProperties().Where(property => property.PropertyType == typeof(ColorToken));

    /// <summary>The members of <see cref="VariantColors"/>: what a role names for a variant.</summary>
    private static IEnumerable<PropertyInfo> VariantMembers() =>
        typeof(VariantColors).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(ColorToken));

    private static readonly IAppTheme[] Themes =
    [
        PhotonTheme.Instance,
        MaterialTheme.FromSeed(Color.FromRgb(0x2E, 0x7D, 0x32)),
    ];

    [Fact]
    public void EveryColourTheThemeAnswers_HasARole()
    {
        var roles = Enum.GetNames<ColorRole>().ToHashSet();
        ThemeColours().Select(property => property.Name).Where(name => !roles.Contains(name))
            .Should().BeEmpty("a colour IAppTheme answers is a role a recipe can name");
        VariantMembers().Select(property => property.Name).Where(name => !roles.Contains(name))
            .Should().BeEmpty("a member of VariantColors is a role a recipe can name");
    }

    [Fact]
    public void EveryRole_NamesAColourTheThemeAnswersOrAMemberOfAVariant()
    {
        var named = ThemeColours().Concat(VariantMembers()).Select(property => property.Name).ToHashSet();
        Enum.GetNames<ColorRole>().Where(name => !named.Contains(name))
            .Should().BeEmpty("a role with no colour behind it resolves to nothing");
    }

    [Fact]
    public void EveryRole_ResolvesToTheThemesOwnMember_UnderThemesThatRecolourIt()
    {
        var wrong = new List<string>();
        foreach (var theme in Themes)
        {
            foreach (var property in ThemeColours())
            {
                var role = Enum.Parse<ColorRole>(property.Name);
                var own = (ColorToken)property.GetValue(theme)!;
                if (role.Resolve(theme) != own) wrong.Add($"{theme.GetType().Name}: {role} is not the theme's {property.Name}");
            }
            foreach (var variant in Enum.GetValues<Variant>())
            {
                var colours = theme.Colors(variant);
                foreach (var property in VariantMembers())
                {
                    var role = Enum.Parse<ColorRole>(property.Name);
                    var own = (ColorToken)property.GetValue(colours)!;
                    if (role.Resolve(theme, variant) != own)
                        wrong.Add($"{theme.GetType().Name}: {role} of {variant} is not the variant's {property.Name}");
                }
            }
        }
        wrong.Should().BeEmpty();
        // The two themes are not one palette, or the loop above would prove one theme twice.
        ColorRole.BorderStrong.Resolve(Themes[0]).Should().NotBe(ColorRole.BorderStrong.Resolve(Themes[1]));
    }

    [Fact]
    public void ARoleOfAVariant_FollowsTheVariantItIsReadFor()
    {
        var theme = PhotonTheme.Instance;
        ColorRole.Base.Resolve(theme, Variant.Destructive).Should().Be(theme.Colors(Variant.Destructive).Base);
        ColorRole.Base.Resolve(theme, Variant.Destructive).Should().NotBe(ColorRole.Base.Resolve(theme, Variant.Primary));
    }
}
