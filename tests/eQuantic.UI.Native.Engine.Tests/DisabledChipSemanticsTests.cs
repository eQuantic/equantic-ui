using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A disabled chip SAYS it is disabled, the one nobody can press included (#2997). The web's half is
/// <c>DisabledChipSemanticsTests</c> of the web's tests.
/// </summary>
public class DisabledChipSemanticsTests
{
    private static List<SemanticNode> Stops(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        host.RenderFrame(new DisplayListBuilder());
        return host.Semantics().ToList();
    }

    [Theory]
    [InlineData(ChipKind.Tag)]
    [InlineData(ChipKind.Input)]
    [InlineData(ChipKind.Filter)]
    public void AChipNobodyCanPress_IsSaidDisabled_OnlyWhileItIs(ChipKind kind)
    {
        var said = Stops(new Chip("Tokyo", kind, disabled: true)).Should().ContainSingle(stop => stop.Disabled).Subject;
        said.Label.Should().Be("Tokyo");
        said.Role.Should().Be(SemanticRole.Button);

        Stops(new Chip("Tokyo", kind)).Should().NotContain(stop => stop.Disabled || stop.Role == SemanticRole.Button);
    }

    [Fact]
    public void ADisabledInputChipWithARemoveGlyph_SaysBothDisabled()
    {
        var stops = Stops(new Chip("Tokyo", ChipKind.Input, onRemove: () => { }, disabled: true));

        stops.Where(stop => stop.Disabled).Select(stop => stop.Label).Should().Equal("Tokyo", SdkStrings.Remove);
    }
}
