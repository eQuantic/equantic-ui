using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's half of Material publishing its roles (#2464): a component that reads a Material role the vocabulary
/// does not name draws it under a Material theme, in each mode, and the role is the seed's when the theme is
/// seeded; under a theme that is not Material's, the read fails naming the record and the theme.
/// </summary>
public class MaterialPublishesItsRolesTests
{
    /// <summary>A box filled with Material's inverse surface, read from the theme of its position.</summary>
    private sealed class InverseSwatch : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Box(new BoxStyle
            {
                Width = 40, Height = 40, Background = context.Theme.Value<MaterialColorRoles>().InverseSurface,
            });
    }

    private static readonly MaterialTheme Blue = MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0));

    private static Color[] Fills(IAppTheme theme, ThemeMode mode, ComponentBoundary? boundary = null)
    {
        var host = new PhotonHost(new InverseSwatch(), theme, TestSettings.In(mode), 300, 200, boundary: boundary);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color).ToArray();
    }

    /// <summary>
    /// The seeded theme's inverse surface is painted, its leg of the mode and not the other one, and it is not the
    /// baseline's: the role a component reads is the one the seed derived.
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void ASeededMaterialTheme_PaintsItsInverseSurface(ThemeMode mode)
    {
        var role = Blue.Value<MaterialColorRoles>().InverseSurface;
        var baseline = MaterialTheme.Instance.Value<MaterialColorRoles>().InverseSurface;
        var other = mode == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light;
        role.Resolve(mode, ContrastLevel.Standard).Should().NotBe(baseline.Resolve(mode, ContrastLevel.Standard),
            "the seed must move the role, or the baseline's could pass");

        var painted = Fills(Blue, mode);

        painted.Should().Contain(role.Resolve(mode, ContrastLevel.Standard))
            .And.NotContain(role.Resolve(other, ContrastLevel.Standard), "the other mode's leg belongs to the other frame")
            .And.NotContain(baseline.Resolve(mode, ContrastLevel.Standard), "the baseline's role is not this theme's");
    }

    /// <summary>Photon's own theme carries no Material role: the component that reads one fails, and the failure
    /// names the record and the theme.</summary>
    [Fact]
    public void UnderPhotonsTheme_TheReadFailsNamingTheRecordAndTheTheme()
    {
        Exception? reported = null;
        var boundary = new ComponentBoundary { Report = (_, error) => reported = error };

        Fills(PhotonTheme.Instance, ThemeMode.Light, boundary);

        boundary.Contained.Should().Contain(nameof(InverseSwatch));
        reported.Should().BeOfType<InvalidOperationException>()
            .Which.Message.Should().StartWith("The theme PhotonTheme carries no MaterialColorRoles.");
    }
}
